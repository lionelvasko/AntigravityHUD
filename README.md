<div align="center">

<p>
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/readme/hero-dark.png">
  <source media="(prefers-color-scheme: light)" srcset="assets/readme/hero-light.png">
  <img src="assets/readme/hero-dark.png" alt="Antigravity HUD — Natív Windows 11 kvóta, trend és ármonitor" width="100%">
</picture>
</p>

<a href="https://dotnet.microsoft.com/"><img src="https://img.shields.io/badge/.NET-11.0-60a5fa?style=flat-square&labelColor=0c0e12&logo=dotnet&logoColor=white" alt=".NET 11"></a>
<a href="https://www.microsoft.com/windows"><img src="https://img.shields.io/badge/Windows_11-WinUI_3_%2B_Mica_Alt-34d399?style=flat-square&labelColor=0c0e12&logo=windows11&logoColor=white" alt="Windows 11 WinUI 3"></a>
<a href="https://github.com/lionelvasko/AntigravityHUD/actions/workflows/ci.yml"><img src="https://img.shields.io/github/actions/workflow/status/lionelvasko/AntigravityHUD/ci.yml?branch=main&label=CI%20build%20%26%20test&style=flat-square&labelColor=0c0e12&color=34d399" alt="CI status"></a>
<a href="https://github.com/lionelvasko/AntigravityHUD/releases"><img src="https://img.shields.io/badge/release-v1.1.0-a78bfa?style=flat-square&labelColor=0c0e12" alt="Release v1.1.0"></a>
<a href="https://github.com/lionelvasko/AntigravityHUD"><img src="https://img.shields.io/badge/idle_RAM-~26_MB-34d399?style=flat-square&labelColor=0c0e12" alt="Idle RAM ~26 MB"></a>
<a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-60a5fa?style=flat-square&labelColor=0c0e12" alt="MIT License"></a>

<br/><br/>

<a href="https://github.com/lionelvasko/AntigravityHUD/releases/latest"><img src="assets/readme/badge-installer.svg" alt="Windows 11 Telepítő - AntigravityHUD-Setup.exe" height="44"></a>
&nbsp;
<a href="#winui-3-mica-alt-dashboard"><img src="assets/readme/badge-winui3.svg" alt="WinUI 3 + Mica Alt" height="44"></a>
&nbsp;
<a href="https://github.com/lionelvasko/AntigravityHUD/packages"><img src="assets/readme/badge-packages.svg" alt="GitHub Packages - AntigravityHUD.Shared" height="44"></a>

<br/><br/>

