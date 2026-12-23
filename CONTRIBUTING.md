# Közreműködés (Contributing)

Köszönjük, hogy segítesz az **Antigravity HUD** fejlesztésében!

## Előfeltételek

- **Windows 11** (x64)
- **.NET 11 SDK** (`dotnet --version` ≥ `11.0.100`)
- Telepített és bejelentkezett **`agy` CLI** (valós kvóták és `--self-test` ellenőrzéshez)

## Helyi fejlesztés és ellenőrzés

```powershell
# Solution restore és build
dotnet restore AntigravityHUD.sln -r win-x64
dotnet build AntigravityHUD.sln -c Release --no-restore

# Unit tesztek futtatása
dotnet test tests/AntigravityHUD.Shared.Tests/AntigravityHUD.Shared.Tests.csproj -c Release --no-build --no-restore

# Telepítő (AntigravityHUD-Setup.exe) csomagolása és tesztelése
powershell -ExecutionPolicy Bypass -File .\Scripts\Build-Installer.ps1 -Version "1.1.0"
Start-Process -FilePath .\dist-installer\AntigravityHUD-Setup.exe -ArgumentList "--self-test" -Wait -PassThru
```

## Projektstruktúra

| Mappa | Cél |
| --- | --- |
| `src/AntigravityHUD.Shared` | Közös modellek, CLI/Docs/OpenRouter szinkron, `history.json`, chart-adatok, updater, Win32 |
| `src/AntigravityHUD.Tray` | Pehelysúlyú WPF rendszer-tálca flyout |
| `src/AntigravityHUD.Desktop` | Natív WinUI 3 + Mica Alt ablakos dashboard |
| `src/AntigravityHUD.Widget` | Windows 11 Widgets tábla (`Win + W`, Adaptive Cards 1.5) |
| `src/AntigravityHUD.Installer` | Komponens-választós Fluent 2 telepítő, módosító & `Uninstall.exe` |
| `tests/AntigravityHUD.Shared.Tests` | xUnit tesztprojekt |

## Branch és Pull Request folyamat

- A `main` branch **védett**: közvetlenül nem lehet rá pusholni.
- Nyiss új feature/fix branchet `main`-ről (pl. `feat/valami` vagy `fix/hiba`).
- Minden PR-en automatikusan lefut a kötelező **`build-and-test`** GitHub Actions ellenőrzés (build + unit tesztek + NuGet pack + Installer build & E2E `--self-test`).
- Ha új funkciót vagy hibajavítást küldesz, adj hozzá megfelelő unit tesztet, és jelöld meg a PR-t a Release Drafter címkéjével (`feat`, `fix`, `docs`, `ci`).
