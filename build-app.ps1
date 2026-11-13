#requires -Version 7.0
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

function Invoke-Native {
    param([string]$Program, [string[]]$Arguments)
    & $Program @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Program failed with exit code $LASTEXITCODE." }
}

if (-not $IsWindows -and -not $IsMacOS) { throw 'Only Windows and macOS are supported.' }

$version = Read-Host 'Version (major.minor.patch, e.g. 1.4.0)'
if ($version -notmatch '^(0|[1-9]\d{0,2})\.(0|[1-9]\d{0,2})\.(0|[1-9]\d{0,4})$') {
    throw 'Use three numeric components without leading zeros, e.g. 1.4.0.'
}
$parts = $version.Split('.')
if ([int]$parts[0] -gt 255 -or [int]$parts[1] -gt 255 -or [int]$parts[2] -gt 65535) {
    throw 'Windows MSI versions require major and minor <= 255 and patch <= 65535.'
}

$root = $PSScriptRoot
$output = Join-Path $root "artifacts/Drona_Annotator_$version"
if (Test-Path $output) { throw "Output already exists: $output. Move it before building again." }
if ($IsWindows) {
    $inno = Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'
    $wix = Join-Path $env:USERPROFILE '.dotnet\tools\wix.exe'
    if (-not (Get-Command dotnet -ErrorAction SilentlyContinue) -or -not (Test-Path $inno) -or -not (Test-Path $wix)) {
        throw 'Windows build tools are missing. Run prerequisites.ps1 first.'
    }
} elseif (-not (Get-Command xcodebuild -ErrorAction SilentlyContinue)) {
    throw 'Xcode is missing. Run prerequisites.ps1 first.'
}

$propsPath = Join-Path $root 'windows/Directory.Build.props'
$projectPath = Join-Path $root 'macos/DronaAnnotator.xcodeproj/project.pbxproj'
$props = [IO.File]::ReadAllText($propsPath)
$project = [IO.File]::ReadAllText($projectPath)
$versionPattern = '<Version>[^<]*</Version>'
$versionMatches = [regex]::Matches($props, $versionPattern).Count
if ($versionMatches -gt 1) { throw 'Multiple Version properties found in windows/Directory.Build.props; update them manually.' }
if ($versionMatches -eq 1) {
    $props = [regex]::Replace($props, $versionPattern, "<Version>$version</Version>")
} else {
    $newline = if ($props.Contains("`r`n")) { "`r`n" } else { "`n" }
    $group = [regex]::new('<PropertyGroup>')
    if ($group.Matches($props).Count -lt 1) { throw 'No PropertyGroup found in windows/Directory.Build.props.' }
    $props = $group.Replace($props, "<PropertyGroup>${newline}    <Version>$version</Version>", 1)
}
foreach ($setting in @('MARKETING_VERSION', 'CURRENT_PROJECT_VERSION')) {
    $pattern = "$setting = [^;]+;"
    if ([regex]::Matches($project, $pattern).Count -ne 2) {
        throw "Expected two $setting settings in the macOS app project; update them manually."
    }
    $project = [regex]::Replace($project, $pattern, "$setting = $version;")
}

$utf8 = [Text.UTF8Encoding]::new($false)
[IO.File]::WriteAllText($propsPath, $props, $utf8)
[IO.File]::WriteAllText($projectPath, $project, $utf8)
Write-Host "Updated Windows and macOS project versions to $version."
New-Item -ItemType Directory -Path $output | Out-Null

Push-Location $root
try {
    if ($IsWindows) {
        $publish = Join-Path $output 'publish'
        $icon = Join-Path $root 'windows/src/Drona.Wpf/Assets/Icons/Drona.ico'
        & (Join-Path $root 'branding/Sync-Branding.ps1')
        Invoke-Native dotnet @('publish', 'windows/src/Drona.Wpf/Drona.Wpf.csproj', '-c', 'Release', '-r', 'win-x64', '--self-contained', 'true', '-p:PublishReadyToRun=true', "-p:Version=$version", '-o', $publish)
        Invoke-Native $inno @('/Qp', "/O$output", "/FDrona_Annotator_$version", "/DAppVersion=$version", "/DSourceDir=$publish", "/DIconPath=$icon", 'packaging/inno/Drona.iss')
        $msi = Join-Path $output "Drona_Annotator_$version.msi"
        Invoke-Native $wix @('build', 'packaging/wix/Package.wxs', '-arch', 'x64', '-d', "Version=$version", '-d', "SourceDir=$publish", '-d', "IconPath=$icon", '-o', $msi)
        foreach ($file in @((Join-Path $output "Drona_Annotator_$version.exe"), $msi)) {
            if (-not (Test-Path $file -PathType Leaf)) { throw "Expected package not found: $file" }
            Write-Host "Created $file"
        }
        Write-Warning 'The Windows installers are not code-signed.'
    } else {
        $derived = Join-Path $output 'DerivedData'
        Invoke-Native xcodebuild @('build', '-project', 'macos/DronaAnnotator.xcodeproj', '-scheme', 'DronaAnnotator', '-configuration', 'Release', '-destination', 'generic/platform=macOS', '-derivedDataPath', $derived, 'ARCHS=arm64 x86_64', 'ONLY_ACTIVE_ARCH=NO', 'CODE_SIGNING_ALLOWED=NO')
        $app = Join-Path $derived 'Build/Products/Release/DronaAnnotator.app'
        if (-not (Test-Path $app -PathType Container)) { throw "Built app not found: $app" }
        $executable = Join-Path $app 'Contents/MacOS/DronaAnnotator'
        Invoke-Native lipo @('-verify_arch', 'arm64', $executable)
        Invoke-Native lipo @('-verify_arch', 'x86_64', $executable)
        $imageContents = Join-Path $output 'dmg-contents'
        New-Item -ItemType Directory -Path $imageContents | Out-Null
        Invoke-Native ditto @($app, (Join-Path $imageContents 'DronaAnnotator.app'))
        $dmg = Join-Path $output "Drona_Annotator_$version.dmg"
        Invoke-Native hdiutil @('create', '-volname', 'Drona Annotator', '-srcfolder', $imageContents, '-format', 'UDZO', $dmg)
        if (-not (Test-Path $dmg -PathType Leaf)) { throw "Expected package not found: $dmg" }
        Write-Host "Created $dmg"
        Write-Warning 'The macOS app is not Developer ID signed or notarized; Gatekeeper may block it.'
    }
} finally {
    Pop-Location
}
