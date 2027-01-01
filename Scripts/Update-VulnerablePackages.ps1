param(
    [ValidateSet("vulnerable-only", "all-outdated")]
    [string]$Mode = "vulnerable-only",
    [string]$SummaryFile = "remediation-summary.md"
)

$ErrorActionPreference = "Stop"
$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"
$env:DOTNET_NOLOGO = "1"

function Get-LatestStableNuGetVersion {
    param([string]$PackageId)
    $idLower = $PackageId.ToLowerInvariant()
    $url = "https://api.nuget.org/v3-flatcontainer/$idLower/index.json"
    try {
        $resp = Invoke-RestMethod -Uri $url -TimeoutSec 20
        $stable = @($resp.versions | Where-Object { $_ -notmatch '-' })
        if ($stable.Count -gt 0) {
            return $stable[-1]
        }
    }
    catch {
        Write-Warning "Failed to query NuGet index for ${PackageId}: $($_.Exception.Message)"
    }
    return $null
}

Write-Host "==> Scanning solution packages (mode=$Mode)..."

$vulnRaw = dotnet list AntigravityHUD.sln package --vulnerable --include-transitive --no-restore --format json
if ($LASTEXITCODE -ne 0) { throw "Failed to list vulnerable packages." }
$vulnJson = ($vulnRaw | Out-String) | ConvertFrom-Json

$outdatedRaw = dotnet list AntigravityHUD.sln package --outdated --no-restore --format json
if ($LASTEXITCODE -ne 0) { throw "Failed to list outdated packages." }
$outdatedJson = ($outdatedRaw | Out-String) | ConvertFrom-Json

# Map project path -> package id -> latest version
$outdatedLookup = @{}
foreach ($proj in $outdatedJson.projects) {
    if (-not $outdatedLookup.ContainsKey($proj.path)) {
        $outdatedLookup[$proj.path] = @{}
    }
    foreach ($fw in $proj.frameworks) {
        if ($null -eq $fw.topLevelPackages) { continue }
        foreach ($pkg in $fw.topLevelPackages) {
            if (-not [string]::IsNullOrWhiteSpace($pkg.latestVersion) -and
                $pkg.latestVersion -ne "Not found at the sources" -and
                $pkg.latestVersion -ne $pkg.resolvedVersion) {
                $outdatedLookup[$proj.path][$pkg.id] = [pscustomobject]@{
                    Id      = $pkg.id
                    Current = $pkg.resolvedVersion
                    Latest  = $pkg.latestVersion
                }
            }
        }
    }
}

$updated = New-Object System.Collections.Generic.List[string]
$skipped = New-Object System.Collections.Generic.List[string]
$attempted = @{}

# 1. Remediate vulnerable direct and transitive packages
foreach ($proj in $vulnJson.projects) {
    $projPath = $proj.path
    $projName = [System.IO.Path]::GetFileName($projPath)

    foreach ($fw in $proj.frameworks) {
        # Direct vulnerable packages
        if ($null -ne $fw.topLevelPackages) {
            foreach ($pkg in $fw.topLevelPackages) {
                if ($null -eq $pkg.vulnerabilities -or $pkg.vulnerabilities.Count -eq 0) { continue }
                $key = "$projPath::$($pkg.id)"
                if ($attempted.ContainsKey($key)) { continue }
                $attempted[$key] = $true

                $target = if ($outdatedLookup.ContainsKey($projPath) -and $outdatedLookup[$projPath].ContainsKey($pkg.id)) {
                    $outdatedLookup[$projPath][$pkg.id].Latest
                } else {
                    Get-LatestStableNuGetVersion -PackageId $pkg.id
                }

                if ([string]::IsNullOrWhiteSpace($target) -or $target -eq $pkg.resolvedVersion) {
                    $skipped.Add("- ``$projName``: ``$($pkg.id)`` ($($pkg.resolvedVersion)) — no newer stable version available")
                    continue
                }

                Write-Host "==> Updating vulnerable direct package $($pkg.id) ($($pkg.resolvedVersion) -> $target) in $projName"
                dotnet add $projPath package $pkg.id --version $target
                if ($LASTEXITCODE -eq 0) {
                    $updated.Add("| ``$projName`` | ``$($pkg.id)`` | direct (vuln) | ``$($pkg.resolvedVersion)`` | ``$target`` |")
                }
                else {
                    $skipped.Add("- ``$projName``: ``$($pkg.id)`` ($($pkg.resolvedVersion) -> $target) — dotnet add failed")
                }
            }
        }

        # Transitive vulnerable packages (pin patched stable version directly)
        if ($null -ne $fw.transitivePackages) {
            foreach ($pkg in $fw.transitivePackages) {
                if ($null -eq $pkg.vulnerabilities -or $pkg.vulnerabilities.Count -eq 0) { continue }
                $key = "$projPath::$($pkg.id)"
                if ($attempted.ContainsKey($key)) { continue }
                $attempted[$key] = $true

                $target = Get-LatestStableNuGetVersion -PackageId $pkg.id
                if ([string]::IsNullOrWhiteSpace($target) -or $target -eq $pkg.resolvedVersion) {
                    $skipped.Add("- ``$projName``: ``$($pkg.id)`` ($($pkg.resolvedVersion), transitive) — no newer stable version available")
                    continue
                }

                Write-Host "==> Pinning patched transitive package $($pkg.id) ($($pkg.resolvedVersion) -> $target) in $projName"
                dotnet add $projPath package $pkg.id --version $target
                if ($LASTEXITCODE -eq 0) {
                    $updated.Add("| ``$projName`` | ``$($pkg.id)`` | transitive (vuln) | ``$($pkg.resolvedVersion)`` | ``$target`` |")
                }
                else {
                    $skipped.Add("- ``$projName``: ``$($pkg.id)`` ($($pkg.resolvedVersion) -> $target, transitive) — dotnet add failed")
                }
            }
        }
    }
}

