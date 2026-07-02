# Deploy Peaceful Routes to Azure

Deploy the full stack so you can open the app on your phone over HTTPS. You only need an Azure account and the Azure CLI — **no pre-created API keys or service principals** for a first deploy from your laptop.

## What gets deployed

| Component | Azure service | Purpose |
|-----------|---------------|---------|
| Web UI | Static Web App (Free) | React app — your phone opens this URL |
| GraphQL API | Function App (Flex Consumption) | Web app calls the Function App URL directly (`VITE_GRAPHQL_URL`) |
| GraphHopper | Container App | Route calculation |
| Address search | Nominatim (public OSM API) | City/address autocomplete — no 10 GB Photon bootstrap on Azure |
| Photon (optional) | Container App | Self-hosted geocoding — local Docker only by default; set `deployPhoton=true` in `dev.bicepparam` to enable on Azure |
| Map data | Azure Files | OSM extract for GraphHopper |

Estimated dev cost: **~$20–50/month**, mostly GraphHopper Container App memory.

## One-time setup on your Mac

### 1. Install Azure CLI

```bash
brew install azure-cli
```

### 2. Log in (browser — no keys file needed)

```bash
az login
az account list -o table          # pick subscription if you have several
az account set --subscription "<subscription-id-or-name>"
```

### 3. Install other tools (if missing)

```bash
# Already used locally
brew tap azure/functions
brew install azure-functions-core-tools@4
```

### 4. Prepare map data (same as local dev)

```bash
./scripts/download-osm-region.sh georgia-florida
```

## Deploy everything

The script registers required Azure resource providers automatically (first run can take a few extra minutes on a new subscription).

```bash
chmod +x scripts/deploy-azure.sh scripts/upload-osm-to-azure.sh
./scripts/deploy-azure.sh rg-peacefulroutes-dev eastus2
```

If a previous deploy failed partway, re-run the same command — it will retry with corrected settings. To start completely fresh:

```bash
az group delete --name rg-peacefulroutes-dev --yes --no-wait
./scripts/deploy-azure.sh rg-peacefulroutes-dev eastus2
```

The script will:

1. Create the resource group and deploy Bicep (~5–10 min)
2. Upload `docker/data/region.osm.pbf` to Azure Files
3. Publish the Functions app
4. Build and deploy the web app to Static Web Apps

At the end it prints your **public URL** — open that on your phone.

Deployment outputs are saved to `.azure-deployment.json` (gitignored).

## After deploy — wait for background services

Container apps must finish bootstrapping before search and routing work. The Function App timing out on Photon/GraphHopper usually means the containers are not ready yet.

**Check Photon** (first start downloads ~9.5 GB US index, then extracts — often 20–40 minutes total):

```bash
RG=rg-peacefulroutes-dev
PH=$(az containerapp list -g $RG --query "[?contains(name, '-ph')].name | [0]" -o tsv)
az containerapp logs show -g $RG -n $PH --follow
```

When ready:

```bash
curl "$(jq -r '.photonUrl.value' .azure-deployment.json)/api?q=atlanta&limit=3"
```

**Check GraphHopper** (imports OSM on first start — 10–20 minutes for Georgia+Florida):

```bash
GH=$(az containerapp list -g $RG --query "[?contains(name, '-gh')].name | [0]" -o tsv)
az containerapp logs show -g $RG -n $GH --follow
```

When ready: `curl https://<graphhopper-fqdn>/health` → `OK`

If GraphHopper logs show `Java heap space`, redeploy with the latest Bicep (sets `JAVA_OPTS=-Xms2g -Xmx3g` on the 4 Gi container).

## Re-deploy after code changes

**API only:**

```bash
cd src/PeacefulRoutes.Functions
dotnet publish -c Release -o ./publish && cd publish
func azure functionapp publish "$(jq -r '.functionAppName.value' ../../.azure-deployment.json)"
```

**Web only:**

```bash
cd web
GRAPHQL_URL="$(jq -r '.graphQlUrl.value' ../.azure-deployment.json)"
VITE_GRAPHQL_URL="$GRAPHQL_URL" npm run build
npx @azure/static-web-apps-cli deploy dist \
  --deployment-token "$(az staticwebapp secrets list -n $(jq -r '.staticWebAppName.value' ../.azure-deployment.json) -g rg-peacefulroutes-dev --query properties.apiKey -o tsv)"
```

**New map region:**

```bash
./scripts/upload-osm-to-azure.sh rg-peacefulroutes-dev
```

## GitHub Actions (optional, later)

CI needs a service principal secret (`AZURE_CREDENTIALS`). Create when you want automated deploys:

```bash
az ad sp create-for-rbac \
  --name "peacefulroutes-github" \
  --role contributor \
  --scopes /subscriptions/<subscription-id>/resourceGroups/rg-peacefulroutes-dev \
  --sdk-auth
```

Add the JSON output as a GitHub repository secret named `AZURE_CREDENTIALS`.

## Troubleshooting

| Symptom | Likely cause |
|---------|----------------|
| Site loads but city search returns nothing | Photon still downloading/extracting its ~10 GB US index — check logs; Azure may restart it if startup probes are too short |
| GraphQL 400 / Function timeout calling container | Backend container not ready yet, or GraphHopper crashed during import |
| Photon keeps restarting around 25–30% download | Default Container Apps startup probe (~4 min) kills Photon before the index finishes — redeploy latest Bicep (40 min startup window) |
| “Out of bounds” routing error | OSM extract doesn't cover your trip — upload a larger region |
| 502 on GraphQL requests | Function App not published or still starting — check `graphQlUrl` in `.azure-deployment.json` |
| `SkuCode 'Free' is invalid` on linked backend | Free Static Web Apps cannot link a Function App; this project uses direct API calls instead |
| `SubscriptionIsOverQuotaForSku` / Total VMs: 0 | Legacy Consumption (Y1) needs App Service VM quota; this project uses **Flex Consumption (FC1)** instead |

## Security note (dev)

GraphHopper and Photon use **public** Container App URLs so the Function App can reach them. Fine for personal dev/testing; lock down before a public launch.
