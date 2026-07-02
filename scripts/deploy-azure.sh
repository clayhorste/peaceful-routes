#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "$0")/.." && pwd)"
RESOURCE_GROUP="${1:-rg-peacefulroutes-dev}"
LOCATION="${2:-eastus2}"
DEPLOYMENT_NAME="peacefulroutes-$(date +%Y%m%d%H%M%S)"
OSM_FILE="${OSM_FILE:-$ROOT_DIR/docker/data/region.osm.pbf}"

require_cmd() {
  if ! command -v "$1" >/dev/null 2>&1; then
    echo "Missing required command: $1" >&2
    exit 1
  fi
}

echo "==> Checking prerequisites..."
require_cmd az
require_cmd func
require_cmd jq
require_cmd npm
require_cmd dotnet

if ! az account show >/dev/null 2>&1; then
  echo "Not logged in to Azure. Opening browser login..."
  az login
fi

SUBSCRIPTION="$(az account show --query id -o tsv)"
echo "Using subscription: $SUBSCRIPTION"

register_provider() {
  local namespace="$1"
  local state
  state="$(az provider show --namespace "$namespace" --query registrationState -o tsv 2>/dev/null || echo NotRegistered)"
  if [[ "$state" != "Registered" ]]; then
    echo "Registering resource provider $namespace (can take 1–2 minutes)..."
    az provider register --namespace "$namespace" --wait
  else
    echo "Resource provider already registered: $namespace"
  fi
}

echo "==> Ensuring Azure resource providers are registered..."
register_provider Microsoft.OperationalInsights
register_provider Microsoft.Insights
register_provider Microsoft.App
register_provider Microsoft.Web
register_provider Microsoft.Storage
register_provider Microsoft.KeyVault
register_provider Microsoft.ContainerRegistry

echo "==> Creating resource group $RESOURCE_GROUP in $LOCATION..."
az group create --name "$RESOURCE_GROUP" --location "$LOCATION" --output none

# Prefer an environment in this resource group, then any in the target region.
EXISTING_CAE="$(az containerapp env list -g "$RESOURCE_GROUP" --query "[0].name" -o tsv 2>/dev/null || true)"
if [[ -z "$EXISTING_CAE" || "$EXISTING_CAE" == "null" ]]; then
  EXISTING_CAE="$(az containerapp env list --query "[?location=='$LOCATION'] | [0].name" -o tsv 2>/dev/null || true)"
fi

DEPLOY_PARAMS=(
  --parameters "$ROOT_DIR/infra/parameters/dev.bicepparam"
  --parameters "location=$LOCATION"
)

if [[ -n "$EXISTING_CAE" && "$EXISTING_CAE" != "null" ]]; then
  echo "Reusing existing Container Apps Environment: $EXISTING_CAE"
  DEPLOY_PARAMS+=(--parameters "existingContainerAppsEnvironmentName=$EXISTING_CAE")
else
  echo "No existing Container Apps Environment found — Bicep will create one."
fi

# shellcheck source=/dev/null
source "$ROOT_DIR/scripts/configure-graphhopper-storage.sh"

echo "==> Phase 1/2: Bootstrap shared resources and Container Apps Environment..."
BOOTSTRAP_OUTPUT="$(az deployment group create \
  --name "${DEPLOYMENT_NAME}-bootstrap" \
  --resource-group "$RESOURCE_GROUP" \
  --template-file "$ROOT_DIR/infra/main.bicep" \
  "${DEPLOY_PARAMS[@]}" \
  --parameters "deployApps=false" \
  --query properties.outputs \
  --output json)"

CONTAINER_APPS_ENV="$(echo "$BOOTSTRAP_OUTPUT" | jq -r '.containerAppsEnvironmentName.value')"
STORAGE_ACCOUNT="$(echo "$BOOTSTRAP_OUTPUT" | jq -r '.graphHopperStorageAccount.value')"
STORAGE_KEY="$(az storage account keys list \
  --resource-group "$RESOURCE_GROUP" \
  --account-name "$STORAGE_ACCOUNT" \
  --query '[0].value' -o tsv)"

configure_graphhopper_storage "$RESOURCE_GROUP" "$CONTAINER_APPS_ENV" "$STORAGE_ACCOUNT" "$STORAGE_KEY"
configure_photon_storage "$RESOURCE_GROUP" "$CONTAINER_APPS_ENV" "$STORAGE_ACCOUNT" "$STORAGE_KEY"

echo "==> Phase 2/2: Deploy routing apps, API, and web backend..."
APPS_DEPLOY_PARAMS=(
  --parameters "$ROOT_DIR/infra/parameters/dev.bicepparam"
  --parameters "location=$LOCATION"
  --parameters "deployApps=true"
  --parameters "existingContainerAppsEnvironmentName=$CONTAINER_APPS_ENV"
)

