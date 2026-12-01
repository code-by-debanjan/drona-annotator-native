$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

function Invoke-Native {
    param([string]$Program, [string[]]$Arguments, [int[]]$SuccessExitCodes = @(0))
    & $Program @Arguments
    if ($SuccessExitCodes -notcontains $LASTEXITCODE) { throw "$Program failed with exit code $LASTEXITCODE." }
}

function Find-BuildTool {
    param([string]$Name, [string[]]$Candidates = @())
    $command = Get-Command $Name -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($command) { return $command.Source }
    foreach ($candidate in $Candidates) {
        if (Test-Path -LiteralPath $candidate -PathType Leaf) { return $candidate }
    }
}

function Test-ToolVersion {
    param([string]$Program, [string]$Pattern, [string[]]$Arguments = @('--version'), [int[]]$SuccessExitCodes = @(0))
    if (-not $Program) { return $false }
    try {
        $ErrorActionPreference = 'Continue'
        $output = & $Program @Arguments 2>&1
        return $SuccessExitCodes -contains $LASTEXITCODE -and ($output -join "`n") -match $Pattern
    } catch {
        Write-Warning "Version check failed for ${Program}: $($_.Exception.Message)"
        return $false
    }
}

function Ensure-Requirement {
    param([string]$Name, [scriptblock]$Test, [scriptblock]$Install)
    Write-Host "Checking $Name..."
    if (& $Test) {
        Write-Host "Ready: $Name"
        return
    }
    Write-Host "Installing $Name..."
    try {
        & $Install
        if (-not (& $Test)) { throw 'Installation finished, but the requirement is still unavailable.' }
    } catch {
        Write-Warning $_.Exception.Message
        throw "Install '$Name' manually before proceeding."
    }
    Write-Host "Ready: $Name"
}

function Install-WithWinget {
    param([string]$PackageId)
    $winget = Find-BuildTool 'winget.exe'
    if (-not $winget) { throw 'Windows Package Manager (winget) is unavailable.' }
    # No available upgrade is not an installation failure; Ensure-Requirement still rechecks the tool.
    Invoke-Native $winget @('install', '--id', $PackageId, '--exact', '--accept-package-agreements', '--accept-source-agreements', '--disable-interactivity') @(0, -1978335189)
}

function Write-BuildStatus {
    param([string]$Current, [string[]]$Completed, [string[]]$Remaining)
    Write-Host ''
    Write-Host "Current: $Current"
    Write-Host ("Completed: " + $(if ($Completed.Count) { $Completed -join ', ' } else { 'None' }))
    Write-Host ("Remaining: " + $(if ($Remaining.Count) { $Remaining -join ', ' } else { 'None' }))
}

function Assert-OutputFile {
    param([string]$Path)
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf) -or (Get-Item -LiteralPath $Path).Length -eq 0) {
        throw "Expected output is missing or empty: $Path"
    }
}

if ([Environment]::OSVersion.Platform -ne [PlatformID]::Win32NT) {
    throw 'Drona Annotator is supported only on Windows.'
}

$root = Split-Path -Parent $PSScriptRoot
$dotnetCandidates = @(Join-Path $env:ProgramFiles 'dotnet\dotnet.exe')
$innoCandidates = @(
    foreach ($directory in @(${env:ProgramFiles(x86)}, $env:ProgramFiles)) {
        if ($directory) { Join-Path $directory 'Inno Setup 6\ISCC.exe' }
    }
    Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'
)
$wixCandidates = @(Join-Path $env:USERPROFILE '.dotnet\tools\wix.exe')
$tarCandidates = @(Join-Path $env:SystemRoot 'System32\tar.exe')
$zipCandidates = @(Join-Path $env:ProgramFiles '7-Zip\7z.exe')
$sdkVersion = (Get-Content -LiteralPath (Join-Path $root 'windows\global.json') -Raw | ConvertFrom-Json).sdk.version
$sdkMajor = ([version]$sdkVersion).Major

