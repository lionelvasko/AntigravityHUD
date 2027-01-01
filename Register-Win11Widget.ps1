param(
    [string]$Version = ""
)

$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"

$Root = $PSScriptRoot
$Proj = Join-Path $Root "src\AntigravityHUD.Widget\AntigravityHUD.WidgetProvider.csproj"
$AssetsSrc = Join-Path $Root "src\AntigravityHUD.Widget\Assets"
$ManifestSrc = Join-Path $Root "src\AntigravityHUD.Widget\AppxManifest.xml"
$OutDir = Join-Path $Root "dist-widget"

if ([string]::IsNullOrWhiteSpace($Version)) {
    try {
        [xml]$projXml = Get-Content -LiteralPath $Proj -Raw -Encoding UTF8
        $Version = ($projXml.Project.PropertyGroup.Version | Where-Object { -not [string]::IsNullOrWhiteSpace($_) } | Select-Object -First 1)
    }
    catch { }
    if ([string]::IsNullOrWhiteSpace($Version)) {
        $Version = "1.2.0"
    }
}

if (-not (Test-Path (Join-Path $AssetsSrc "WidgetPreview.png"))) {
    & (Join-Path $Root "Scripts\Generate-WidgetAssets.ps1") -OutDir $AssetsSrc
}

Write-Host "Publishing AntigravityHUD.WidgetProvider..."
dotnet publish $Proj -c Release -r win-x64 -p:Version=$Version -o $OutDir
if ($LASTEXITCODE -ne 0) { throw "Widget publish failed." }

$ManifestDest = Join-Path $OutDir "AppxManifest.xml"
Copy-Item $ManifestSrc -Destination $ManifestDest -Force
& (Join-Path $Root "Scripts\Sync-WidgetManifestVersion.ps1") -ManifestPath $ManifestDest -Version $Version
Copy-Item $AssetsSrc -Destination (Join-Path $OutDir "Assets") -Recurse -Force
New-Item -ItemType Directory -Force -Path (Join-Path $OutDir "Public") | Out-Null

Write-Host "Stopping running widget processes..."
Stop-Process -Name AntigravityHUD.WidgetProvider, Widgets, WidgetService -Force -ErrorAction SilentlyContinue

$existing = @(Get-AppxPackage -Name "LionelVasko.AntigravityHUD.Widget" -ErrorAction SilentlyContinue)
if ($existing.Count -gt 0) {
    Write-Host "Removing previous widget registration..."
    foreach ($pkg in $existing) {
        Remove-AppxPackage -Package $pkg.PackageFullName
    }
}

Write-Host "Registering Windows 11 Widget package..."
Add-AppxPackage -Register $ManifestDest -ForceApplicationShutdown -ForceUpdateFromAnyVersion

Write-Host "Refreshing Windows Widgets host and WidgetService..."
Stop-Process -Name Widgets, WidgetService -Force -ErrorAction SilentlyContinue

Get-AppxPackage -Name "LionelVasko.AntigravityHUD.Widget" | Select-Object Name, Version, Status, InstallLocation
Write-Host "Done! Wait a few seconds, press Win + W, click '+', and pin 'Antigravity HUD'."
