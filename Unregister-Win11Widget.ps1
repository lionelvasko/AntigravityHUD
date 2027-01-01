$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"
Stop-Process -Name AntigravityHUD.WidgetProvider, Widgets, WidgetService -Force -ErrorAction SilentlyContinue
$pkgs = @(Get-AppxPackage -Name "LionelVasko.AntigravityHUD.Widget" -ErrorAction SilentlyContinue)
if ($pkgs.Count -gt 0) {
    foreach ($pkg in $pkgs) {
        Remove-AppxPackage -Package $pkg.PackageFullName
    }
    Stop-Process -Name Widgets, WidgetService -Force -ErrorAction SilentlyContinue
    Write-Host "Antigravity HUD widget unregistered."
} else {
    Write-Host "Antigravity HUD widget is not currently registered."
}
