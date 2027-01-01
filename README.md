<div align="center">

<p>
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/readme/hero-dark.svg">
  <source media="(prefers-color-scheme: light)" srcset="assets/readme/hero-light.svg">
  <img src="assets/readme/hero-dark.svg" alt="Antigravity HUD — Native Windows 11 quota, trend, and pricing monitor" width="100%">
</picture>
</p>

<a href="https://dotnet.microsoft.com/"><img src="https://img.shields.io/badge/.NET-11.0-60a5fa?style=flat-square&labelColor=0c0e12&logo=dotnet&logoColor=white" alt=".NET 11"></a>
<a href="https://www.microsoft.com/windows"><img src="https://img.shields.io/badge/Windows_11-WinUI_3_%2B_Mica_Alt-34d399?style=flat-square&labelColor=0c0e12&logo=windows11&logoColor=white" alt="Windows 11 WinUI 3"></a>
<a href="https://github.com/lionelvasko/AntigravityHUD/actions/workflows/ci.yml"><img src="https://img.shields.io/github/actions/workflow/status/lionelvasko/AntigravityHUD/ci.yml?branch=main&label=CI%20build%20%26%20test&style=flat-square&labelColor=0c0e12&color=34d399" alt="CI status"></a>
<a href="https://github.com/lionelvasko/AntigravityHUD/actions/workflows/security-scan.yml"><img src="https://img.shields.io/github/actions/workflow/status/lionelvasko/AntigravityHUD/security-scan.yml?branch=main&label=Security%20scan&style=flat-square&labelColor=0c0e12&color=34d399" alt="Security scan status"></a>
<a href="https://github.com/lionelvasko/AntigravityHUD/releases/latest"><img src="https://img.shields.io/github/v/release/lionelvasko/AntigravityHUD?style=flat-square&labelColor=0c0e12&color=a78bfa" alt="Latest Release"></a>
<a href="https://github.com/lionelvasko/AntigravityHUD"><img src="https://img.shields.io/badge/idle_RAM-~26_MB-34d399?style=flat-square&labelColor=0c0e12" alt="Idle RAM ~26 MB"></a>
<a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-60a5fa?style=flat-square&labelColor=0c0e12" alt="MIT License"></a>

<br/><br/>

<a href="https://github.com/lionelvasko/AntigravityHUD/releases/latest"><img src="assets/readme/badge-installer.svg" alt="Download Windows 11 Setup - AntigravityHUD-Setup.exe" height="44"></a>
&nbsp;
<a href="#winui-3-mica-alt-dashboard"><img src="assets/readme/badge-winui3.svg" alt="WinUI 3 + Mica Alt" height="44"></a>
&nbsp;
<a href="https://github.com/lionelvasko/AntigravityHUD/packages"><img src="assets/readme/badge-packages.svg" alt="GitHub Packages - AntigravityHUD.Shared" height="44"></a>

<br/><br/>

