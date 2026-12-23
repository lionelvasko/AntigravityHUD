$ErrorActionPreference = "Stop"

$Root = $PSScriptRoot
$Proj = Join-Path $Root "src\AntigravityHUD.Widget\AntigravityHUD.WidgetProvider.csproj"
$AssetsSrc = Join-Path $Root "src\AntigravityHUD.Widget\Assets"
$ManifestSrc = Join-Path $Root "src\AntigravityHUD.Widget\AppxManifest.xml"
$OutDir = Join-Path $Root "dist-widget"

if (-not (Test-Path (Join-Path $AssetsSrc "WidgetPreview.png"))) {
    & (Join-Path $Root "Scripts\Generate-WidgetAssets.ps1") -OutDir $AssetsSrc
}

Write-Host "Publishing AntigravityHUD.WidgetProvider..."
dotnet publish $Proj -c Release -r win-x64 -o $OutDir

Copy-Item $ManifestSrc -Destination (Join-Path $OutDir "AppxManifest.xml") -Force
Copy-Item $AssetsSrc -Destination (Join-Path $OutDir "Assets") -Recurse -Force
New-Item -ItemType Directory -Force -Path (Join-Path $OutDir "Public") | Out-Null

$existing = Get-AppxPackage -Name "LionelVasko.AntigravityHUD.Widget" -ErrorAction SilentlyContinue
if ($existing) {
    Write-Host "Removing previous widget registration..."
    Remove-AppxPackage -Package $existing.PackageFullName
}

Write-Host "Registering Windows 11 Widget package..."
Add-AppxPackage -Register (Join-Path $OutDir "AppxManifest.xml")

Write-Host "Refreshing Windows Widgets host..."
Stop-Process -Name Widgets -Force -ErrorAction SilentlyContinue

Get-AppxPackage -Name "LionelVasko.AntigravityHUD.Widget" | Select-Object Name, Version, Status, InstallLocation
Write-Host "Done! Press Win + W, click '+', and pin 'Antigravity HUD'."