[Miért ez?](#miért-antigravity-hud) · [Bemutató](#vizuális-bemutató) · [Modulok](#modulok-összehasonlítása) · [Telepítés](#gyors-telepítés) · [Architektúra](#architektúra) · [Ütemterv](ROADMAP.md) · [Változásnapló](CHANGELOG.md)

</div>

---

## Miért Antigravity HUD?

A Google Antigravity kvótái, reset időablakai és modell-árfolyamai sokszor pont akkor kellenek, amikor mélyen benne vagy egy kódolási sprintben — nem akarsz böngészőt nyitni vagy terminálparancsokat írogatni.

Az **Antigravity HUD** teljesen helyi (*local-first*), **zéró telemetriával** dolgozó, natív **Windows 11 / .NET 11** alkalmazáscsalád:

- A háttérben egy mindössze **~26 MB private RAM**-ot fogyasztó **Fluent 2 tálca-flyout** figyel `Win + Alt + A` gyorsbillentyűvel.
- Amikor mélyebb elemzésre vágysz, egy kattintással megnyílik a valódi **WinUI 3 + Mica Alt** ablakos dashboard vektoros grafikonokkal — bezárásakor azonnal 0 MB memóriát foglal.
- Ha pedig a `Win + W` Widgets táblát preferálod, ugyanabból a közös `cache.json`-ből táplálkozik a natív **Adaptive Cards 1.5** widget is.
- A telepítőben **szabadon kiválaszthatod** melyik 1, 2 vagy 3 modul kerüljön fel, és újrafuttatással bármikor módosíthatod.

## Vizuális bemutató

### WinUI 3 Mica Alt Dashboard

<p align="center">
  <img src="assets/readme/showcase-desktop.png" alt="Antigravity HUD WinUI 3 Mica Alt Dashboard bemutató" width="100%">
</p>

Valódi **`MicaBackdrop (BaseAlt)`** áttetszőség, dinamikus Sötét / Világos témaváltás, 6 dedikált oldal (*Áttekintés*, *Kvóták*, *Modellek*, *Effort*, *Árak*, *Beállítások*) és 4 natív vektoros grafikon:

- **Radial Donut Gauges** — 5 órás és heti kvóta körgyűrűk tabuláris számokkal és reset visszaszámlálóval.
- **Kvóta alakulás (Area / Line Trend)** — 24 órás és 7 napos görbe (`history.json`) interaktív hover readouttal.
- **API költség összehasonlító oszlopdiagram** — élő OpenRouter árak (`Blended 3:1` / `Output` / `Input` rendezéssel) és burn szorzóval.
- **Effort Mátrix** — 1–5 skálás vizuális összehasonlítás (**Sebesség · Mélység · Kvótaigény**).

### Teljes ökoszisztéma — egyetlen telepítőben

<p align="center">
  <img src="assets/readme/showcase-ecosystem.png" alt="Antigravity HUD Tray Flyout, Windows 11 Widget és Komponens-választós Telepítő" width="100%">
</p>

## Modulok összehasonlítása

| Modul | Technológia | Háttér / Dizájn | RAM használat | Grafikonok | Ideális használat |
| --- | --- | --- | --- | --- | --- |
| **Tray Flyout** | WPF (`net11.0-windows`) | DWM Acrylic, Fluent 2 | **~26 MB** (private) | 2×2 körgyűrű, 5-pontos effort, ár-sávok | Mindennapi gyors ránézés (`Win + Alt + A`) |
| **Desktop Dashboard** | WinUI 3 (`Windows App SDK 1.8`) | **Mica Alt** (`BaseAlt`) | ~209 MB *(csak nyitva)* | 4 vektoros chart (gauge, trend, bar, mátrix) | Elemzés, modellek keresése, árak |
| **Widgets Tábla** | Adaptive Cards 1.5 | Natív Win11 Widgets | Host-kezelt | KPI kártyák + kompakt ártáblázat | Állandó áttekintés a `Win + W` panelen |
| **Telepítő (`Setup.exe`)** | WPF Single-File (`net11.0-windows`) | Fluent 2 Acrylic | Futásidőben | Komponens státusz badge-ek | Telepítés, módosítás, auto-update, uninstall |

## Főbb funkciók

**Kvótakövetés & Grafikonok**
- Élő `agy` CLI (`-p "/usage"`, `-p "/credits"`, `models`, `--version`) szinkron, Gemini és Claude / 3rd-party csoportokkal.
- Automatikus **7 napos előzménynaplózás** (`history.json`, 10 perces duplikáció-szűréssel és 500 pontos limittel).
- Dinamikus kvótagyűrű tálcaikon: smaragdzöld (`≥50%`), borostyán (`20–49%`), piros (`<20%`), választható metrikával (`Auto` / `Gemini` / `Claude` × `Min` / `5h` / `weekly`) és színkódolt középső ponttal (kék = Gemini, narancs = Claude, semleges = Auto).
- **Többnyelvű felület (`Magyar` / `English` / `Deutsch`)** — élőben szinkronizált nyelvváltó (`settings.json`) a Tray flyout, a tálca menü, a WinUI 3 Desktop és a Windows 11 Widget között.
- **Fluent Windows 11 Widget (`Win + W`)** — dupla fejléc nélküli, szellős `emphasis` kártyák, inline anti-aliased PNG progress bar-ok és tördelésmentes élő ártáblázat.
- Adaptív Tray fejléc: a *Kvóták* fülön nagy körgyűrűk, a többi fülön egysoros kompakt sáv.

**Modellek & Thinking Effort**
- Élő katalógus-szinkron a hivatalos `antigravity.google` végpontokról (`releases.json`, `models.md`, `plans.md`) ETag cache-eléssel.
- Keresés, szolgáltató- és *Csak elérhető modellek* szűrő, kontextus-méret, ajánlott effort chipek.
- Egykattintásos `agy --model ...` CLI parancs másolás vágólapra, vizuális 1–5 skálás döntési mátrixszal.

**Élő API Árak & Csomagok**
- OpenRouter élő `1M token` listaárak (**Input / Output+Thinking / Cache / Blended 3:1**) és relatív kvóta-szorzó (`1.0×`–`2.7×`).
- Az **Orchestrator** súlyozott (~25% Neon + ~75% Helium) költségbecslése valós időben.
- Személyes Google AI csomag-áttekintő (*Free → Plus → Pro → Ultra 5× / 20×*).

**Telepítő, Módosítás & Auto-Update**
- **`AntigravityHUD-Setup.exe`** admin jog nélkül telepít (`%LOCALAPPDATA%\Programs\AntigravityHUD`), választható komponensekkel (1, 2 vagy mindhárom).
- **Újrafuttatás = Módosítás mód:** az `install-manifest.json` alapján előre jelöli a telepített modulokat — bármikor adhatsz hozzá vagy vehetsz ki komponenst.
- **Külön `Uninstall.exe`** + Windows *Telepített alkalmazások* bejegyzés (`ModifyPath`, `UninstallString`), opcionális adatmappa-törléssel.
- **Indításkori automatikus frissítés-ellenőrzés** SHA-256 ellenőrzéssel, diszkrét sávval és opcionális csendes automatikus telepítéssel.

## Gyors telepítés

### 1. Ajánlott — `AntigravityHUD-Setup.exe`

Töltsd le a legfrissebb `AntigravityHUD-Setup.exe` telepítőt a [**Releases**](https://github.com/lionelvasko/AntigravityHUD/releases/latest) oldalról, majd indítsd el:

1. Pipáld be a kívánt komponenseket (**Tray**, **WinUI 3 Dashboard**, **Windows 11 Widget**).
2. Válaszd ki a mappát, Start Menü / Asztal parancsikonokat és a Windows-zal indulást.
3. Később bármikor futtasd újra a telepítőt (vagy Windows *Alkalmazások → Módosítás*) a komponensek hozzáadásához vagy eltávolításához.

> [!TIP]
> A gyorspanel bármikor előhívható a **`Win + Alt + A`** billentyűkombinációval. A Windows 11 Widget regisztrációjához engedélyezd a **Developer Mode**-ot (*Beállítások → Rendszer → Fejlesztőknek*), majd nyomj **`Win + W`**-t és tűzd ki az **Antigravity HUD** widgetet.

### 2. Forrásból fordítás (.NET 11 SDK)

```powershell
# Klónozás, build és tesztek
git clone https://github.com/lionelvasko/AntigravityHUD.git
cd AntigravityHUD

dotnet restore AntigravityHUD.sln -r win-x64
dotnet build AntigravityHUD.sln -c Release --no-restore
dotnet test tests/AntigravityHUD.Shared.Tests/AntigravityHUD.Shared.Tests.csproj -c Release --no-build --no-restore

# Teljes telepítő (.exe + .sha256) csomagolása mindhárom modullal
powershell -ExecutionPolicy Bypass -File .\Scripts\Build-Installer.ps1 -Version "1.1.0"
.\dist-installer\AntigravityHUD-Setup.exe
```

<details>
<summary><b>Parancssori kapcsolók és NuGet csomag használata</b></summary>

```powershell
# Telepítő / módosító / eltávolító CLI
AntigravityHUD-Setup.exe --modify
AntigravityHUD-Setup.exe --install --silent --features tray,desktop
AntigravityHUD-Setup.exe --update --silent --relaunch-tray
Uninstall.exe --uninstall --silent --delete-data

# Alkalmazás kapcsolók
AntigravityHUD.exe --minimized          # Csendes indítás a tálcára
AntigravityHUD.exe --self-test          # Tray headless ellenőrzés
AntigravityHUD.Desktop.exe --self-test  # Desktop headless ellenőrzés
AntigravityHUD.WidgetProvider.exe --self-test
AntigravityHUD-Setup.exe --self-test    # Beágyazott payload E2E teszt
```

**`AntigravityHUD.Shared` NuGet csomag (GitHub Packages):**

```powershell
dotnet nuget add source "https://nuget.pkg.github.com/lionelvasko/index.json" --name github-antigravityhud
dotnet add package AntigravityHUD.Shared
```

</details>

## Architektúra

```mermaid
flowchart LR
    subgraph Sources["Élő adatforrások"]
        CLI["agy CLI<br/>/usage · /credits · models"]
        DOCS["antigravity.google<br/>releases · models · plans"]
        OR["OpenRouter API<br/>1M token listaárak"]
    end

    subgraph Shared["AntigravityHUD.Shared (.NET 11)"]
        SYNC["AgyCliService &amp; DocsSyncService"]
        CHART["ChartDataBuilder &amp; HudFormatters"]
        UPD["AppUpdateService &amp; InstallManifest"]
        STORE[("%LOCALAPPDATA%\AntigravityHUD<br/>cache · history · settings")]
        WATCH["FileSystemWatcher (300ms)"]
    end

    subgraph Apps["Natív Windows 11 felületek"]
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
    WATCH --> TRAY
    WATCH --> DESK
    CHART --> TRAY
    CHART --> DESK
    CHART --> WIDG
    UPD --> TRAY
    UPD --> DESK
    UPD --> SETUP
```

### Automatikus frissítési folyamat

```mermaid
sequenceDiagram
    participant App as Tray / WinUI 3 Desktop
    participant Upd as AppUpdateService
    participant GH as GitHub Releases API
    participant Setup as AntigravityHUD-Setup.exe

    App->>Upd: Indításkori ellenőrzés (háttérben)
    Upd->>GH: GET releases/latest (+ opcionális token)
    alt Privát / offline / nincs új verzió
        GH-->>Upd: 404 / aktuális
        Upd-->>App: Csendes folytatás (null)
    else Új verzió elérhető
        GH-->>Upd: tag_name + Setup.exe + .sha256
        Upd-->>App: Diszkrét frissítési sáv / chip
        App->>Upd: Letöltés + SHA-256 ellenőrzés
        Upd->>Setup: --update --silent --relaunch-*
        Setup->>Setup: install-manifest.json feature-ök megtartása
        Setup-->>App: Frissített verzió újraindítása
    end
```

> [!NOTE]
> Az automatikus frissítés-ellenőrzés privát repó esetén hitelesítés nélkül (`ANTIGRAVITYHUD_UPDATE_TOKEN` környezeti változó nélkül) csendben átugrik, így offline vagy privát környezetben sem akad meg és nem dob hibaüzenetet.

## Dokumentáció és közösség

| Fájl | Tartalom |
| --- | --- |
| [ROADMAP.md](ROADMAP.md) | Elkészült, következő (`v1.2.0`) és hosszú távú tervek |
| [CHANGELOG.md](CHANGELOG.md) | Verzióról verzióra részletes változásnapló |
| [CONTRIBUTING.md](CONTRIBUTING.md) | Fejlesztési környezet, build, teszt és PR folyamat |
| [SECURITY.md](SECURITY.md) | Adatvédelem, SHA-256 ellenőrzés és sérülékenység-bejelentés |
| [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md) | Közösségi irányelvek |
| [LICENSE](LICENSE) | MIT Licenc |

---

<div align="center">
  <sub>Készült ❤️-vel Windows 11-re · <b>.NET 11</b> · <b>WinUI 3</b> · <b>Fluent Design 2</b></sub>
</div>