[Why Antigravity HUD?](#why-antigravity-hud) · [Visual Tour](#visual-tour) · [Modules](#module-comparison) · [Quick Install](#quick-install) · [Architecture](#architecture) · [Roadmap](ROADMAP.md) · [Changelog](CHANGELOG.md)

</div>

---

## Why Antigravity HUD?

When you are deep in a coding sprint, you want instant visibility into your Google Antigravity quotas, reset windows, and model pricing — without opening a browser tab or typing CLI commands.

**Antigravity HUD** is a *local-first*, **zero-telemetry**, native **Windows 11 / .NET 11** app suite:

- A **Fluent 2 system-tray flyout** sits quietly in the background using **~26 MB private RAM**, ready on `Win + Alt + A`.
- When you want deeper analytics, one click opens the native **WinUI 3 + Mica Alt** dashboard with vector charts — consuming 0 MB once closed.
- If you prefer the `Win + W` Widgets Board, the redesigned **Adaptive Cards 1.5** widget reads from the exact same `cache.json` and `settings.json`.
- The modular installer lets you **pick any combination** of 1, 2, or all 3 apps and modify or remove components anytime.

## Visual Tour

### WinUI 3 Mica Alt Dashboard

<p align="center">
  <img src="assets/readme/showcase-desktop.svg" alt="Antigravity HUD WinUI 3 Mica Alt Dashboard showcase" width="100%">
</p>

True **`MicaBackdrop (BaseAlt)`** translucency, instant Dark / Light theme switching, 6 dedicated pages (*Overview*, *Quotas*, *Models*, *Effort*, *Pricing*, *Settings*), and 4 native vector charts:

- **Radial Donut Gauges** — 5-hour and weekly quota rings with tabular numerals and live reset countdowns.
- **Quota Trend Chart (Area / Line)** — 24-hour and 7-day history (`history.json`) with interactive hover readout.
- **API Cost Bar Chart** — live OpenRouter prices (`Blended 3:1` / `Output` / `Input` sorting) and quota burn multiplier.
- **Effort Matrix** — 1–5 visual scale comparing **Speed · Depth · Quota Cost**.

### Full Ecosystem — One Installer

<p align="center">
  <img src="assets/readme/showcase-ecosystem.svg" alt="Antigravity HUD Tray Flyout, Windows 11 Widget, and modular Setup installer" width="100%">
</p>

## Module Comparison

| Module | Technology | Backdrop / Design | Memory | Charts | Best For |
| --- | --- | --- | --- | --- | --- |
| **Tray Flyout** | WPF (`net11.0-windows`) | DWM Acrylic, Fluent 2 | **~26 MB** (private) | 2×2 radial gauges, 5-dot effort, price bars | Instant daily checks (`Win + Alt + A`) |
| **Desktop Dashboard** | WinUI 3 (`Windows App SDK 1.8`) | **Mica Alt** (`BaseAlt`) | ~209 MB *(when open)* | 4 vector charts (gauge, trend, bar, matrix) | History trends, model search, pricing |
| **Widgets Board** | Adaptive Cards 1.5 | Native Win11 Widgets | Host-managed | 2×2 inline PNG radial gauges, AI Credits, top-3 prices | Always-on glance via `Win + W` |
| **Installer (`Setup.exe`)** | WPF Single-File (`net11.0-windows`) | Fluent 2 Acrylic | Transient | Component status badges | Install, modify, auto-update, uninstall |

## Key Features

**Quota Tracking, Languages & Charts**
- Live `agy` CLI sync (`-p "/usage"`, `-p "/credits"`, `models`, `--version`) for Gemini and Claude / 3rd-party quota pools.
- **Weekly cap enforcement** — when a pool's weekly allowance hits `0%`, its 5-hour bucket also reports `0%` / `Weekly cap reached` across Tray, Desktop, and Widget instead of a misleading `100%`.
- **Multilingual UI (`English` default / `Magyar` / `Deutsch`)** — persisted in `settings.json` and synced live across the Tray flyout, context menu, WinUI 3 Desktop, and Windows 11 Widget, with UTF-8 mojibake protection.
- **Selectable tray icon metric** — choose `Auto (min)` / `Gemini` / `Claude` and `Minimum` / `5-hour` / `Weekly` from Settings or the tray context menu; the ring's center dot color-codes the active source (blue = Gemini, orange = Claude, neutral = Auto).
- **Dedicated taskbar & window icon (`app.ico`)** shared across Desktop, Tray, Widget, and Installer.
- Automatic **7-day history logging** (`history.json`, 10-minute deduplication, capped at 500 points).
- Dynamic ring color: emerald (`≥50%`), amber (`20–49%`), red (`<20%`).
- **Redesigned Fluent Windows 11 Widget (`Win + W`)** — clean single-row status header (no duplicate title), 2×2 anti-aliased inline PNG **radial gauges** with provider-colored center dots, padded `emphasis` cards with gutters, single-line `AI Credits` strip, Large-mode top-3 non-wrapping pricing table, and live `settings.json` / `cache.json` watching.

**Models & Thinking Effort**
- Live catalog sync from official `antigravity.google` endpoints (`releases.json`, `models.md`, `plans.md`) with ETag caching.
- Search, provider filter, *Unlocked only* toggle, context window, and recommended effort chips.
- One-click `agy --model ...` CLI command copy alongside the visual 1–5 decision matrix.

**Live API Pricing & Plans**
- Live OpenRouter `1M token` list prices (**Input / Output+Thinking / Cache / Blended 3:1**) and relative quota burn multiplier (`1.0×`–`2.7×`).
- Real-time weighted **Orchestrator** estimate (~25% Neon + ~75% Helium).
- Personal Google AI plan comparison (*Free → Plus → Pro → Ultra 5× / 20×*).

**Installer, Modify Mode & Auto-Update**
- **`AntigravityHUD-Setup.exe`** installs per-user without admin rights (`%LOCALAPPDATA%\Programs\AntigravityHUD`) with selectable components (1, 2, or all 3).
- **Re-run = Modify Mode:** reads `install-manifest.json` so you can add or remove modules anytime.
- **Hardened Windows 11 Widget updates:** automatic `AppxManifest.xml` version sync (`Sync-WidgetManifestVersion.ps1`), `Public` folder packaging, and `WidgetService` refresh keep pinned widgets intact across upgrades.
- **Dedicated `Uninstall.exe`** + Windows *Installed Apps* registration (`ModifyPath`, `UninstallString`) with optional user-data cleanup.
- **Startup update check** with SHA-256 verification, discreet update banner/chip, and optional silent auto-install.
- **Automated security CI:** Trivy vulnerability/secret/misconfig scans and `dotnet list package --vulnerable` audits run on every PR and on a daily schedule.

## Quick Install

### 1. Recommended — `AntigravityHUD-Setup.exe`

Download the latest `AntigravityHUD-Setup.exe` from [**Releases**](https://github.com/lionelvasko/AntigravityHUD/releases/latest) and run it:

1. Select the components you want (**Tray**, **WinUI 3 Dashboard**, **Windows 11 Widget**).
2. Choose your install folder, Start Menu / Desktop shortcuts, and *Start with Windows*.
3. Re-run Setup anytime (or open Windows *Settings → Apps → Modify*) to add or remove components.

> [!TIP]
> Press **`Win + Alt + A`** anytime to toggle the tray flyout. To register the Windows 11 Widget, enable **Developer Mode** (*Settings → System → For developers*), then press **`Win + W`** and pin **Antigravity HUD**.

### 2. Build from Source (.NET 11 SDK)

```powershell
# Clone, build, and test
git clone https://github.com/lionelvasko/AntigravityHUD.git
cd AntigravityHUD

dotnet restore AntigravityHUD.sln -r win-x64
dotnet build AntigravityHUD.sln -c Release --no-restore
dotnet test tests/AntigravityHUD.Shared.Tests/AntigravityHUD.Shared.Tests.csproj -c Release --no-build --no-restore

# Package single-file Setup EXE (+ .sha256) with all three modules
powershell -ExecutionPolicy Bypass -File .\Scripts\Build-Installer.ps1 -Version "1.3.1"
.\dist-installer\AntigravityHUD-Setup.exe
```

<details>
<summary><b>CLI switches and NuGet package usage</b></summary>

```powershell
# Installer / modifier / uninstaller CLI
AntigravityHUD-Setup.exe --modify
AntigravityHUD-Setup.exe --install --silent --features tray,desktop
AntigravityHUD-Setup.exe --update --silent --relaunch-tray
Uninstall.exe --uninstall --silent --delete-data

# Manual Windows 11 Widget registration
powershell -ExecutionPolicy Bypass -File .\Register-Win11Widget.ps1
powershell -ExecutionPolicy Bypass -File .\Unregister-Win11Widget.ps1

# App switches
AntigravityHUD.exe --minimized          # Start silently in the system tray
AntigravityHUD.exe --self-test          # Tray headless self-test
AntigravityHUD.Desktop.exe --self-test  # Desktop headless self-test
AntigravityHUD.WidgetProvider.exe --self-test
AntigravityHUD-Setup.exe --self-test    # Embedded payload E2E self-test
```

**`AntigravityHUD.Shared` NuGet package (GitHub Packages):**

```powershell
dotnet nuget add source "https://nuget.pkg.github.com/lionelvasko/index.json" --name github-antigravityhud
dotnet add package AntigravityHUD.Shared
```

</details>

## Architecture

```mermaid
flowchart LR
    subgraph Sources["Live Data Sources"]
        CLI["agy CLI<br/>/usage · /credits · models"]
        DOCS["antigravity.google<br/>releases · models · plans"]
        OR["OpenRouter API<br/>1M token list prices"]
    end

    subgraph Shared["AntigravityHUD.Shared (.NET 11)"]
        SYNC["AgyCliService &amp; DocsSyncService"]
        I18N["LocalizationService (EN/HU/DE)<br/>&amp; TrayMetricResolver"]
        CHART["ChartDataBuilder &amp; HudFormatters"]
        UPD["AppUpdateService &amp; InstallManifest"]
        STORE[("%LOCALAPPDATA%\AntigravityHUD<br/>cache · history · settings")]
        WATCH["FileSystemWatcher (300ms)"]
    end

    subgraph Apps["Native Windows 11 Surfaces"]
        TRAY["Tray Flyout<br/>WPF · Acrylic · ~26 MB"]
        DESK["Desktop Dashboard<br/>WinUI 3 · Mica Alt"]
        WIDG["Win11 Widget<br/>Adaptive Cards 1.5"]
        SETUP["AntigravityHUD-Setup.exe<br/>Modify &amp; Uninstall"]
    end

    CLI --> SYNC
    DOCS --> SYNC
    OR --> SYNC
    SYNC --> STORE
    STORE --> WATCH
    STORE --> CHART
    I18N --> CHART
    I18N --> TRAY
    I18N --> DESK
    I18N --> WIDG
    WATCH --> TRAY
    WATCH --> DESK
    WATCH --> WIDG
    CHART --> TRAY
    CHART --> DESK
    CHART --> WIDG
    UPD --> TRAY
    UPD --> DESK
    UPD --> SETUP
```

### Automatic Update Flow

```mermaid
sequenceDiagram
    participant App as Tray / WinUI 3 Desktop
    participant Upd as AppUpdateService
    participant GH as GitHub Releases API
    participant Setup as AntigravityHUD-Setup.exe

    App->>Upd: Startup check (background)
    Upd->>GH: GET releases/latest (+ optional token)
    alt Private / offline / up to date
        GH-->>Upd: 404 / current
        Upd-->>App: Silent skip (null)
    else New version available
        GH-->>Upd: tag_name + Setup.exe + .sha256
        Upd-->>App: Discreet banner / chip
        App->>Upd: Download + SHA-256 verification
        Upd->>Setup: --update --silent --relaunch-*
        Setup->>Setup: Preserve install-manifest.json features
        Setup-->>App: Relaunch updated version
    end
```

> [!NOTE]
> When running against a private repository without `ANTIGRAVITYHUD_UPDATE_TOKEN`, startup update checks silently skip with no errors or popups.

## Documentation & Community

| File | Description |
| --- | --- |
| [ROADMAP.md](ROADMAP.md) | Completed, upcoming, and long-term milestones |
| [CHANGELOG.md](CHANGELOG.md) | Release-by-release changelog |
| [CONTRIBUTING.md](CONTRIBUTING.md) | Local dev setup, build, tests, and PR workflow |
| [ACCESSIBILITY.md](ACCESSIBILITY.md) | Accessibility statement, keyboard shortcuts, and screen-reader notes |
| [SECURITY.md](SECURITY.md) | Privacy model, SHA-256 checks, and vulnerability reporting |
| [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md) | Community expectations |
| [LICENSE](LICENSE) | MIT License |

---

<div align="center">
  <sub>Built for Windows 11 · <b>.NET 11</b> · <b>WinUI 3</b> · <b>Fluent Design 2</b></sub>
</div>
