# Changelog

All notable changes to this project will be documented in this file.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/).

## [1.3.1] - 2027-01-01

### Added
- **Accessibility statement (`PR #18`)**: added `ACCESSIBILITY.md` documenting keyboard shortcuts, theme/contrast support, color-independent status indicators, and screen-reader guidance.

### Fixed
- **Windows 11 Widget disappearing after updates (`PR #19`)**: added `Scripts/Sync-WidgetManifestVersion.ps1`, restarted `WidgetService` / `Widgets` during re-registration in `InstallerEngine` and `Register-Win11Widget.ps1`, and included the `Public` folder in portable Widget ZIP releases.

## [1.3.0] - 2027-01-01

### Added
- **Taskbar & window application icon (`PR #17`)**: added shared `assets/app.ico` across Desktop, Tray, Widget, and Installer surfaces.
- **UTF-8 / mojibake protection (`PR #17`)**: hardened encoding handling across localized resources and added unit tests.

### Changed
- **Windows 11 Widget radial gauges (`PR #17`)**: redesigned the `Win + W` Adaptive Card with 2×2 anti-aliased inline PNG radial gauges (provider-colored center dots), a single-line `AI Credits` strip, and a cleaner Large-mode top-3 pricing card.

## [1.2.1] - 2027-01-01

### Fixed
- **Weekly cap enforcement (`PR #13`)**: when a quota pool's weekly allowance reaches `0%`, its 5-hour bucket now also reports `0%` / `Weekly cap reached` across Tray, Desktop, and Widget.
- **Security & release pipeline fixes (`PR #13`, `PR #14`, `PR #15`, `PR #16`)**: hardened installer/updater checks, added `security-scan.yml` (Trivy + `dotnet list package --vulnerable`) and `auto-remediate-packages.yml`, migrated Release Drafter config to v8, and fixed manual release version resolution from `main`.

## [1.2.0] - 2026-12-29

### Added
- **Multilingual UI (`English` default / `Magyar` / `Deutsch`) (`PR #11`, `PR #12`)**: shared `LocalizationService` with 100% key parity across `Shared`, `Tray`, `Desktop` (WinUI 3), and `Widget`, persisted in `settings.json`, synced live across processes, and switchable from Settings or the tray context menu.
- **Selectable tray icon metric (`PR #11`)**: choose `Auto (min)` / `Gemini` / `Claude` and `Minimum` / `5-hour` / `Weekly` from Settings or the tray context menu, with a color-coded center dot on the 32×32 ring icon (blue = Gemini, orange = Claude, neutral = Auto).
- **Redesigned Fluent Windows 11 Widget (`PR #11`)**: removed the duplicate `"Antigravity HUD"` header, added `PaddedEmphasisCard` spacing (`6px` vertical + `8px` side padding with `8px` gutters), zero-dependency anti-aliased inline PNG progress bars and status dots, non-wrapping pricing table, and live `settings.json` / `cache.json` `FileSystemWatcher` sync.

### Changed
- **English default everywhere (`PR #12`)**: switched default `UserSettings.Language` and all fallback UI strings, CLI errors, Installer UI (`InstallerWindow`, `InstallerEngine`, Start Menu shortcuts), Widget manifest descriptions, repository docs, GitHub templates, Release Drafter config, and README SVG badges to English while keeping full Hungarian and German support.

## [1.1.0] - 2026-12-23

### Added
- **Shared `.NET 11` architecture (`PR #1`)**: `AntigravityHUD.sln` layout (`Shared`, `Tray`, `Desktop`, `Widget`, `Shared.Tests`) with zero duplicated business logic, 7-day `history.json` logging, and cross-process `FileSystemWatcher` sync.
- **WinUI 3 Mica Alt Desktop dashboard (`PR #1`)**: unpackaged WinUI 3 app (`Windows App SDK 1.8`) with `MicaBackdrop (BaseAlt)`, custom title bar, dynamic Dark/Light theming (`ThemeBrushHelper`), 6 pages, and 4 vector charts (`RadialGaugeControl`, `QuotaTrendChartControl`, `ModelCostBarChartControl`, `EffortMatrixControl`).
- **Modernized Fluent 2 Tray flyout (`PR #1`)**: calm two-layer DWM Acrylic styling, adaptive header (radial gauges on *Quotas*, single-line pill elsewhere), 5-dot effort indicator, and one-click jump to the WinUI 3 window.
- **Component-selectable Fluent 2 Installer & Uninstall (`PR #2`)**: `AntigravityHUD-Setup.exe` with embedded payload, selectable modules (`Tray`, `Desktop`, `Widget`), re-run modify mode (`install-manifest.json`), dedicated `Uninstall.exe`, and `HKCU\...\Uninstall\AntigravityHUD` registration.
- **Startup auto-updater (`PR #2`)**: `AppUpdateService` with GitHub Releases + `file://` feed support, SHA-256 verification, discreet update bar, and optional silent auto-install.
- **CI/CD pipelines, Releases & GitHub Packages (`PR #3`)**: `ci.yml` (`build-and-test`), `release.yml`, `packages.yml` (`AntigravityHUD.Shared` NuGet), `release-drafter.yml`, `dependabot.yml`, `CODEOWNERS`, and `main` branch protection.
- **Repository visual polish (`PR #9`)**: dark/light `<picture>` hero banners, showcase images, custom SVG badges, Mermaid diagrams, `LICENSE`, `ROADMAP.md`, `CONTRIBUTING.md`, `SECURITY.md`, `CODE_OF_CONDUCT.md`, and Issue/PR templates.

### Fixed
- **Reliable shortcuts & Windows 11 tray icon visibility (`PR #10`)**: `WScript.Shell` shortcut creation and `TryEnsureTrayIconPromoted()` auto-promotion with `NIM_ADD` retry.

## [1.0.0] - 2026-12-22

### Added
- Lightweight WPF system-tray flyout with live `agy` CLI quotas, `antigravity.google` docs sync, and OpenRouter token pricing.
- Native Windows 11 Widgets Board provider (`Win + W`, Adaptive Cards 1.5, small/medium/large layouts).
