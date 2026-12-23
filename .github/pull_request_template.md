## Összefoglaló

<!-- Röviden írd le, mit változtat ez a Pull Request és miért. -->

## Érintett modulok
- [ ] `AntigravityHUD.Shared`
- [ ] `AntigravityHUD.Tray`
- [ ] `AntigravityHUD.Desktop` (WinUI 3)
- [ ] `AntigravityHUD.Widget`
- [ ] `AntigravityHUD.Installer`
- [ ] CI/CD / Dokumentáció

## Ellenőrzőlista
- [ ] `dotnet build AntigravityHUD.sln -c Release` hibák és figyelmeztetések nélkül lefutott
- [ ] `dotnet test tests/AntigravityHUD.Shared.Tests` minden teszt zöld
- [ ] Releváns `--self-test` vagy képernyőfotó ellenőrizve (UI módosításnál)
- [ ] A kötelező `build-and-test` GitHub Actions check zöld
