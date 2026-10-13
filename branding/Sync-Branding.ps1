# One place for the Drona logo: put the artwork in branding/logo.png, then run this script.
# It writes every copy of the logo that the app, dialogs, tray, installers and exe icon use:
#   windows/src/Drona.Wpf/Assets/Icons/Drona.png  (About, window icons, tray icon source)
#   windows/src/Drona.Wpf/Assets/Icons/Drona.ico  (exe, taskbar, EXE installer)
# The Store package logos are cut from logo.png by packaging/store/Build-Store.ps1.
# Usage: pwsh branding/Sync-Branding.ps1
param(
    [string]$Source = "$PSScriptRoot\logo.png",
    [string]$IconDirectory = "$PSScriptRoot\..\windows\src\Drona.Wpf\Assets\Icons"
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

if (-not (Test-Path $Source)) { throw "Missing $Source. Run build/Generate-PlaceholderIcon.ps1 for a placeholder, or add your logo." }
$Source = (Resolve-Path $Source).Path
$IconDirectory = [IO.Path]::GetFullPath($IconDirectory)
New-Item -ItemType Directory -Force $IconDirectory | Out-Null

function Get-ResizedPng([System.Drawing.Image]$Image, [int]$Size) {
    $bitmap = New-Object System.Drawing.Bitmap $Size, $Size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $attributes = New-Object System.Drawing.Imaging.ImageAttributes
    try {
        $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
        $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $graphics.Clear([System.Drawing.Color]::Transparent)
        $attributes.SetWrapMode([System.Drawing.Drawing2D.WrapMode]::TileFlipXY)
        $graphics.DrawImage($Image, (New-Object System.Drawing.Rectangle 0, 0, $Size, $Size), 0, 0, $Image.Width, $Image.Height, [System.Drawing.GraphicsUnit]::Pixel, $attributes)
        $memory = New-Object System.IO.MemoryStream
        $bitmap.Save($memory, [System.Drawing.Imaging.ImageFormat]::Png)
        return , $memory.ToArray()
    } finally { $attributes.Dispose(); $graphics.Dispose(); $bitmap.Dispose() }
}

$master = [System.Drawing.Image]::FromFile($Source)
try {
    if ($master.Width -ne $master.Height) { throw "logo.png must be square (it is $($master.Width)x$($master.Height))." }
    if ($master.Width -lt 256) { throw "logo.png must be at least 256x256 (512 or more is better)." }

    [IO.File]::WriteAllBytes((Join-Path $IconDirectory 'Drona.png'), (Get-ResizedPng $master 64))

    $sizes = 16, 24, 32, 48, 64, 128, 256
    $images = foreach ($size in $sizes) { , (Get-ResizedPng $master $size) }
    $memory = New-Object System.IO.MemoryStream
    $writer = New-Object System.IO.BinaryWriter $memory
    $writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$sizes.Count)
    $offset = 6 + 16 * $sizes.Count
    for ($i = 0; $i -lt $sizes.Count; $i++) {
        $dimension = if ($sizes[$i] -ge 256) { 0 } else { $sizes[$i] }
        $writer.Write([byte]$dimension); $writer.Write([byte]$dimension); $writer.Write([byte]0); $writer.Write([byte]0)
        $writer.Write([uint16]1); $writer.Write([uint16]32)
        $writer.Write([uint32]$images[$i].Length); $writer.Write([uint32]$offset)
        $offset += $images[$i].Length
    }
    foreach ($image in $images) { $writer.Write($image) }
    $writer.Flush()
    [IO.File]::WriteAllBytes((Join-Path $IconDirectory 'Drona.ico'), $memory.ToArray())
} finally { $master.Dispose() }

Write-Host "Logo synced from $Source to $IconDirectory (Drona.png and Drona.ico)."
