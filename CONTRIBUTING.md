# Contributing

Thank you for helping improve **Antigravity HUD**!

## Prerequisites

- **Windows 11** (x64)
- **.NET 11 SDK** (`dotnet --version` ≥ `11.0.100`)
- Installed and signed-in **`agy` CLI** (for live quota checks and `--self-test` verification)

## Local Development & Verification

```powershell
# Restore and build the full solution
dotnet restore AntigravityHUD.sln -r win-x64
dotnet build AntigravityHUD.sln -c Release --no-restore

# Run unit tests
dotnet test tests/AntigravityHUD.Shared.Tests/AntigravityHUD.Shared.Tests.csproj -c Release --no-build --no-restore

# Package and self-test the installer (AntigravityHUD-Setup.exe)
powershell -ExecutionPolicy Bypass -File .\Scripts\Build-Installer.ps1 -Version "1.3.1"
Start-Process -FilePath .\dist-installer\AntigravityHUD-Setup.exe -ArgumentList "--self-test" -Wait -PassThru
```

## Project Structure

| Directory | Purpose |
| --- | --- |
| `src/AntigravityHUD.Shared` | Shared models, CLI/Docs/OpenRouter sync, `LocalizationService`, `TrayMetricResolver`, `history.json`, chart builders, updater, Win32 |
| `src/AntigravityHUD.Tray` | Lightweight WPF system-tray flyout |
| `src/AntigravityHUD.Desktop` | Native WinUI 3 + Mica Alt desktop dashboard |
| `src/AntigravityHUD.Widget` | Windows 11 Widgets Board provider (`Win + W`, Adaptive Cards 1.5) |
| `src/AntigravityHUD.Installer` | Modular Fluent 2 setup, modify & `Uninstall.exe` |
| `tests/AntigravityHUD.Shared.Tests` | xUnit test suite |

## Branch & Pull Request Workflow

- `main` is **protected**: direct pushes are disabled.
- Branch from `main` (e.g., `feat/my-feature` or `fix/my-bug`).
- Every PR runs the required **`build-and-test`** (`ci.yml`: build + unit tests + NuGet pack + Installer build & E2E `--self-test`) and **`Security Scan`** (`security-scan.yml`: Trivy + NuGet vulnerability audit) GitHub Actions workflows.
- Include unit tests for new behavior and tag PRs with Release Drafter labels (`feat`, `fix`, `docs`, `ci`).
