#!/usr/bin/env bash
set -euo pipefail

RESOURCE_GROUP="${1:-rg-peacefulroutes-dev}"
LOCATION="${2:-westus2}"
ROOT_DIR="$(cd "$(dirname "$0")/.." && pwd)"

echo "Deploying Peaceful Routes infrastructure to $RESOURCE_GROUP ($LOCATION)..."

az group create --name "$RESOURCE_GROUP" --location "$LOCATION" --output none

DEPLOYMENT_OUTPUT=$(az deployment group create \
  --resource-group "$RESOURCE_GROUP" \
  --template-file "$ROOT_DIR/infra/main.bicep" \
  --parameters "$ROOT_DIR/infra/parameters/dev.bicepparam" \
  --parameters location="$LOCATION" \
  --query properties.outputs \
  --output json)

FUNCTION_APP_NAME=$(echo "$DEPLOYMENT_OUTPUT" | jq -r '.functionAppName.value')
GRAPHQL_URL=$(echo "$DEPLOYMENT_OUTPUT" | jq -r '.graphQlUrl.value')
SWA_NAME=$(echo "$DEPLOYMENT_OUTPUT" | jq -r '.staticWebAppName.value')

echo "Function App: $FUNCTION_APP_NAME"
echo "GraphQL URL: $GRAPHQL_URL"
echo "Static Web App: $SWA_NAME"

echo "Publishing Azure Functions..."
pushd "$ROOT_DIR/src/PeacefulRoutes.Functions" >/dev/null
func azure functionapp publish "$FUNCTION_APP_NAME"
popd >/dev/null

echo "Building web app..."
pushd "$ROOT_DIR/web" >/dev/null
npm ci
VITE_GRAPHQL_URL="$GRAPHQL_URL" npm run build
popd >/dev/null

echo "Deployment complete."
echo "Configure Static Web App deployment token for frontend upload, or connect GitHub Actions."
