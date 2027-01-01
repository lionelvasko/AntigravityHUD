param(
    [string]$OutDir = "$PSScriptRoot\..\src\AntigravityHUD.Widget\Assets"
)

Add-Type -AssemblyName System.Drawing
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

function New-RingIcon {
    param([int]$Width, [int]$Height, [string]$Path)
    $bmp = New-Object System.Drawing.Bitmap($Width, $Height)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.Clear([System.Drawing.Color]::FromArgb(255, 24, 24, 27))

    $s = [Math]::Min($Width, $Height)
    $pad = [float]($s * 0.16)
    [float]$rx = ($Width - $s) / 2.0 + $pad
    [float]$ry = ($Height - $s) / 2.0 + $pad
    [float]$rw = $s - 2.0 * $pad
    [float]$rh = $s - 2.0 * $pad
    $rect = New-Object System.Drawing.RectangleF $rx, $ry, $rw, $rh
    $penWidth = [float][Math]::Max(3, $s * 0.14)

    $trackPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(70, 255, 255, 255), $penWidth)
    $trackPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $trackPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $g.DrawEllipse($trackPen, $rect)

    $accentPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 34, 197, 94), $penWidth)
    $accentPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $accentPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $g.DrawArc($accentPen, $rect, -90, 290)

    [float]$dotR = [Math]::Max(2, $s * 0.10)
    [float]$dx = ($Width / 2.0) - $dotR
    [float]$dy = ($Height / 2.0) - $dotR
    [float]$dd = $dotR * 2.0
    $dotBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 96, 165, 250))
    $g.FillEllipse($dotBrush, $dx, $dy, $dd, $dd)

    $bmp.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png)
    $dotBrush.Dispose()
    $accentPen.Dispose()
    $trackPen.Dispose()
    $g.Dispose()
    $bmp.Dispose()
}

function New-PreviewCard {
    param([string]$Path)
    $w = 300; $h = 300
    $bmp = New-Object System.Drawing.Bitmap($w, $h)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
    $g.Clear([System.Drawing.Color]::FromArgb(255, 24, 24, 27))

    $titleFont = New-Object System.Drawing.Font("Segoe UI", 14, [System.Drawing.FontStyle]::Bold)
    $subFont = New-Object System.Drawing.Font("Segoe UI", 9)
    $cardFont = New-Object System.Drawing.Font("Segoe UI", 10, [System.Drawing.FontStyle]::Bold)
    $bigFont = New-Object System.Drawing.Font("Segoe UI", 20, [System.Drawing.FontStyle]::Bold)

    $white = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 244, 244, 245))
    $muted = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 161, 161, 170))
    $green = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 34, 197, 94))
    $blue = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 96, 165, 250))
    $cardBg = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 39, 39, 42))

    $g.DrawString("Antigravity HUD", $titleFont, $white, 18, 16)
    $g.DrawString("Live quotas & API pricing", $subFont, $muted, 18, 42)

    $g.FillRectangle($cardBg, 18, 72, 126, 98)
    $g.DrawString("Gemini 5h", $cardFont, $blue, 28, 82)
    $g.DrawString("91%", $bigFont, $green, 28, 108)
    $g.DrawString("Weekly: 85%", $subFont, $muted, 28, 144)

    $g.FillRectangle($cardBg, 156, 72, 126, 98)
    $g.DrawString("Claude 5h", $cardFont, $blue, 166, 82)
    $g.DrawString("100%", $bigFont, $green, 166, 108)
    $g.DrawString("Weekly: 100%", $subFont, $muted, 166, 144)

    $g.FillRectangle($cardBg, 18, 182, 264, 96)
    $g.DrawString("Model prices (1M tokens)", $cardFont, $blue, 28, 192)
    $g.DrawString('Helium       $1.50 / $7.50    1.0x', $subFont, $white, 28, 218)
    $g.DrawString('Neon         $3.00 / $15.00   2.0x', $subFont, $white, 28, 238)
    $g.DrawString('Carbon       $4.00 / $20.00   2.7x', $subFont, $white, 28, 258)

    $bmp.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png)
    $titleFont.Dispose(); $subFont.Dispose(); $cardFont.Dispose(); $bigFont.Dispose()
    $white.Dispose(); $muted.Dispose(); $green.Dispose(); $blue.Dispose(); $cardBg.Dispose()
    $g.Dispose(); $bmp.Dispose()
}

New-RingIcon 50 50 (Join-Path $OutDir "StoreLogo.png")
New-RingIcon 44 44 (Join-Path $OutDir "Square44x44Logo.png")
New-RingIcon 150 150 (Join-Path $OutDir "Square150x150Logo.png")
New-RingIcon 310 150 (Join-Path $OutDir "Wide310x150Logo.png")
New-RingIcon 620 300 (Join-Path $OutDir "SplashScreen.png")
New-RingIcon 48 48 (Join-Path $OutDir "WidgetIcon.png")
New-PreviewCard (Join-Path $OutDir "WidgetPreview.png")

Write-Output "Generated PNG assets in $OutDir"
