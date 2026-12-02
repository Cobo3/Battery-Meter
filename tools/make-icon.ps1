# Draws the application icon (a battery, like the tray icon) and writes it as a multi-size .ico.
# Run from the repository root: powershell -File tools/make-icon.ps1
Add-Type -AssemblyName System.Drawing

$output = Join-Path $PSScriptRoot '..\src\BatteryMeter\app.ico'
$sizes = 16, 24, 32, 48, 64, 256
$accent = [System.Drawing.Color]::FromArgb(255, 76, 194, 255)

function New-BatteryPng([int] $size) {
    $bitmap = New-Object System.Drawing.Bitmap $size, $size
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = 'AntiAlias'
    $graphics.ScaleTransform($size / 32.0, $size / 32.0)

    # 32-unit grid: body with a thick outline, terminal nub on the right, fill at about two thirds.
    $outline = New-Object System.Drawing.Pen $accent, 2.5
    $graphics.DrawRectangle($outline, 2.25, 9.25, 24.5, 13.5)
    $brush = New-Object System.Drawing.SolidBrush $accent
    $graphics.FillRectangle($brush, 27.5, 13, 3, 6)
    $graphics.FillRectangle($brush, 5, 12, 13, 8)

    $graphics.Dispose()
    $stream = New-Object System.IO.MemoryStream
    $bitmap.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
    $bitmap.Dispose()
    return ,$stream.ToArray()
}

$images = $sizes | ForEach-Object { ,(New-BatteryPng $_) }

# ICO layout: 6-byte header, a 16-byte entry per image, then the PNG data.
$file = New-Object System.IO.MemoryStream
$writer = New-Object System.IO.BinaryWriter $file
$writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $side = if ($sizes[$i] -ge 256) { 0 } else { $sizes[$i] }  # 0 means 256
    $writer.Write([byte]$side); $writer.Write([byte]$side)
    $writer.Write([byte]0); $writer.Write([byte]0)             # no palette, reserved
    $writer.Write([uint16]1); $writer.Write([uint16]32)        # planes, bits per pixel
    $writer.Write([uint32]$images[$i].Length); $writer.Write([uint32]$offset)
    $offset += $images[$i].Length
}
foreach ($image in $images) { $writer.Write($image) }
[System.IO.File]::WriteAllBytes((Resolve-Path (Split-Path $output)).Path + '\app.ico', $file.ToArray())
Write-Host "Wrote $output"