Push-Location -LiteralPath (Join-Path $root 'windows')
try {
    Write-Host 'Checking requirements before asking for the build version.'
    Ensure-Requirement ".NET SDK $sdkVersion (or a compatible SDK)" {
        Test-ToolVersion (Find-BuildTool 'dotnet.exe' $dotnetCandidates) '^\d+\.\d+\.\d+\s*$'
    } {
        Install-WithWinget "Microsoft.DotNet.SDK.$sdkMajor"
    }
    $dotnet = Find-BuildTool 'dotnet.exe' $dotnetCandidates

    Ensure-Requirement 'Inno Setup 6' {
        # ISCC returns 1 when displaying its help, even when the compiler is installed correctly.
        Test-ToolVersion (Find-BuildTool 'ISCC.exe' $innoCandidates) '^Inno Setup 6 ' @('/?') @(0, 1)
    } {
        Install-WithWinget 'JRSoftware.InnoSetup'
    }
    $inno = Find-BuildTool 'ISCC.exe' $innoCandidates

    Ensure-Requirement 'WiX 5.0.2' {
        Test-ToolVersion (Find-BuildTool 'wix.exe' $wixCandidates) '^5\.0\.2(?:[+.\s]|$)'
    } {
        $tools = Invoke-Native $dotnet @('tool', 'list', '--global')
        $action = if (($tools -join "`n") -match '(?m)^wix\s') { 'update' } else { 'install' }
        Invoke-Native $dotnet @('tool', $action, '--global', 'wix', '--version', '5.0.2', '--allow-downgrade')
    }
    $wix = Find-BuildTool 'wix.exe' $wixCandidates

    Ensure-Requirement 'tar or 7-Zip (for the app archive)' {
        (Test-ToolVersion (Find-BuildTool 'tar.exe' $tarCandidates) '(?i)tar') -or
            (Test-ToolVersion (Find-BuildTool '7z.exe' $zipCandidates) '7-Zip' @('i'))
    } {
        Install-WithWinget '7zip.7zip'
    }
    $tar = Find-BuildTool 'tar.exe' $tarCandidates
    if (-not (Test-ToolVersion $tar '(?i)tar')) { $tar = $null }
    $zip = Find-BuildTool '7z.exe' $zipCandidates

    Write-Host 'All build requirements are ready.'
    $version = Read-Host 'Version (major.minor.patch, e.g. 1.4.0)'
    if ($version -notmatch '^(0|[1-9]\d{0,2})\.(0|[1-9]\d{0,2})\.(0|[1-9]\d{0,4})$') {
        throw 'Use three numeric components without leading zeros, e.g. 1.4.0.'
    }
    $parts = $version.Split('.')
    if ([int]$parts[0] -gt 255 -or [int]$parts[1] -gt 255 -or [int]$parts[2] -gt 65534) {
        throw 'App and installer versions require major/minor <= 255 and patch <= 65534.'
    }

    $output = Join-Path $root "artifacts\Drona_Annotator_$version"
    if (Test-Path -LiteralPath $output) { throw "Output already exists: $output. Move it before building again." }
    $propsPath = Join-Path $root 'windows\Directory.Build.props'
    $props = [IO.File]::ReadAllText($propsPath)
    $versionPattern = '<Version>[^<]*</Version>'
    $versionMatches = [regex]::Matches($props, $versionPattern).Count
    if ($versionMatches -gt 1) { throw 'Multiple Version properties found in windows\Directory.Build.props; update them manually.' }
    if ($versionMatches -eq 1) {
        $props = [regex]::Replace($props, $versionPattern, "<Version>$version</Version>")
    } else {
        $newline = if ($props.Contains("`r`n")) { "`r`n" } else { "`n" }
        $group = [regex]::new('<PropertyGroup>')
        if ($group.Matches($props).Count -lt 1) { throw 'No PropertyGroup found in windows\Directory.Build.props.' }
        $props = $group.Replace($props, "<PropertyGroup>${newline}    <Version>$version</Version>", 1)
    }
    [IO.File]::WriteAllText($propsPath, $props, [Text.UTF8Encoding]::new($false))
    Write-Host "Updated Windows project version to $version."
    New-Item -ItemType Directory -Path $output | Out-Null

    $name = "Drona_Annotator_$version"
    $publish = Join-Path $output 'publish'
    $icon = Join-Path $root 'windows\src\Drona.Wpf\Assets\Icons\Drona.ico'
    $exe = Join-Path $output "$name.exe"
    $msi = Join-Path $output "$name.msi"
    $archive = Join-Path $output "${name}_app.tar.gz"
    $completed = @()
    $remaining = @('EXE installer', 'MSI installer', 'App archive')
    Write-BuildStatus 'Preparing the versioned app for all three packages' $completed $remaining
    & (Join-Path $root 'branding\Sync-Branding.ps1')
    Invoke-Native $dotnet @('publish', (Join-Path $root 'windows\src\Drona.Wpf\Drona.Wpf.csproj'), '-c', 'Release', '-r', 'win-x64', '--self-contained', 'true', '-p:PublishReadyToRun=true', "-p:Version=$version", "-p:InformationalVersion=$version", '-p:IncludeSourceRevisionInInformationalVersion=false', '-o', $publish)
    Assert-OutputFile (Join-Path $publish 'Drona.Wpf.exe')

    Write-BuildStatus '[1/3] Building EXE installer' $completed $remaining
    Invoke-Native $inno @('/Qp', "/O$output", "/F$name", "/DAppVersion=$version", "/DSourceDir=$publish", "/DIconPath=$icon", (Join-Path $root 'packaging\inno\Drona.iss'))
    Assert-OutputFile $exe
    $completed += 'EXE installer'
    $remaining = @('MSI installer', 'App archive')
    Write-Host "Created: $exe"

    Write-BuildStatus '[2/3] Building MSI installer' $completed $remaining
    Invoke-Native $wix @('build', (Join-Path $root 'packaging\wix\Package.wxs'), '-arch', 'x64', '-d', "Version=$version", '-d', "SourceDir=$publish", '-d', "IconPath=$icon", '-o', $msi)
    Assert-OutputFile $msi
    $completed += 'MSI installer'
    $remaining = @('App archive')
    Write-Host "Created: $msi"

    Write-BuildStatus '[3/3] Building app archive' $completed $remaining
    if ($tar) {
        Invoke-Native $tar @('-czf', $archive, '-C', $publish, '.')
    } else {
        $tarPath = Join-Path $output "${name}_app.tar"
        Invoke-Native $zip @('a', '-ttar', $tarPath, (Join-Path $publish '*'))
        Invoke-Native $zip @('a', '-tgzip', $archive, $tarPath)
        Remove-Item -LiteralPath $tarPath
    }
    Assert-OutputFile $archive
    $completed += 'App archive'
    Write-Host "Created: $archive"
    Write-BuildStatus 'All three packages completed' $completed @()
    Write-Host "Output folder: $output"
    Write-Warning 'The Windows installers are not code-signed.'
} finally {
    Pop-Location
}
