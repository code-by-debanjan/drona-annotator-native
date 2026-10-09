param([string]$OutputDirectory = "$PSScriptRoot\..\windows\src\Drona.Wpf\Assets\Icons")
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
[System.IO.Directory]::CreateDirectory([System.IO.Path]::GetFullPath($OutputDirectory)) | Out-Null
$bitmap = [System.Drawing.Bitmap]::new(64, 64)
$graphics = [System.Drawing.Graphics]::FromImage($bitmap)
$pen = [System.Drawing.Pen]::new([System.Drawing.ColorTranslator]::FromHtml('#D40007'), 6)
$pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
$pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
try {
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.Clear([System.Drawing.ColorTranslator]::FromHtml('#FCFAF6'))
    $graphics.DrawLine($pen, 17, 47, 47, 17)
    $graphics.DrawLine($pen, 28, 17, 47, 17)
    $graphics.DrawLine($pen, 47, 17, 47, 36)
    $pngPath = Join-Path $OutputDirectory 'Drona.png'
    $bitmap.Save($pngPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $bytes = [System.IO.File]::ReadAllBytes($pngPath)
    $stream = [System.IO.File]::Create((Join-Path $OutputDirectory 'Drona.ico'))
    $writer = [System.IO.BinaryWriter]::new($stream)
    try {
        $writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]1)
        $writer.Write([byte]64); $writer.Write([byte]64); $writer.Write([byte]0); $writer.Write([byte]0)
        $writer.Write([uint16]1); $writer.Write([uint16]32)
        $writer.Write([uint32]$bytes.Length); $writer.Write([uint32]22); $writer.Write($bytes)
    } finally { $writer.Dispose(); $stream.Dispose() }
} finally { $pen.Dispose(); $graphics.Dispose(); $bitmap.Dispose() }
Write-Output 'Generated placeholder PNG and ICO.'