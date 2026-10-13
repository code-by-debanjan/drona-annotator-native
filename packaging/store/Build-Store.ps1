# Builds the Microsoft Store package (MSIX) locally from packaging/store/store-config.json.
# Usage: pwsh packaging/store/Build-Store.ps1 -Version 1.4.0
param(
    [Parameter(Mandatory)][string]$Version,
    [string]$Config = "$PSScriptRoot/store-config.json",
    [switch]$SkipPublish
)

$ErrorActionPreference = 'Stop'
if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw "Version '$Version' is not valid. Use three numbers, for example 1.4.0." }
if (-not (Test-Path $Config)) { throw "Missing $Config. Copy store-config.example.json to store-config.json and fill it in." }

$root = Resolve-Path "$PSScriptRoot/../.."
$layout = Join-Path $root 'build/store/layout'
$out = Join-Path $root 'build/store/out'
$c = Get-Content $Config -Raw | ConvertFrom-Json

foreach ($pair in @(@('identity.name', $c.identity.name), @('identity.publisher', $c.identity.publisher), @('identity.publisherDisplayName', $c.identity.publisherDisplayName))) {
    if ([string]::IsNullOrWhiteSpace($pair[1]) -or $pair[1] -match 'REPLACE_ME|XXXXXXXX|YourPublisher') { throw "Set $($pair[0]) in $Config first." }
}

if (-not $SkipPublish) {
    & "$root/branding/Sync-Branding.ps1"
    if (Test-Path $layout) { Remove-Item -Recurse -Force $layout }
    dotnet publish "$root/windows/src/Drona.Wpf/Drona.Wpf.csproj" -c Release -r win-x64 --self-contained true `
        -p:PublishReadyToRun=true "-p:Version=$Version" -o $layout
    if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed.' }
}

# Store packages use four numbers and the last one must be 0.
$manifest = (Get-Content "$root/packaging/msix/AppxManifest.xml" -Raw).
Replace('@IDENTITY_NAME@', $c.identity.name).
Replace('@PUBLISHER@', $c.identity.publisher).
Replace('@PUBLISHER_DISPLAY_NAME@', $c.identity.publisherDisplayName).
Replace('@VERSION@', "$Version.0")
Set-Content "$layout/AppxManifest.xml" $manifest -Encoding utf8

# Store logos are cut from the master logo in branding/logo.png.
Add-Type -AssemblyName System.Drawing
New-Item -ItemType Directory -Force "$layout/Assets" | Out-Null
$source = [System.Drawing.Image]::FromFile("$root/branding/logo.png")
foreach ($logo in @(@('StoreLogo', 50), @('Square44x44Logo', 44), @('Square150x150Logo', 150))) {
    $bitmap = New-Object System.Drawing.Bitmap $logo[1], $logo[1]
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.InterpolationMode = 'HighQualityBicubic'
    $graphics.DrawImage($source, 0, 0, $logo[1], $logo[1])
    $graphics.Dispose()
    $bitmap.Save("$layout/Assets/$($logo[0]).png", [System.Drawing.Imaging.ImageFormat]::Png)
    $bitmap.Dispose()
}
$source.Dispose()

$makeappx = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin" -Recurse -Filter makeappx.exe -ErrorAction SilentlyContinue |
Where-Object { $_.FullName -match '\\x64\\' } | Sort-Object FullName -Descending | Select-Object -First 1
if (-not $makeappx) { throw 'makeappx.exe not found. Install the Windows 10/11 SDK.' }

New-Item -ItemType Directory -Force $out | Out-Null
$package = Join-Path $out "Drona-Annotator-$Version-x64.msix"
& $makeappx.FullName pack /d $layout /p $package /o
if ($LASTEXITCODE -ne 0) { throw 'makeappx failed.' }

# Unsigned on purpose: Partner Center signs the package after submission.
Write-Host "Created $package"
