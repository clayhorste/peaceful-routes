# Peaceful Routes

Self-hosted peaceful route planner on Azure: **HotChocolate GraphQL** on **Azure Functions**, **React** on **Static Web Apps**, and **GraphHopper** + **Photon** on **Container Apps**.

## Architecture

- `web/` — React + TypeScript + Apollo Client + MapLibre
- `src/PeacefulRoutes.Functions/` — Azure Functions GraphQL API
- `src/PeacefulRoutes.Core/` — domain models and route profiles
- `src/PeacefulRoutes.Infrastructure/` — GraphHopper, Photon, routing logic
- `infra/` — Azure Bicep templates
- `docker/` — local GraphHopper + Photon via Docker Compose

## Prerequisites

- .NET 8 SDK
- Node.js 20+
- Azure Functions Core Tools v4 (`func`)
- Docker Desktop
- Azure CLI (`az`) for deployment

## Local development

### 1. Routing + geocoding

Download a regional OSM extract (see `docker/data/README.md`), then start services:

```bash
cd docker
docker compose up -d
```

GraphHopper: http://localhost:8989  
Photon: http://localhost:2322

### 2. GraphQL API

```bash
cd src/PeacefulRoutes.Functions
func start
```

GraphQL endpoint: http://localhost:7071/api/graphql

### 3. Web app

```bash
cd web
npm install
npm run dev
```

Open http://localhost:5173 — Vite proxies `/api` to the Functions host.

## GraphQL queries

```graphql
query {
  profiles { id name description }
  geocodeSearch(query: "Portland, OR", limit: 5) {
    label
    location { latitude longitude }
  }
}
```

```graphql
query Plan($input: RouteInput!) {
  peacefulRoute(input: $input) {
    metrics { distanceKm durationMin freewayPercent ruralPercent }
    deepLinks { appleMaps googleMaps }
    geometry { coordinates }
  }
}
```

## Azure deployment

```bash
# Login and set subscription
az login
az account set --subscription "<subscription-id>"

# Create resource group
az group create --name rg-peacefulroutes-dev --location westus2

# Deploy infrastructure
az deployment group create \
  --resource-group rg-peacefulroutes-dev \
  --template-file infra/main.bicep \
  --parameters @infra/parameters/dev.bicepparam

# Publish Function App
cd src/PeacefulRoutes.Functions
func azure functionapp publish <functionAppName>

# Build and deploy Static Web App (or connect GitHub for CI)
cd ../../web
npm run build
# Use Azure Static Web Apps CLI or portal deployment token
```

Or use the helper script:

```bash
./scripts/deploy-dev.sh rg-peacefulroutes-dev westus2
```

## Route profiles

| Profile | Behavior |
|---------|----------|
| Peaceful | Strong penalties on motorways/trunk/primary; prefers secondary/tertiary rural roads |
| Balanced | Moderate highway avoidance |
| Fastest | Standard fastest-time routing |

Urban corridor logic allows higher-class roads near the origin and destination (default 5 km), then applies peaceful penalties on the middle segment.

## Tests

```bash
dotnet test
```

## Estimated Azure dev cost

Roughly **$30–80/month**, mostly Container Apps memory for GraphHopper (4 Gi).
