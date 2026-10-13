# Writes a placeholder logo (a red arrow on a transparent square) to branding/logo.png.
# Replace branding/logo.png with the real artwork, then run branding/Sync-Branding.ps1.
param(
    [string]$OutputPath = "$PSScriptRoot\..\branding\logo.png",
    [switch]$Force
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$OutputPath = [System.IO.Path]::GetFullPath($OutputPath)
if ((Test-Path $OutputPath) -and -not $Force) { throw "$OutputPath already exists. Use -Force to overwrite it." }
[System.IO.Directory]::CreateDirectory([System.IO.Path]::GetDirectoryName($OutputPath)) | Out-Null
$bitmap = [System.Drawing.Bitmap]::new(1024, 1024)
$graphics = [System.Drawing.Graphics]::FromImage($bitmap)
$pen = [System.Drawing.Pen]::new([System.Drawing.ColorTranslator]::FromHtml('#D40007'), 96)
$pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
$pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
try {
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.Clear([System.Drawing.Color]::Transparent)
    $graphics.DrawLine($pen, 272, 752, 752, 272)
    $graphics.DrawLine($pen, 448, 272, 752, 272)
    $graphics.DrawLine($pen, 752, 272, 752, 576)
    $bitmap.Save($OutputPath, [System.Drawing.Imaging.ImageFormat]::Png)
} finally { $pen.Dispose(); $graphics.Dispose(); $bitmap.Dispose() }
Write-Output "Wrote placeholder logo to $OutputPath."
