# AntigravityHUD — CI/CD Pipeline, Automatic Releases, GitHub Packages & Branch Protection

- **Dátum:** 2026-12-23
- **Branch:** `ci_cd_and_releases` → Pull Request `main`-be
- **Alap:** `origin/main` (`cdd420b`, PR #2 után)

## 1. Cél

1. **Minden `main`-be irányuló PR automatikus tesztelése** (`ci.yml`): `.NET 11` restore, Release build, xUnit tesztek (TRX riporttal), `AntigravityHUD.Shared` NuGet csomagolás, `AntigravityHUD-Setup.exe` telepítő build és headless E2E `--self-test`.
2. **Automatikus GitHub Release generálás** (`release.yml` + `release-drafter.yml`): `v*.*.*` tag push-ra (vagy kézi `workflow_dispatch`-re) elkészíti a telepítőt, `.sha256` hash-t, hordozható zip archívumokat (`Tray`, `Desktop`, `Widget`) és a `.nupkg` csomagot.
3. **GitHub Packages integráció** (`packages.yml`): az `AntigravityHUD.Shared` könyvtárat NuGet csomagként publikálja a `https://nuget.pkg.github.com/lionelvasko/index.json` registry-be (`GITHUB_TOKEN` + `packages: write`).
4. **`main` branch védelem és repó beállítások:** közvetlen push tiltva (adminoknak is), csak PR-en keresztül + zöld `build-and-test` checkkel merge-elhető, force-push és törlés tiltva, `delete_branch_on_merge`, `allow_auto_merge`, `allow_update_branch`, Dependabot security alert & fixek engedélyezve.

## 2. Fájlok

- `.github/workflows/ci.yml` — kötelező PR check (`build-and-test`)
- `.github/workflows/packages.yml` — `AntigravityHUD.Shared` publikálása GitHub Packages-be
- `.github/workflows/release.yml` — verziózott GitHub Release + csatolt telepítő / zip / NuGet
- `.github/workflows/release-drafter.yml` + `.github/release-drafter.yml` — automatikus draft release jegyzetek
- `.github/dependabot.yml` — heti NuGet és GitHub Actions frissítés
- `.github/CODEOWNERS` — `* @lionelvasko`

## 3. Verifikáció

- Helyi `dotnet build AntigravityHUD.sln -c Release`, `dotnet test`, `dotnet pack` → 0 warning, 0 error.
- GitHub API visszajelzés a branch protection és repo settings beállításokról.
- **Élő GitHub Actions `CI` futás** a PR #3-on `windows-latest` runneren → zöld `build-and-test` check!
