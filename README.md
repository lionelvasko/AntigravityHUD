# Antigravity HUD

Natív **Windows 11** ökoszisztéma a **Google Antigravity** személyes fiók kvótáinak, trendjeinek, modelljeinek, thinking effort ajánlásainak és élő API árainak követéséhez — közös **.NET 11** architektúrán (`Shared` + `Tray` + `Desktop WinUI 3` + `Widget`).

## Projektstruktúra (`AntigravityHUD.sln`)

- **`src/AntigravityHUD.Shared`** (`net11.0-windows`) — modellek, élő `agy` CLI & OpenRouter/Docs szinkron, 7 napos kvóta-előzmény (`history.json`), chart-adatépítők, formázók, keresztfolyamat `FileSystemWatcher` és Win32 segédek.
- **`src/AntigravityHUD.Tray`** (`net11.0-windows`, WPF) — ultra-alacsony memóriájú tálca-flyout modernizált Fluent 2 dizájnnal (DWM Acrylic, adaptív körgyűrű gauge-ok, 5-pontos effort indikátor, egykattintásos átváltás a WinUI 3 ablakra).
- **`src/AntigravityHUD.Desktop`** (`net11.0-windows10.0.22621.0`, **WinUI 3 + Windows App SDK 1.8**) — teljes ablakos dashboard **Mica Alt** átlátszósággal, kerekített sarkokkal és natív vektoros grafikonokkal (körgyűrűk, 24ó/7n kvótagörbe, API-ár oszlopdiagram, Effort mátrix).
- **`src/AntigravityHUD.Widget`** (`net11.0-windows10.0.22621.0`) — natív Windows 11 Widgets tábla (`Win + W`, Adaptive Cards 1.5), a `Shared` rétegre építve.
- **`src/AntigravityHUD.Installer`** (`net11.0-windows`, WPF) — Fluent 2 **telepítő (`AntigravityHUD-Setup.exe`)**, komponens-választással (Tray / WinUI 3 Desktop / Widget — 1, 2 vagy mindhárom), újrafuttatható módosítás móddal és külön `Uninstall.exe`-vel.
- **`tests/AntigravityHUD.Shared.Tests`** — xUnit tesztprojekt a parserekhez, árazási logikához, előzménytároláshoz, telepítő- és frissítés-logikához.

## Előfeltételek

- **Windows 11** (x64)
- **.NET 11 SDK**
- Telepített és bejelentkezett **`agy` CLI** (`irm https://antigravity.google/cli/install.ps1 | iex` && `agy login`)

## Fordítás, tesztelés és futtatás

```powershell
# Teljes solution build és unit tesztek
dotnet build AntigravityHUD.sln -c Release
dotnet test AntigravityHUD.sln -c Release --no-build

# Tray app publish (könnyű, ~27 MB háttér-RAM)
dotnet publish src\AntigravityHUD.Tray\AntigravityHUD.Tray.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o dist
.\dist\AntigravityHUD.exe

# WinUI 3 Mica Desktop app publish (unpackaged)
dotnet publish src\AntigravityHUD.Desktop\AntigravityHUD.Desktop.csproj -c Release -r win-x64 -o dist-desktop
.\dist-desktop\AntigravityHUD.Desktop.exe

# Windows 11 Widget regisztráció
powershell -ExecutionPolicy Bypass -File .\Register-Win11Widget.ps1

# Telepíthető Setup EXE build (Tray + Desktop + Widget beágyazva)
powershell -ExecutionPolicy Bypass -File .\Scripts\Build-Installer.ps1
.\dist-installer\AntigravityHUD-Setup.exe
```

## Parancssori kapcsolók

- `AntigravityHUD-Setup.exe --modify` — telepített komponensek módosítása (hozzáadás / eltávolítás)
- `AntigravityHUD-Setup.exe --update --silent --relaunch-tray` — csendes frissítés a korábbi feature-ök megtartásával
- `Uninstall.exe` — teljes eltávolítás (vagy `Uninstall.exe --uninstall --silent [--delete-data]`)
- `AntigravityHUD.exe --minimized` — csendes indítás a tálcára (Windows indításhoz)
- `--self-test` — headless ellenőrzés minden modulra (`selftest.json`, `desktop-selftest.json`, `widget-selftest.json`, `installer-selftest.json` a `%LOCALAPPDATA%\AntigravityHUD\` mappában)
