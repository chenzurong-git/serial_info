$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent $PSScriptRoot
$output = Join-Path $root "assets\SerialInfo.ico"
$folder = Split-Path -Parent $output
if (-not (Test-Path $folder)) {
    New-Item -ItemType Directory -Path $folder -Force | Out-Null
}

$size = 64
$bitmap = New-Object System.Drawing.Bitmap $size, $size
$graphics = [System.Drawing.Graphics]::FromImage($bitmap)
$graphics.Clear([System.Drawing.Color]::Transparent)
$graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality

function S([double]$value) {
    return [single]($value * 2.0)
}

$background = New-Object System.Drawing.RectangleF (S 1.5), (S 1.5), (S 29), (S 29)
$path = New-Object System.Drawing.Drawing2D.GraphicsPath
$radius = S 8
$diameter = $radius * 2
$path.AddArc($background.X, $background.Y, $diameter, $diameter, 180, 90)
$path.AddArc($background.Right - $diameter, $background.Y, $diameter, $diameter, 270, 90)
$path.AddArc($background.Right - $diameter, $background.Bottom - $diameter, $diameter, $diameter, 0, 90)
$path.AddArc($background.X, $background.Bottom - $diameter, $diameter, $diameter, 90, 90)
$path.CloseFigure()

$gradient = New-Object System.Drawing.Drawing2D.LinearGradientBrush $background, ([System.Drawing.Color]::FromArgb(33, 132, 244)), ([System.Drawing.Color]::FromArgb(13, 80, 204)), ([single]90)
$graphics.FillPath($gradient, $path)
$gradient.Dispose()
$path.Dispose()

$highlight = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(65, 255, 255, 255)), (S 1)
$graphics.DrawArc($highlight, (S 4), (S 4), (S 24), (S 24), 205, 130)
$highlight.Dispose()

$cable = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), (S 2.2)
$cable.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
$cable.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
$graphics.DrawLine($cable, (S 16), (S 4.5), (S 16), (S 11))
$cable.Dispose()

$connector = New-Object System.Drawing.RectangleF (S 8), (S 10), (S 16), (S 10.5)
$connectorPath = New-Object System.Drawing.Drawing2D.GraphicsPath
$connectorRadius = S 3
$connectorDiameter = $connectorRadius * 2
$connectorPath.AddArc($connector.X, $connector.Y, $connectorDiameter, $connectorDiameter, 180, 90)
$connectorPath.AddArc($connector.Right - $connectorDiameter, $connector.Y, $connectorDiameter, $connectorDiameter, 270, 90)
$connectorPath.AddArc($connector.Right - $connectorDiameter, $connector.Bottom - $connectorDiameter, $connectorDiameter, $connectorDiameter, 0, 90)
$connectorPath.AddArc($connector.X, $connector.Bottom - $connectorDiameter, $connectorDiameter, $connectorDiameter, 90, 90)
$connectorPath.CloseFigure()
$white = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::White)
$graphics.FillPath($white, $connectorPath)
$white.Dispose()
$connectorPath.Dispose()

$blue = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(18, 89, 205))
$graphics.FillEllipse($blue, (S 11), (S 14.3), (S 2.8), (S 2.8))
$graphics.FillEllipse($blue, (S 14.6), (S 14.3), (S 2.8), (S 2.8))
$graphics.FillEllipse($blue, (S 18.2), (S 14.3), (S 2.8), (S 2.8))
$graphics.FillRectangle($blue, (S 14), (S 10), (S 4), (S 1.6))
$blue.Dispose()

$handle = $bitmap.GetHicon()
$icon = [System.Drawing.Icon]::FromHandle($handle)
$stream = [System.IO.File]::Create($output)
$icon.Save($stream)
$stream.Dispose()
$icon.Dispose()
$graphics.Dispose()
$bitmap.Dispose()

Write-Host "Generated $output"