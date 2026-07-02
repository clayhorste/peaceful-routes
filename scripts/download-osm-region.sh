#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
DATA_DIR="$ROOT/docker/data"
OUTPUT="$DATA_DIR/region.osm.pbf"
CACHE_DIR="$DATA_DIR/graph-cache"

usage() {
  cat <<'EOF'
Download a Geofabrik OSM extract for local GraphHopper routing.

Usage:
  ./scripts/download-osm-region.sh <region>

Examples:
  ./scripts/download-osm-region.sh georgia
  ./scripts/download-osm-region.sh florida
  ./scripts/download-osm-region.sh georgia-florida
  ./scripts/download-osm-region.sh us-south

Multi-state routes need one extract that covers the whole trip. Use georgia-florida
for Atlanta ↔ Orlando, or us-south for the full US Southeast (~4 GB).

After download, restart GraphHopper so it re-imports the map:
  cd docker && docker compose restart graphhopper
  docker compose logs -f graphhopper

Photon geocodes the whole USA, but GraphHopper only routes inside this extract.
EOF
}

region_url() {
  case "$1" in
    georgia) echo "https://download.geofabrik.de/north-america/us/georgia-latest.osm.pbf" ;;
    florida) echo "https://download.geofabrik.de/north-america/us/florida-latest.osm.pbf" ;;
    oregon) echo "https://download.geofabrik.de/north-america/us/oregon-latest.osm.pbf" ;;
    washington) echo "https://download.geofabrik.de/north-america/us/washington-latest.osm.pbf" ;;
    california) echo "https://download.geofabrik.de/north-america/us/california-latest.osm.pbf" ;;
    texas) echo "https://download.geofabrik.de/north-america/us/texas-latest.osm.pbf" ;;
    us-south) echo "https://download.geofabrik.de/north-america/us-south-latest.osm.pbf" ;;
    us-west) echo "https://download.geofabrik.de/north-america/us-west-latest.osm.pbf" ;;
    andorra) echo "https://download.geofabrik.de/europe/andorra-latest.osm.pbf" ;;
    *) return 1 ;;
  esac
}

download_to() {
  local name="$1"
  local url="$2"
  local dest="$3"
  local tmp="${dest}.part"

  echo "Downloading $name extract..."
  echo "  $url"
  curl -L --fail --progress-bar -o "$tmp" "$url"
  mv "$tmp" "$dest"
}

clear_graph_cache() {
  if [[ -d "$CACHE_DIR" ]]; then
    echo "Removing existing graph cache at $CACHE_DIR"
    rm -rf "$CACHE_DIR"
  fi
}

merge_extracts() {
  local left="$1"
  local right="$2"
  local merged="$3"

  echo "Merging $(basename "$left") + $(basename "$right")..."
  docker run --rm \
    -v "$DATA_DIR:/data" \
    stefda/osmium-tool \
    osmium merge "/data/$(basename "$left")" "/data/$(basename "$right")" \
    -o "/data/$(basename "$merged")" \
    --overwrite
}

if [[ "${1:-}" == "-h" || "${1:-}" == "--help" || $# -ne 1 ]]; then
  usage
  exit 0
fi

REGION="$1"
mkdir -p "$DATA_DIR"
clear_graph_cache

case "$REGION" in
  georgia-florida)
    GEORGIA="$DATA_DIR/_georgia.osm.pbf"
    FLORIDA="$DATA_DIR/_florida.osm.pbf"
    TMP_OUTPUT="$DATA_DIR/_merged.osm.pbf"

    download_to "georgia" "$(region_url georgia)" "$GEORGIA"
    download_to "florida" "$(region_url florida)" "$FLORIDA"
    merge_extracts "$GEORGIA" "$FLORIDA" "$TMP_OUTPUT"
    mv "$TMP_OUTPUT" "$OUTPUT"
    rm -f "$GEORGIA" "$FLORIDA"
    ;;
  *)
    URL="$(region_url "$REGION" || true)"
    if [[ -z "$URL" ]]; then
      echo "Unknown region: $REGION" >&2
      usage >&2
      exit 1
    fi
    download_to "$REGION" "$URL" "$OUTPUT"
    ;;
esac

echo
echo "Saved to $OUTPUT"
echo "Restart GraphHopper to import the new region:"
echo "  cd docker && docker compose restart graphhopper && docker compose logs -f graphhopper"
