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

GraphHopper uses `israelhikingmap/graphhopper:latest` (native **arm64** on Apple Silicon). **First start imports** `region.osm.pbf` — can take 5–15 minutes. Watch logs:

```bash
cd docker
docker compose up -d graphhopper
docker compose logs -f graphhopper
```

**Map coverage:** Photon searches the whole USA, but GraphHopper only routes inside `docker/data/region.osm.pbf`. A single-state extract is not enough for cross-state trips — e.g. Atlanta to Orlando needs Georgia **and** Florida:

```bash
./scripts/download-osm-region.sh georgia-florida
cd docker && docker compose restart graphhopper
```

See `docker/data/README.md` for supported regions.

When ready, `curl http://localhost:8989/health` returns `OK`.

Then start Photon (if not already running):

```bash
docker compose up -d photon
```

### 2. GraphQL API

Uses **Azure.Functions.Sdk** (not the legacy `Worker.Sdk`) so builds work on Apple Silicon without the .NET 2.2 `libhostpolicy` error. See `src/PeacefulRoutes.Functions/APPLE_SILICON.md` if you hit runtime issues.

```bash
cd src/PeacefulRoutes.Functions
dotnet build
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

See **[docs/DEPLOY_AZURE.md](docs/DEPLOY_AZURE.md)** for step-by-step instructions (phone testing, no pre-created keys required).

Quick start:

```bash
brew install azure-cli
az login
./scripts/download-osm-region.sh georgia-florida   # if you haven't already
./scripts/deploy-azure.sh rg-peacefulroutes-dev eastus2
```

The script prints your public HTTPS URL when finished.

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
