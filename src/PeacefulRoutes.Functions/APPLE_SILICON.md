# Azure Functions on Apple Silicon (M1/M2/M3/M4)

## The `libhostpolicy.dylib` / .NET 2.2.3 error

If build fails with:

```text
Failed to load .../Microsoft.NETCore.App/2.2.3/libhostpolicy.dylib
(mach-o file, but is an incompatible architecture (have 'x86_64', need 'arm64'))
```

**Cause:** The legacy `Microsoft.Azure.Functions.Worker.Sdk` builds a helper project that runs `ExtensionsMetadataGenerator`, which tries to load an **Intel-only** .NET Core 2.2 runtime from `/usr/local/share/dotnet`. On Apple Silicon, that runtime cannot run.

**This repo uses `Azure.Functions.Sdk` instead**, which does not depend on that old generator. After pulling latest, run:

```bash
cd src/PeacefulRoutes.Functions
dotnet clean
rm -rf bin obj
dotnet build
func start
```

## If you still see the error

You likely have **old Intel .NET runtimes** installed alongside ARM64. Check:

```bash
file /usr/local/share/dotnet/shared/Microsoft.NETCore.App/2.2.3/libhostpolicy.dylib
# Bad on M4: x86_64
```

### Option A — Remove obsolete Intel runtimes (recommended cleanup)

Only remove versions you no longer need. Example for 2.2.3:

```bash
sudo rm -rf /usr/local/share/dotnet/shared/Microsoft.NETCore.App/2.2.3
sudo rm -rf /usr/local/share/dotnet/shared/Microsoft.AspNetCore.App/2.2.3
```

List all runtimes:

```bash
dotnet --list-runtimes
```

Remove any where `file .../libhostpolicy.dylib` shows `x86_64` on an ARM Mac.

### Option B — Fresh ARM64-only .NET install

If many old x86 runtimes are present, a clean reinstall is often easier:

```bash
sudo rm -rf /usr/local/share/dotnet
sudo rm -rf /etc/dotnet
rm -rf ~/.dotnet
```

Then install the **ARM64** .NET 8 SDK from https://dotnet.microsoft.com/download (choose Apple Silicon).

Verify:

```bash
dotnet --info
# Architecture: arm64
```

## Prerequisites for `func start`

```bash
brew tap azure/functions
brew install azure-functions-core-tools@4
```

Or follow: https://learn.microsoft.com/azure/azure-functions/functions-run-local
