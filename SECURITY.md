# Biztonsági szabályzat (Security Policy)

## Támogatott verziók

| Verzió | Biztonsági frissítések |
| --- | --- |
| `1.1.x` | Támogatott |
| `< 1.1.0` | Nem támogatott |

## Adatvédelem és architektúra

- **Helyi működés (local-first):** minden beállítás, cache és előzmény kizárólag a felhasználó `%LOCALAPPDATA%\AntigravityHUD\` mappájában tárolódik.
- **Zéró telemetria:** az alkalmazás nem küld használati statisztikát, hibajelentést vagy hitelesítési adatot harmadik félhez.
- **Biztonságos frissítés:** az `AppUpdateService` letöltés után ellenőrzi az `AntigravityHUD-Setup.exe.sha256` ellenőrző összeget (ha elérhető), és eltérés esetén azonnal törli a fájlt.
- **Zip-slip védelem:** a telepítő minden archívum-kicsomagolási útvonalat validál a célkönyvtárra nézve.

## Sérülékenység bejelentése

Ha biztonsági hibát találsz, kérjük **ne nyiss nyilvános Issue-t**. Jelentsd privát módon a GitHub **Security Advisories** felületén keresztül, és rövid időn belül visszajelzünk.
