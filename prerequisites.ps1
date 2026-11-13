#requires -Version 7.0
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

function Invoke-Native {
    param([string]$Program, [string[]]$Arguments)
    & $Program @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Program failed with exit code $LASTEXITCODE." }
}

if ($IsWindows) {
    $root = $PSScriptRoot
    Push-Location $root
    try {
        $dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
        $sdkReady = $false
        if ($dotnet) {
            & $dotnet.Source --version 2>$null | Out-Null
            $sdkReady = $LASTEXITCODE -eq 0
        }
        $inno = Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'
        if (-not $sdkReady -or -not (Test-Path $inno)) {
            if (-not (Get-Command winget -ErrorAction SilentlyContinue)) {
                throw 'Install Windows Package Manager (winget) to install the .NET SDK and Inno Setup.'
            }
            if (-not $sdkReady) {
                Invoke-Native winget @('install', '--id', 'Microsoft.DotNet.SDK.10', '--exact', '--accept-package-agreements', '--accept-source-agreements')
                $env:PATH = "$(Join-Path $env:ProgramFiles 'dotnet');$env:PATH"
            }
            if (-not (Test-Path $inno)) {
                Invoke-Native winget @('install', '--id', 'JRSoftware.InnoSetup', '--exact', '--accept-package-agreements', '--accept-source-agreements')
            }
        }
        Invoke-Native dotnet @('--version')
        if (-not (Test-Path $inno)) { throw "Inno Setup compiler not found at $inno." }

        $tools = & dotnet tool list --global
        if ($LASTEXITCODE -ne 0) { throw 'Could not list global .NET tools.' }
        $toolList = $tools -join "`n"
        if ($toolList -notmatch '(?m)^wix\s+5\.0\.2\s') {
            $action = if ($toolList -match '(?m)^wix\s') { 'update' } else { 'install' }
            Invoke-Native dotnet @('tool', $action, '--global', 'wix', '--version', '5.0.2')
        }
        Write-Host 'Windows prerequisites are ready.'
    } finally {
        Pop-Location
    }
} elseif ($IsMacOS) {
    if (-not (Get-Command xcodebuild -ErrorAction SilentlyContinue)) {
        throw 'Install Xcode from the Mac App Store, open it to finish setup, and select it with sudo xcode-select -s /Applications/Xcode.app/Contents/Developer.'
    }
    & xcodebuild -version
    if ($LASTEXITCODE -ne 0) {
        throw 'Full Xcode is required. Install and open Xcode, accept its license, and select it with sudo xcode-select -s /Applications/Xcode.app/Contents/Developer.'
    }
    Write-Host 'macOS prerequisites are ready. Xcode must be installed through Apple; Command Line Tools alone are not sufficient.'
} else {
    throw 'Only Windows and macOS are supported.'
}
