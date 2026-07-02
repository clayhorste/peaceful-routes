# Docker on Apple Silicon (M1/M2/M3/M4)

Many community images (including `codingkiwi/mapstack-photon`) are built **only for `linux/amd64`** (Intel). Your Mac is **`linux/arm64`**.

You have three options:

## Option 1 — Use an ARM-native Photon image (recommended)

The compose file uses `rtuszik/photon-docker`, which publishes multi-arch images including ARM64.

First run downloads a US geocoding index (~several GB). Give it time.

```bash
docker compose up -d photon
docker compose logs -f photon   # watch download/import progress
```

## Option 2 — Force Intel emulation (works, slower)

If you prefer the mapstack image, add this under the service:

```yaml
platform: linux/amd64
```

Docker Desktop on Mac runs the image through **Rosetta/QEMU emulation**. It works, but startup and search are slower and use more battery.

## Option 3 — Skip local Photon (fastest for API/UI dev)

Point the Functions app at the public Photon API (rate-limited, dev only):

In `src/PeacefulRoutes.Functions/local.settings.json`:

```json
"Photon__BaseUrl": "https://photon.komoot.io"
```

Then you only need GraphHopper in Docker:

```bash
docker compose up -d graphhopper
```

## GraphHopper on ARM

GraphHopper is Java-based. If you see the same platform warning for GraphHopper, add `platform: linux/amd64` under that service, or switch to `ghcr.io/graphhopper/graphhopper:latest` (check with `docker manifest inspect`).
