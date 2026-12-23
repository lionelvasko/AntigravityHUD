# AntigravityHUD — Feature-Selectable Installer, Modify/Uninstall & Startup Auto-Updater

- **Dátum:** 2026-12-23
- **Branch:** `installer_and_autoupdate` → Pull Request `main`-be
- **Alap:** `origin/main` (`f101fd0`, PR #1 után)

## 1. Cél és döntés (A opció)

A felhasználó kifejezett kérése, hogy az alkalmazás:
1. Rendes `.exe` telepítővel telepíthető legyen (ne csak hordozható futtatható fájl).
2. A telepítőben **szabadon választható** legyen, mely modulok kerüljenek fel: **Tálcás gyorspanel (Tray)**, **WinUI 3 ablakos dashboard (Desktop)**, **Windows 11 Widget (`Win + W`)** — bármilyen kombinációban (1, 2, vagy mindhárom).
3. A telepítő **újrafuttatásával** módosítani lehessen a telepített feature-öket (hozzáadás és tiszta eltávolítás egyaránt).
4. Legyen külön **`Uninstall.exe`** és Windows *Telepített alkalmazások* bejegyzés (`HKCU\...\Uninstall\AntigravityHUD`, admin jog nélkül).
5. **Indításkor** ellenőrizze az újabb verziót, jelenítsen meg diszkrét frissítési sávot/gombot (opcionális automatikus telepítés kapcsolóval), és a meglévő komponenseket megtartva frissítsen.

A klasszikus Inno Setup (B opció) helyett natív **`.NET 11` Fluent 2 telepítő (`AntigravityHUD-Setup.exe`)** készült, beágyazott `payload.zip`-pel — nulla külső telepítő-eszköz függőség, egységes modern kinézet, és egyszerű CI build a 3. branchhez.

## 2. Telepítési könyvtár és manifest

Alapértelmezett mappa: `%LOCALAPPDATA%\Programs\AntigravityHUD\` (per-user, admin jog nélkül):

```text
AntigravityHUD/
├── AntigravityHUD-Setup.exe     # újrafuttatható módosítás / karbantartás céljából
├── Uninstall.exe                # ugyanaz az exe: név alapján Uninstall módban indul
├── install-manifest.json        # telepített verzió, modulok, parancsikon/autostart állapot
├── tray/                        # (opcionális) AntigravityHUD.exe
├── desktop/                     # (opcionális) AntigravityHUD.Desktop.exe + WinAppSDK
└── widget/                      # (opcionális) AntigravityHUD.WidgetProvider.exe + AppxManifest + Assets
```

## 3. Feature diff és módosítási életciklus

- `ComputeFeatureDiff(existing, desired)` kiszámolja a `ToInstall`, `ToRemove`, `ToKeep` halmazokat.
- Eltávolításkor: futó folyamatok leállítása, Widget Appx törlés (`Remove-AppxPackage`), mappa törlése, parancsikonok és Startup kulcs frissítése.
- Telepítéskor/frissítéskor: zip-slip védett kicsomagolás, `Public/` mappa + best-effort `Add-AppxPackage -Register` (Developer Mode hiányában figyelmeztetés, nem fatális hiba), manifest mentés, Start Menü / Asztal parancsikonok, `HKCU\...\Uninstall\AntigravityHUD` (`UninstallString` + `ModifyPath`).
- Öntörlés (`Uninstall.exe`): csak biztonságos `AntigravityHUD` nevű végződésű mappára futtat késleltetett `rmdir /s /q`-t; megosztott mappában csak a saját fájljait törli.

## 4. Indításkori automatikus frissítés (`AppUpdateService`)

- A `Tray` és a `Desktop` indításkor háttérben ellenőrzi a `UserSettings.UpdateFeedUrl` végpontot (alapért.: GitHub `releases/latest`, de `file://` helyi teszt-feedet is támogat).
- Privát repó vagy offline állapot esetén (401/403/404/timeout) **csendben, hibaüzenet nélkül** folytatódik az indítás.
- Opcionális `ANTIGRAVITYHUD_UPDATE_TOKEN` környezeti változóval hitelesített privát release-ek is elérhetők.
- Ha elérhető `AntigravityHUD-Setup.exe.sha256`, kötelező SHA-256 ellenőrzés fut; eltérésnél a letöltött fájl törlődik.
- Alkalmazáskor: `AntigravityHUD-Setup.exe --update --silent [--relaunch-tray] [--relaunch-desktop]` — megőrzi az `install-manifest.json`-ban szereplő feature-öket.

## 5. Verifikáció

- `dotnet build AntigravityHUD.sln -c Release` (0 warning, 0 error)
- `dotnet test tests/AntigravityHUD.Shared.Tests` (manifest, updater, SHA-256, local feed, installer engine E2E)
- `Scripts/Build-Installer.ps1` → `dist-installer\AntigravityHUD-Setup.exe` + `.sha256`
- `AntigravityHUD-Setup.exe --self-test` → valódi beágyazott payloaddal: fresh install (`Tray|Desktop`) → modify (`Tray|Widget`) → silent update → uninstall.
