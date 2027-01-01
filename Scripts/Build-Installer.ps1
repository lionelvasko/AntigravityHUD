param(
    [string]$Version = "1.2.0",
    [string]$Configuration = "Release",
    [string]$OutDir = "dist-installer",
    [switch]$SkipRestore
)

$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"
$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"

$Root = Resolve-Path (Join-Path $PSScriptRoot "..")
$StageDir = Join-Path $env:TEMP ("AntigravityHUD-Stage-" + [Guid]::NewGuid().ToString("N"))
$PayloadDir = Join-Path $Root "src\AntigravityHUD.Installer\Payload"
$PayloadZip = Join-Path $PayloadDir "payload.zip"
$FinalOut = Join-Path $Root $OutDir

try {
    Write-Host "==> Preparing staging directory: $StageDir"
    $TrayStage = Join-Path $StageDir "tray"
    $DesktopStage = Join-Path $StageDir "desktop"
    $WidgetStage = Join-Path $StageDir "widget"
    New-Item -ItemType Directory -Force -Path $TrayStage, $DesktopStage, $WidgetStage, $PayloadDir, $FinalOut | Out-Null

    $RestoreFlag = @()
    if ($SkipRestore) { $RestoreFlag = @("--no-restore") }

    Write-Host "==> Publishing Tray (AntigravityHUD.exe)..."
    dotnet publish (Join-Path $Root "src\AntigravityHUD.Tray\AntigravityHUD.Tray.csproj") `
        -c $Configuration -r win-x64 --self-contained false -p:PublishSingleFile=true -p:Version=$Version `
        @RestoreFlag -m:1 -nodeReuse:false -o $TrayStage
    if ($LASTEXITCODE -ne 0) { throw "Tray publish failed." }

    Write-Host "==> Publishing Desktop WinUI 3 (AntigravityHUD.Desktop.exe)..."
    dotnet publish (Join-Path $Root "src\AntigravityHUD.Desktop\AntigravityHUD.Desktop.csproj") `
        -c $Configuration -r win-x64 -p:Version=$Version `
        @RestoreFlag -m:1 -nodeReuse:false -o $DesktopStage
    if ($LASTEXITCODE -ne 0) { throw "Desktop publish failed." }

    Write-Host "==> Publishing Widget Provider..."
    dotnet publish (Join-Path $Root "src\AntigravityHUD.Widget\AntigravityHUD.WidgetProvider.csproj") `
        -c $Configuration -r win-x64 -p:Version=$Version `
        @RestoreFlag -m:1 -nodeReuse:false -o $WidgetStage
    if ($LASTEXITCODE -ne 0) { throw "Widget publish failed." }

    Copy-Item (Join-Path $Root "src\AntigravityHUD.Widget\AppxManifest.xml") -Destination (Join-Path $WidgetStage "AppxManifest.xml") -Force
    & (Join-Path $Root "Scripts\Sync-WidgetManifestVersion.ps1") -ManifestPath (Join-Path $WidgetStage "AppxManifest.xml") -Version $Version
    Copy-Item (Join-Path $Root "src\AntigravityHUD.Widget\Assets") -Destination (Join-Path $WidgetStage "Assets") -Recurse -Force
    $WidgetPublicStage = Join-Path $WidgetStage "Public"
    New-Item -ItemType Directory -Force -Path $WidgetPublicStage | Out-Null
    Set-Content -Path (Join-Path $WidgetPublicStage ".keep") -Value "" -NoNewline -Encoding ASCII

    Write-Host "==> Creating embedded payload.zip..."
    if (Test-Path $PayloadZip) { Remove-Item $PayloadZip -Force }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [System.IO.Compression.ZipFile]::CreateFromDirectory($StageDir, $PayloadZip, [System.IO.Compression.CompressionLevel]::Optimal, $false)
    $zipMb = [Math]::Round((Get-Item $PayloadZip).Length / 1MB, 2)
    Write-Host "    payload.zip size: $zipMb MB"

    Write-Host "==> Publishing AntigravityHUD-Setup.exe..."
    dotnet publish (Join-Path $Root "src\AntigravityHUD.Installer\AntigravityHUD.Installer.csproj") `
        -c $Configuration -r win-x64 --self-contained false -p:PublishSingleFile=true -p:Version=$Version `
        @RestoreFlag -m:1 -nodeReuse:false -o $FinalOut
    if ($LASTEXITCODE -ne 0) { throw "Installer publish failed." }

    $SetupExe = Join-Path $FinalOut "AntigravityHUD-Setup.exe"
    $Hash = (Get-FileHash -Path $SetupExe -Algorithm SHA256).Hash.ToLowerInvariant()
    "$Hash  AntigravityHUD-Setup.exe" | Set-Content -Path ($SetupExe + ".sha256") -Encoding ASCII -NoNewline

    $exeMb = [Math]::Round((Get-Item $SetupExe).Length / 1MB, 2)
    Write-Host "==> DONE! Output: $SetupExe ($exeMb MB)"
    Write-Host "    SHA256: $Hash"
}
finally {
    if (Test-Path $StageDir) {
        Remove-Item $StageDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}
