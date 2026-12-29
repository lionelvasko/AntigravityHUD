# Változásnapló (Changelog)

A projekt a [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) formátumot és a [Szemantikus Verziózást](https://semver.org/) követi.

## [Unreleased]

### Újdonságok
- **Többnyelvű felület (`Magyar` / `English` / `Deutsch`)**: közös `LocalizationService` 100%-os kulcsparitással az összes modulban (`Shared`, `Tray`, `Desktop` WinUI 3, `Widget`), perzisztálva a `settings.json`-ban, élő keresztfolyamat-szinkronnal és tálca jobb-klikk almenüvel.
- **Választható tálcaikon metrika**: `Auto (min)` / `Gemini` / `Claude` forrás és `Minimum` / `5 órás` / `Heti` időablak választás a Beállításokban és a tálca almenüben; színkódolt középső pont a 32×32 kvótagyűrű ikonon (kék = Gemini, narancs = Claude, semleges = Auto).
- **Megújult Fluent Windows 11 Widget**: dupla `"Antigravity HUD"` fejléc eltávolítása, szellős `PaddedEmphasisCard` keret (6×8 px padding + 8 px kártyaközök), külső függőség nélküli anti-aliased inline PNG progress bar-ok és státuszpontok, tördelésmentes ártáblázat és élő `settings.json` / `cache.json` `FileSystemWatcher` szinkron.

## [1.1.0] - 2026-12-23

### Újdonságok
- **Közös `.NET 11` architektúra (`PR #1`)**: `AntigravityHUD.sln` struktúra (`Shared`, `Tray`, `Desktop`, `Widget`, `Shared.Tests`) zéró üzleti-logika duplikációval, 7 napos `history.json` előzménynaplózással és `FileSystemWatcher` keresztfolyamat-szinkronnal.
- **Új WinUI 3 Mica Alt Desktop dashboard (`PR #1`)**: natív unpackaged WinUI 3 alkalmazás (`Windows App SDK 1.8`), `MicaBackdrop (BaseAlt)` áttetszőség, egyedi címsor, dinamikus Sötét/Világos téma (`ThemeBrushHelper`), 6 dedikált oldal és 4 vektoros grafikon (`RadialGaugeControl`, `QuotaTrendChartControl`, `ModelCostBarChartControl`, `EffortMatrixControl`).
- **Modernizált Fluent 2 Tray flyout (`PR #1`)**: nyugodt kétszintű DWM Acrylic dizájn, adaptív fejléc (körgyűrű gauge-ok a *Kvóták* fülön, egysoros státuszsáv a többi fülön), 5-pontos effort indikátor, egykattintásos átváltás a WinUI 3 ablakra.
- **Komponens-választós Fluent 2 telepítő & Uninstall (`PR #2`)**: `AntigravityHUD-Setup.exe` beágyazott payloaddal, szabadon kombinálható modulokkal (`Tray`, `Desktop`, `Widget`), újrafuttatható módosítás móddal (`install-manifest.json`), külön `Uninstall.exe`-vel és `HKCU\...\Uninstall\AntigravityHUD` regisztrációval.
- **Indításkori automatikus frissítés (`PR #2`)**: `AppUpdateService` GitHub Releases + `file://` feed támogatással, SHA-256 ellenőrzéssel, diszkrét frissítési sávval és opcionális csendes automatikus telepítéssel.
- **CI/CD pipeline, Release & GitHub Packages (`PR #3`)**: PR-eket ellenőrző `ci.yml` (`build-and-test`), automatikus `release.yml`, `packages.yml` (`AntigravityHUD.Shared` NuGet), `release-drafter.yml`, `dependabot.yml`, `CODEOWNERS` és `main` branch-védelem.
- **Teljes repó arculatfrissítés (`PR #4`)**: dark/light `<picture>` hero képek, generált bemutató illusztrációk, custom SVG badge-ek, Mermaid architektúra- és szekvenciadiagramok, `LICENSE`, `ROADMAP.md`, `CONTRIBUTING.md`, `SECURITY.md`, `CODE_OF_CONDUCT.md` és Issue/PR sablonok.

## [1.0.0] - 2026-12-22

### Első kiadás
- Pehelysúlyú WPF system-tray flyout élő `agy` CLI kvótákkal, `antigravity.google` dokumentáció-szinkronnal és OpenRouter token árazással.
- Natív Windows 11 Widgets tábla (`Win + W`, Adaptive Cards 1.5, kis/közepes/nagy méret).
