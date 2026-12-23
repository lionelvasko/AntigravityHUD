# AntigravityHUD — .NET 11 Shared Architektúra, Modern Fluent 2 Tray & WinUI 3 Mica Desktop

- **Dátum:** 2026-12-23
- **Branch:** `winui3_desktop_architecture` → Pull Request `main`-be
- **Cél:** Az elavult, zsúfolt tálcapanel modernizálása, egy új, natív **WinUI 3 + Mica Alt** ablakos dashboard létrehozása grafikonokkal, valamint a kódkettőzés teljes megszüntetése a Tray, Desktop és Widget modulok között.

## 1. Intent és háttér

A korábbi egyprojektes WPF tálcaalkalmazás több egymásba ágyazott, éles szegélyű dobozt és túl sűrű szövegfalakat használt, miközben a `WidgetProvider` `<Compile Include>` linkeléssel és duplikált JSON/P/Invoke kóddal élt. A felhasználó két fő irányt kért:

1. **Ablakos nézet WinUI 3-mal** — Mica átlátszóság, kerekített sarkok, grafikonok és ábrák minden releváns helyen.
2. **Duplikációmentes architektúra + modern UI** — a tálcapanel megújítása Fluent Design 2 elvek szerint (`Shared`, `Tray`, `Desktop`, `Widget`).

## 2. Architektúra döntés (A opció)

| Opció | Előny | Hátrány | Döntés |
| --- | --- | --- | --- |
| **A — Külön `Shared` + könnyű WPF `Tray` + WinUI 3 `Desktop` + `Widget`** | Ultra-alacsony (~27 MB) háttér-RAM, valódi WinUI 3 Mica Alt élmény, nulla üzleti-logika duplikáció | Két vékony UI réteg | **Kiválasztva** |
| B — Egységes WinUI 3 alkalmazás (Tray + ablak egyben) | Egyetlen UI kódbázis | ~80–120 MB állandó háttér-RAM, kevésbé natív flyout viselkedés | Elvetve |

### Projektstruktúra (`AntigravityHUD.sln`)

```text
AntigravityHUD.sln
├── src/
│   ├── AntigravityHUD.Shared/      (net11.0-windows)
│   ├── AntigravityHUD.Tray/        (net11.0-windows, WPF, AssemblyName=AntigravityHUD)
│   ├── AntigravityHUD.Desktop/     (net11.0-windows10.0.22621.0, WinUI 3, WindowsAppSDK 1.8)
│   └── AntigravityHUD.Widget/      (net11.0-windows10.0.22621.0, WindowsAppSDK 1.8)
└── tests/
    └── AntigravityHUD.Shared.Tests/ (net11.0-windows, xUnit)
```

- **Egységes .NET 11 célplatform:** a felhasználó kifejezett kérésére minden projekt `.NET 11` (`net11.0-windows` / `net11.0-windows10.0.22621.0`) célkeretrendszerre épül.
- **Unpackaged WinUI 3:** `WindowsPackageType=None`, `WindowsAppSDKSelfContained=true` — külön MSIX telepítés nélkül fut `.exe`-ből, előkészítve a későbbi telepítő (2. branch) számára.
- **Közös adatmappa és élő szinkron:** `%USERPROFILE%\AppData\Local\AntigravityHUD\` (`settings.json`, `cache.json`, új 7 napos `history.json`), `FileSystemWatcher` alapú (300 ms debounce) keresztfolyamat-szinkronnal és `EventWaitHandle` IPC-vel.

## 3. Fluent Design 2 alapelvek

- **Kétszintű eleváció:** DWM Acrylic (Tray) és **Mica Alt** (`MicaKind.BaseAlt`, Desktop) háttér felett lágy, áttetsző kártyák erős kontúr nélkül (`12px` lekerekítés, whisper-subtle szegély).
- **Adaptív fejléc a Tray flyoutban:** a *Kvóták* fülön vektoros körgyűrű gauge-ok látszanak; a *Modellek*, *Effort* és *Árak* füleken egysoros státuszsávvá csukódik, így a felület >75%-a a tényleges tartalomé.
- **Natív vektoros grafikonok (külső chart-bloat nélkül):**
  1. `RadialGaugeControl` — kvóta körgyűrűk (5 órás / heti, tabuláris számok)
  2. `QuotaTrendChartControl` — 24 órás / 7 napos kvótafogyási görbe area-fill-lel és hover readouttal
  3. `ModelCostBarChartControl` — horizontális API-költség és burn-szorzó összehasonlító diagram (`Blended 3:1` / `Output` / `Input`)
  4. `EffortMatrixControl` — 5-pontos **Sebesség vs Mélység vs Kvótaigény** vizuális mátrix

## 4. Visszafelé kompatibilitás és tesztelés

- A `settings.json` és `cache.json` JSON sémája (`CamelCase`) 100%-ban megmarad.
- A `Startup` regisztráció mindig a könnyű Tray `AntigravityHUD.exe --minimized` indítását állítja be (a Desktop beállításokból is).
- Verifikáció: `dotnet build AntigravityHUD.sln -c Release`, `dotnet test`, valamint `--self-test` minden alkalmazásra (Tray, Desktop, Widget).