# 2. Optional: upgrade remaining outdated direct packages
if ($Mode -eq "all-outdated") {
    foreach ($projPath in $outdatedLookup.Keys) {
        $projName = [System.IO.Path]::GetFileName($projPath)
        foreach ($info in $outdatedLookup[$projPath].Values) {
            $key = "$projPath::$($info.Id)"
            if ($attempted.ContainsKey($key)) { continue }
            $attempted[$key] = $true

            Write-Host "==> Updating outdated direct package $($info.Id) ($($info.Current) -> $($info.Latest)) in $projName"
            dotnet add $projPath package $info.Id --version $info.Latest
            if ($LASTEXITCODE -eq 0) {
                $updated.Add("| ``$projName`` | ``$($info.Id)`` | direct (outdated) | ``$($info.Current)`` | ``$($info.Latest)`` |")
            }
            else {
                $skipped.Add("- ``$projName``: ``$($info.Id)`` ($($info.Current) -> $($info.Latest)) — dotnet add failed")
            }
        }
    }
}

if ($updated.Count -eq 0) {
    Write-Host "==> No package updates applied."
    $noOpLines = New-Object System.Collections.Generic.List[string]
    $noOpLines.Add("## Automated NuGet Package Remediation")
    $noOpLines.Add("")
    $noOpLines.Add("Mode: ``$Mode`` — no updates were applied.")
    if ($skipped.Count -gt 0) {
        $noOpLines.Add("")
        $noOpLines.Add("### Skipped")
        foreach ($s in $skipped) { $noOpLines.Add($s) }
    }
    $noOpLines | Out-File -FilePath $SummaryFile -Encoding utf8
    exit 0
}

Write-Host "==> Validating solution (restore, build, unit tests)..."
dotnet restore AntigravityHUD.sln -r win-x64
if ($LASTEXITCODE -ne 0) {
    git checkout -- .
    throw "Restore failed after package updates; changes reverted."
}

dotnet build AntigravityHUD.sln -c Release --no-restore
if ($LASTEXITCODE -ne 0) {
    git checkout -- .
    throw "Release build failed after package updates; changes reverted."
}

dotnet test tests/AntigravityHUD.Shared.Tests/AntigravityHUD.Shared.Tests.csproj -c Release --no-build --no-restore
if ($LASTEXITCODE -ne 0) {
    git checkout -- .
    throw "Unit tests failed after package updates; changes reverted."
}

# Re-check remaining vulnerabilities
$postRaw = dotnet list AntigravityHUD.sln package --vulnerable --include-transitive --no-restore --format json
$postJson = ($postRaw | Out-String) | ConvertFrom-Json
$remaining = 0
foreach ($proj in $postJson.projects) {
    foreach ($fw in $proj.frameworks) {
        foreach ($section in @($fw.topLevelPackages, $fw.transitivePackages)) {
            if ($null -eq $section) { continue }
            foreach ($pkg in $section) {
                if ($null -ne $pkg.vulnerabilities) { $remaining += $pkg.vulnerabilities.Count }
            }
        }
    }
}

$lines = New-Object System.Collections.Generic.List[string]
$lines.Add("## Automated NuGet Package Remediation")
$lines.Add("")
$lines.Add("Mode: ``$Mode``")
$lines.Add("")
$lines.Add("| Project | Package | Kind | Previous | Updated |")
$lines.Add("|---|---|---|---|---|")
foreach ($u in $updated) { $lines.Add($u) }
$lines.Add("")
$lines.Add("### Validation")
$lines.Add("- ``dotnet restore AntigravityHUD.sln -r win-x64``: passed")
$lines.Add("- ``dotnet build AntigravityHUD.sln -c Release --no-restore``: passed")
$lines.Add("- ``dotnet test AntigravityHUD.Shared.Tests.csproj -c Release``: passed")
$lines.Add("- Remaining vulnerable package references: **$remaining**")
if ($skipped.Count -gt 0) {
    $lines.Add("")
    $lines.Add("### Skipped")
    foreach ($s in $skipped) { $lines.Add($s) }
}

$lines | Out-File -FilePath $SummaryFile -Encoding utf8
Write-Host "==> Remediation complete. Updated=$($updated.Count), RemainingVulnerabilities=$remaining"