DEPLOYMENT_OUTPUT="$(az deployment group create \
  --name "$DEPLOYMENT_NAME" \
  --resource-group "$RESOURCE_GROUP" \
  --template-file "$ROOT_DIR/infra/main.bicep" \
  "${APPS_DEPLOY_PARAMS[@]}" \
  --query properties.outputs \
  --output json)"

FUNCTION_APP_NAME="$(echo "$DEPLOYMENT_OUTPUT" | jq -r '.functionAppName.value')"
GRAPHQL_URL="$(echo "$DEPLOYMENT_OUTPUT" | jq -r '.graphQlUrl.value')"
SWA_NAME="$(echo "$DEPLOYMENT_OUTPUT" | jq -r '.staticWebAppName.value')"
SWA_URL="$(echo "$DEPLOYMENT_OUTPUT" | jq -r '.staticWebAppUrl.value')"
GRAPH_HOPPER_URL="$(echo "$DEPLOYMENT_OUTPUT" | jq -r '.graphHopperUrl.value')"
PHOTON_URL="$(echo "$DEPLOYMENT_OUTPUT" | jq -r '.photonUrl.value')"

echo "Function App:      $FUNCTION_APP_NAME"
echo "GraphQL URL:       $GRAPHQL_URL"
echo "Static Web App:    $SWA_NAME"
echo "Public site URL:   $SWA_URL"
echo "GraphHopper URL:   $GRAPH_HOPPER_URL"
echo "Photon URL:        $PHOTON_URL"

if [[ -f "$OSM_FILE" ]]; then
  echo "==> Uploading OSM extract to Azure Files ($OSM_FILE)..."
  STORAGE_KEY="$(az storage account keys list \
    --resource-group "$RESOURCE_GROUP" \
    --account-name "$STORAGE_ACCOUNT" \
    --query '[0].value' -o tsv)"
  az storage file upload \
    --account-name "$STORAGE_ACCOUNT" \
    --account-key "$STORAGE_KEY" \
    --share-name graphhopper-data \
    --source "$OSM_FILE" \
    --path region.osm.pbf \
    --output none
  echo "OSM upload complete. GraphHopper will import on next container restart."
  GH_APP="$(az containerapp list -g "$RESOURCE_GROUP" --query "[?contains(name, '-gh')].name | [0]" -o tsv)"
  if [[ -n "$GH_APP" ]]; then
    az containerapp revision restart \
      --name "$GH_APP" \
      --resource-group "$RESOURCE_GROUP" \
      --output none || true
  fi
else
  echo "WARNING: No OSM file at $OSM_FILE"
  echo "         Run ./scripts/download-osm-region.sh georgia-florida first, then re-run upload:"
  echo "         ./scripts/upload-osm-to-azure.sh $RESOURCE_GROUP"
fi

echo "==> Publishing Azure Functions..."
pushd "$ROOT_DIR/src/PeacefulRoutes.Functions" >/dev/null
func azure functionapp publish "$FUNCTION_APP_NAME" --dotnet-isolated
popd >/dev/null

echo "==> Building web app..."
pushd "$ROOT_DIR/web" >/dev/null
npm ci
VITE_GRAPHQL_URL="$GRAPHQL_URL" npm run build
popd >/dev/null

echo "==> Deploying Static Web App frontend..."
SWA_TOKEN="$(az staticwebapp secrets list \
  --name "$SWA_NAME" \
  --resource-group "$RESOURCE_GROUP" \
  --query properties.apiKey -o tsv)"

npx --yes @azure/static-web-apps-cli@latest deploy "$ROOT_DIR/web/dist" \
  --deployment-token "$SWA_TOKEN" \
  --env production

cat <<EOF

Deployment complete.

Open on your phone:
  $SWA_URL

Notes:
  - GraphQL API: $GRAPHQL_URL (called directly from the web app; Free SWA cannot proxy /api)
  - GraphHopper first import can take 10–20 minutes after OSM upload
  - Photon first start downloads a US search index (can take 15–30 minutes)
  - Check routing: curl "$GRAPH_HOPPER_URL/health"
  - Check geocoding: curl "$PHOTON_URL/api?q=atlanta"

Saved deployment outputs to $ROOT_DIR/.azure-deployment.json
EOF

echo "$DEPLOYMENT_OUTPUT" | jq \
  --arg resourceGroup "$RESOURCE_GROUP" \
  --arg location "$LOCATION" \
  --arg deploymentName "$DEPLOYMENT_NAME" \
  '. + {resourceGroup: $resourceGroup, location: $location, deploymentName: $deploymentName}' \
  > "$ROOT_DIR/.azure-deployment.json"
