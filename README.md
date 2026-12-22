# Antigravity HUD

Ultra-alacsony memóriahasználatú, natív **Windows 11** system-tray flyout kisalkalmazás a **Google Antigravity** személyes fiók kvótáinak, modelljeinek, thinking effort ajánlásainak és csomagárainak gyors, egykattintásos követéséhez.

## Főbb funkciók

- **Egykattintásos Fluent Win11 panel** — DWM Acrylic háttér, lekerekített sarkok, automatikus Sötét / Világos téma, dinamikus kvótagyűrű tálcaikon (zöld ≥50%, sárga 20–49%, piros <20%).
- **Mindig naprakész adatok** — élő `agy` CLI (`-p "/usage"`, `-p "/credits"`, `models`, `--version`) + hivatalos `antigravity.google` végpontok (`releases.json`, `models.md`, `plans.md`) ETag cache-eléssel.
- **Ultra-alacsony RAM és nulla külső függőség** — `net11.0-windows` WPF + tiszta Win32 P/Invoke (nincs NuGet csomag, nincs WinForms/WebView2), elrejtéskor automatikus `EmptyWorkingSet` memóriaürítéssel (~27 MB Working Set üresjáratban).
- **Teljesen testreszabható (`⚙`)** — kapcsolható Gemini / Claude kvóták, AI kreditek, újdonságok sáv, Modellek / Effort / Árak fülek, *Csak elérhető modellek* szűrő, kompakt mód, téma és frissítési időköz.
- **Gyorsbillentyű és automatikus indulás** — globális `Win + Alt + A` gyorsbillentyű és egykattintásos **Indítás a Windows-zal** kapcsoló (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, admin jog nélkül).

## Előfeltételek

- **Windows 11** (x64)
- **.NET 11 Windows Desktop Runtime** (a forrásból fordításhoz .NET 11 SDK)
- Telepített és bejelentkezett **`agy` CLI** (személyes Google fiók):
  ```powershell
  irm https://antigravity.google/cli/install.ps1 | iex
  agy login
  ```

## Fordítás és futtatás

```powershell
dotnet publish AntigravityHUD.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o dist
.\dist\AntigravityHUD.exe
```

További parancssori kapcsolók:
- `--minimized` — csendes indítás közvetlenül a tálcára (ezt használja az automatikus Windows indítás)
- `--self-test` — headless ellenőrző mód (eredmény: `%LOCALAPPDATA%\AntigravityHUD\selftest.json`)

## Windows 11 Widgets tábla (`Win + W`)

A projekt tartalmaz egy natív **Windows 11 Widget Provider** (`WidgetProvider/`) modult is (Adaptive Cards 1.5, **kis / közepes / nagy** méret, sötét/világos téma, közös `cache.json` az asztali tálcaappal):

```powershell
# Regisztráció (Developer Mode szükséges)
powershell -ExecutionPolicy Bypass -File .\Register-Win11Widget.ps1
```

Ezután nyomd meg a **`Win + W`** billentyűt, kattints a **`+`** gombra, és tűzd ki az **Antigravity HUD** widgetet. Eltávolításhoz:

```powershell
powershell -ExecutionPolicy Bypass -File .\Unregister-Win11Widget.ps1
```

## Használat

- **Bal kattintás a tálcaikonra** vagy **`Win + Alt + A`**: panel megnyitása / elrejtése
- **Jobb kattintás a tálcaikonra**: Megnyitás, Frissítés most, Indítás a Windows-zal, Hivatalos modellek, Kilépés
- **Pin (`📌`)**: az ablak nyitva tartása; **`Esc`**: bezárás
- **CLI másolás**: a *Modellek* és *Effort* füleken egy kattintással vágólapra másolható az `agy --model ...` parancs
