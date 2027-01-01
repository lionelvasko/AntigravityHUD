# Accessibility Statement

## Commitment

**Antigravity HUD** aims to be accessible and comfortable to use across all four native Windows 11 surfaces: the **WinUI 3 Desktop dashboard**, the **WPF System Tray flyout**, the **Windows 11 Widgets Board card** (`Win + W`), and the **Fluent 2 Installer / Uninstaller**.

## Supported Environments & Accessibility Features

- **Platform:** Windows 11 (x64) with .NET 11 and Windows App SDK.
- **Themes & Contrast:** Automatic Dark and Light theme following Windows system settings, plus manual override (`System` / `Dark` / `Light`).
- **Color-Independent Status:** Quota tiers and limits are always paired with numeric percentages and text labels (e.g., `92%`, `Weekly cap reached`, `CLI error`), never communicated by color alone.
- **Keyboard Navigation:**
  - Global hotkey (`Win + Alt + A`) toggles the System Tray flyout.
  - `Esc` dismisses the System Tray flyout.
  - Standard keyboard focus and navigation via WinUI 3 `NavigationView` and WPF controls across desktop pages and settings.
- **Assistive Technologies:** Built on native WinUI 3 and WPF controls backed by Windows UI Automation for screen readers such as **Microsoft Narrator** and **NVDA**.
- **Localization:** Full UI localization in English (`en`), Hungarian (`hu`), and German (`de`).

## Known Limitations

- **Custom Charts & Visuals:** Custom-drawn vector charts (trend curves, effort matrix, radial gauges) and generated radial gauge PNGs inside the Windows 11 Widget card can be further improved with richer `AutomationProperties.Name` and descriptive screen-reader announcements.
- **Windows 11 Widgets Board Host:** Contrast, font scaling, focus rings, and card padding inside the `Win + W` Widgets Board are governed by the Windows Widgets host rather than Antigravity HUD directly.

## Reporting Accessibility Barriers

If you run into an accessibility barrier, please open an issue via [GitHub Issues](https://github.com/lionelvasko/AntigravityHUD/issues/new/choose). To help us reproduce and fix it quickly, please include:

- **Component:** Tray Flyout, WinUI 3 Desktop, Windows 11 Widget, or Installer.
- **Environment:** Windows 11 build/version, display scaling (DPI), and theme (Dark / Light / High Contrast).
- **Assistive technology:** e.g., Narrator, NVDA, Keyboard only, Magnifier (if applicable).
- **Steps to reproduce:** what you expected to happen and what happened instead.

## Contributor Guidelines

When submitting UI changes in a Pull Request, please verify:

- Interactive controls are reachable and operable by keyboard with visible focus states.
- Text and icons remain legible in both **Dark** and **Light** themes.
- Status colors are always paired with concise text or numeric labels.
- New visual or custom-drawn elements provide appropriate `AutomationProperties` or alternative text descriptions.
