# Ütemterv (Roadmap)

## Kész (`v1.1.0`)
- [x] Duplikációmentes `.NET 11` solution (`Shared`, `Tray`, `Desktop`, `Widget`, `Tests`)
- [x] Modern Fluent 2 Tray flyout adaptív körgyűrű gauge-okkal (~26 MB private RAM)
- [x] WinUI 3 + Mica Alt asztali dashboard 4 natív vektoros grafikonnal
- [x] Windows 11 Widgets tábla (`Win + W`, Adaptive Cards 1.5)
- [x] Komponens-választós Fluent 2 telepítő (`AntigravityHUD-Setup.exe`), módosítás mód & `Uninstall.exe`
- [x] Indításkori automatikus frissítés-ellenőrzés SHA-256 ellenőrzéssel
- [x] GitHub Actions CI/CD, automatikus Release, GitHub Packages (NuGet) & `main` branch-védelem

## Következő (`v1.2.0`)
- [ ] **WinGet csomag** (`winget install LionelVasko.AntigravityHUD`) automatizált manifest PR-rel
- [ ] **Nyelvválasztó (HU / EN)** a Beállításokban, teljes UI lokalizációval
- [ ] **Kvóta-előzmény export** (CSV / JSON) és napi fogyási statisztika a WinUI 3 dashboardon
- [ ] **Értesítési küszöbök** (natív Windows 11 toast riasztás pl. <20% kvótánál)

## Tervezett (`v2.0.0+`)
- [ ] **Kódaláírási tanúsítvány** (`SmartScreen` figyelmeztetésmentes telepítő)
- [ ] **Több Google fiók profil** gyors váltása egy felületen
- [ ] **ARM64 Windows 11** natív buildek (Snapdragon X Elite)
