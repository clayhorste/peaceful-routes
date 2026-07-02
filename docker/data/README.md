## GraphHopper map data

GraphHopper only routes **inside the OSM extract** stored as `region.osm.pbf`. Photon geocodes the **whole USA**, so search can succeed while routing fails if the point is outside your extract.

### Change region

From the repo root:

```bash
chmod +x scripts/download-osm-region.sh
./scripts/download-osm-region.sh georgia
cd docker && docker compose restart graphhopper
docker compose logs -f graphhopper
```

Supported regions: `georgia`, `florida`, `georgia-florida` (Atlanta ↔ Orlando), `oregon`, `us-south` (~4 GB), `us-west`, `andorra`.

The script removes `graph-cache/` so GraphHopper re-imports on the next start. First import can take **5–15 minutes** depending on extract size and Docker memory (allocate at least 4 GB).

### Manual download

```bash
curl -L -o region.osm.pbf https://download.geofabrik.de/north-america/us/georgia-latest.osm.pbf
rm -rf graph-cache
```

### Verify

```bash
curl 'http://localhost:8989/health'
curl 'http://localhost:8989/route?point=33.75,-84.39&point=33.85,-84.30&profile=car'
```

If the container exits immediately, check logs (`docker compose logs graphhopper`). Common causes: missing `region.osm.pbf`, or insufficient Docker memory.
