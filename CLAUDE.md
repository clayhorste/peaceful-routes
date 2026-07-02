# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

Self-hosted "peaceful route" planner: routes that avoid freeways and prefer rural/secondary roads. Stack: **HotChocolate GraphQL** on **Azure Functions** (.NET 8), **React + TypeScript** on Vite, **GraphHopper** (routing) + **Photon/Nominatim** (geocoding) via Docker locally / Container Apps on Azure.

## Architecture

```
web/                              React + TypeScript + Apollo Client + MapLibre (react-map-gl)
src/PeacefulRoutes.Functions/     Azure Functions host; single GraphQL HTTP endpoint (HotChocolate)
src/PeacefulRoutes.Core/          Domain models, options, service interfaces, route profile/weighting logic
src/PeacefulRoutes.Infrastructure/GraphHopper, Photon, Nominatim clients; routing orchestration
infra/                            Azure Bicep templates (Container Apps, Function App, Static Web App, Key Vault, Storage)
docker/                           Local GraphHopper + Photon via Docker Compose
tests/PeacefulRoutes.Tests/       xUnit tests (Core + Infrastructure logic only, no live HTTP)
```

**Request flow:** web app → single GraphQL query (`Query.cs`) → `IPeacefulRouteService` (Infrastructure) → `IGraphHopperClient` (calls GraphHopper container) with a per-profile custom weighting model → response mapped into `RouteResult`/`RouteComparison`.

**Dependency direction:** Functions → Infrastructure → Core. Core has no dependency on Infrastructure; all external service access (GraphHopper/Photon/Nominatim HTTP clients) lives in Infrastructure behind interfaces defined in Core (`IGeocodingService`, `IPeacefulRouteService`, `IRouteProfileService`, `INavigationDeepLinkService`). `ServiceCollectionExtensions.AddPeacefulRoutesInfrastructure` (`src/PeacefulRoutes.Infrastructure/ServiceCollectionExtensions.cs`) wires all of this up and is the place to look for what's registered.

### Route profiles & weighting

Three profiles (`RouteProfileId`: `Peaceful`, `Balanced`, `Fastest`) each have default `RouteWeighting` multipliers per road class (motorway/trunk/primary/secondary-tertiary/unclassified/residential-service), defined in `CustomModelBuilder.GetDefaults` (`src/PeacefulRoutes.Core/Profiles/CustomModelBuilder.cs`). Clients can override any weight via `RouteWeightingInput` in the GraphQL schema. `CustomModelBuilder.Build` turns a `RouteWeighting` into a GraphHopper [custom model](https://docs.graphhopper.com/openapi/routing/custommodel) JSON payload sent with each routing request.

**Urban corridor logic** (`src/PeacefulRoutes.Infrastructure/Routing/UrbanCorridorPlanner.cs`): for non-Fastest profiles, `PeacefulRouteService` first does a baseline route, then inserts via-points at a configurable distance (`RoutingOptions.UrbanCorridorKm`, default 5 km) from the origin and destination. This lets the route use higher-class roads near the endpoints (where peaceful routing would otherwise produce awkward local detours) while applying peaceful-profile penalties to the middle/highway segment. Routes shorter than `2 * UrbanCorridorKm` skip this and route directly. If the weighted route fails, it falls back to the `Balanced` profile (except for `GraphHopperRoutingException` with `IsOutOfBounds`, which is rethrown — this happens when the trip leaves the loaded OSM extract).

`RouteMetricsAnalyzer` computes `freewayPercent`/`ruralPercent`/etc. by parsing GraphHopper's `road_class` path-detail intervals against the route geometry.

### GraphQL API

Single query type (`src/PeacefulRoutes.Functions/GraphQL/Query.cs`) exposing `profiles`, `geocodeSearch`, `peacefulRoute`, `routeComparison` — see `schema.graphql` at repo root for the full contract. `GraphQLHttpFunction.cs` is the Azure Functions HTTP trigger that hosts the HotChocolate endpoint at `/api/graphql`. Uses **`Microsoft.Azure.Functions.Worker.Builder`** (isolated worker, `Azure.Functions.Sdk`) rather than the legacy Functions Worker SDK — this specifically avoids a `.NET` `libhostpolicy` build error on Apple Silicon (see `src/PeacefulRoutes.Functions/APPLE_SILICON.md`).

### Geocoding

Provider is chosen at startup via config key `Geocoding:Provider` (`Photon` default, or `Nominatim`) — see `AddPeacefulRoutesInfrastructure`. Local dev runs self-hosted Photon in Docker; Azure deployments default to public Nominatim to avoid Photon's ~10 GB US index bootstrap (Photon can still be deployed to Azure by setting `deployPhoton=true` in `infra/parameters/dev.bicepparam`).

## Commands

### Backend (.NET)
```bash
dotnet build                       # build the solution
dotnet test                        # run all tests (from repo root or tests/PeacefulRoutes.Tests)
dotnet test --filter FullyQualifiedName~RouteMetricsAnalyzerTests   # single test class
cd src/PeacefulRoutes.Functions && func start   # run the GraphQL Functions host locally (http://localhost:7071/api/graphql)
```

### Web (React/Vite)
```bash
cd web
npm install
npm run dev       # http://localhost:5173, proxies /api -> localhost:7071 (see vite.config.ts)
npm run build     # tsc -b && vite build
npm run lint
```

### Local routing/geocoding backends (Docker)
```bash
cd docker
docker compose up -d graphhopper   # first start imports docker/data/region.osm.pbf, can take 5-15 min
docker compose logs -f graphhopper
docker compose up -d photon
./scripts/download-osm-region.sh georgia-florida   # fetch a larger OSM extract when a route crosses states
```
GraphHopper only routes within the loaded `.osm.pbf` extract; Photon geocodes anywhere in the US. A route that leaves the loaded extract throws a GraphHopper "out of bounds" error.

### Azure deployment
```bash
./scripts/deploy-azure.sh rg-peacefulroutes-dev eastus2   # deploys infra (Bicep) + Functions + web app
```
Full details, redeploy-after-code-change commands, and troubleshooting in `docs/DEPLOY_AZURE.md`. Deployment outputs are cached in `.azure-deployment.json` (gitignored) and read by other scripts (e.g. to get `functionAppName`, `graphQlUrl`).

Notable Azure constraints baked into the Bicep/scripts (see `docs/DEPLOY_AZURE.md` troubleshooting table if touching `infra/`):
- Free-tier Static Web Apps can't link a Function App backend, so the web app calls the Function App URL directly via `VITE_GRAPHQL_URL`.
- Uses Function Apps **Flex Consumption (FC1)**, not legacy Consumption (Y1), to avoid VM quota issues on new subscriptions.
- GraphHopper container needs `JAVA_OPTS=-Xms2g -Xmx3g` on a 4 Gi container to avoid `Java heap space` errors during OSM import.

## Testing notes

`tests/PeacefulRoutes.Tests` covers pure logic in Core/Infrastructure (custom model JSON generation, urban corridor via-point math, route metrics parsing, deep-link URL building) — no live HTTP calls to GraphHopper/Photon. When adding routing or weighting logic, prefer testing it here rather than through the live GraphQL endpoint.
