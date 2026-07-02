#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "$0")/.." && pwd)"
RESOURCE_GROUP="${1:-rg-peacefulroutes-dev}"
OSM_FILE="${2:-$ROOT_DIR/docker/data/region.osm.pbf}"

if [[ ! -f "$OSM_FILE" ]]; then
  echo "OSM file not found: $OSM_FILE" >&2
  echo "Download one first, e.g. ./scripts/download-osm-region.sh georgia-florida" >&2
  exit 1
fi

if [[ -f "$ROOT_DIR/.azure-deployment.json" ]]; then
  STORAGE_ACCOUNT="$(jq -r '.graphHopperStorageAccount.value // .graphHopperStorageAccount // empty' "$ROOT_DIR/.azure-deployment.json")"
fi

if [[ -z "${STORAGE_ACCOUNT:-}" ]]; then
  STORAGE_ACCOUNT="$(az storage account list -g "$RESOURCE_GROUP" --query "[?contains(name, 'st')].name | [0]" -o tsv)"
fi

if [[ -z "$STORAGE_ACCOUNT" ]]; then
  echo "Could not find storage account in $RESOURCE_GROUP" >&2
  exit 1
fi

STORAGE_KEY="$(az storage account keys list \
  --resource-group "$RESOURCE_GROUP" \
  --account-name "$STORAGE_ACCOUNT" \
  --query '[0].value' -o tsv)"

echo "Uploading $OSM_FILE to //$STORAGE_ACCOUNT/graphhopper-data/region.osm.pbf ..."
az storage file upload \
  --account-name "$STORAGE_ACCOUNT" \
  --account-key "$STORAGE_KEY" \
  --share-name graphhopper-data \
  --source "$OSM_FILE" \
  --path region.osm.pbf

GH_APP="$(az containerapp list -g "$RESOURCE_GROUP" --query "[?contains(name, '-gh')].name | [0]" -o tsv)"
if [[ -n "$GH_APP" ]]; then
  echo "Restarting GraphHopper container app: $GH_APP"
  az containerapp revision restart --name "$GH_APP" --resource-group "$RESOURCE_GROUP"
fi

echo "Done. Watch import logs with:"
echo "  az containerapp logs show -g $RESOURCE_GROUP -n $GH_APP --follow"
