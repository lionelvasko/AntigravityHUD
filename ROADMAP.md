# Roadmap

## Completed (`v1.1.0`)
- [x] Duplication-free `.NET 11` solution (`Shared`, `Tray`, `Desktop`, `Widget`, `Tests`)
- [x] Modern Fluent 2 Tray flyout with radial gauges (~26 MB private RAM)
- [x] WinUI 3 + Mica Alt desktop dashboard with 4 native vector charts
- [x] Windows 11 Widgets Board provider (`Win + W`, Adaptive Cards 1.5)
- [x] Modular Fluent 2 Installer (`AntigravityHUD-Setup.exe`), modify mode & `Uninstall.exe`
- [x] Startup update checker with SHA-256 verification
- [x] GitHub Actions CI/CD, automated Releases, GitHub Packages (NuGet) & `main` branch protection

## Completed (`v1.2.0`)
- [x] **Multilingual UI (`EN` default / `HU` / `DE`)** synced live across Tray, Desktop, and Widget
- [x] **Selectable tray icon metric** (`Auto` / `Gemini` / `Claude` × `Min` / `5h` / `weekly`) with color-coded ring dot
- [x] **Fluent Windows 11 Widget redesign** with padded cards, inline PNG progress bars, and live watcher sync
- [x] **English default** across app, installer, documentation, templates, and release notes

## Completed (`v1.2.1 – v1.3.1`)
- [x] **Weekly cap enforcement** (`0%` / `Weekly cap reached` propagated to 5-hour bucket when weekly quota is depleted)
- [x] **Security automation CI** (Trivy vulnerability/secret/misconfig scan, NuGet vulnerability audit, and auto-remediation PR workflow)
- [x] **Windows 11 Widget radial gauges** (2×2 inline PNG rings, `AI Credits` strip, top-3 Large pricing card) + shared `app.ico` & UTF-8 mojibake protection
- [x] **Hardened Widget upgrades** (`AppxManifest.xml` version sync, `Public` folder packaging, and `WidgetService` refresh)
- [x] **Community standards** (`ACCESSIBILITY.md` and improved manual release workflow)

## Next (`v1.4.0`)
- [ ] **WinGet package** (`winget install LionelVasko.AntigravityHUD`) with automated manifest PRs
- [ ] **Quota history export** (CSV / JSON) and daily burn statistics in the WinUI 3 dashboard
- [ ] **Threshold notifications** (native Windows 11 toast alerts e.g. when quota drops below 20%)

## Planned (`v2.0.0+`)
- [ ] **Code-signing certificate** (SmartScreen-warning-free installer)
- [ ] **Multiple Google account profiles** with quick switching
- [ ] **ARM64 Windows 11** native builds (Snapdragon X Elite)
