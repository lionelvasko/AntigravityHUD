$ErrorActionPreference = "Stop"
$pkg = Get-AppxPackage -Name "LionelVasko.AntigravityHUD.Widget" -ErrorAction SilentlyContinue
if ($pkg) {
    Remove-AppxPackage -Package $pkg.PackageFullName
    Stop-Process -Name Widgets -Force -ErrorAction SilentlyContinue
    Write-Host "Antigravity HUD widget unregistered."
} else {
    Write-Host "Antigravity HUD widget is not currently registered."
}
