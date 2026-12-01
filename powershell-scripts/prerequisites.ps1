$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

if ($PSEdition -eq 'Desktop') {
    $isWindowsHost = $true
} elseif (Get-Variable -Name IsWindows -Scope Global -ErrorAction SilentlyContinue) {
    $isWindowsHost = $IsWindows
} else {
    $isWindowsHost = [System.Runtime.InteropServices.RuntimeInformation]::IsOSPlatform(
        [System.Runtime.InteropServices.OSPlatform]::Windows
    )
}

function Invoke-Native {
    param([string]$Program, [string[]]$Arguments)
    & $Program @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Program failed with exit code $LASTEXITCODE." }
}

if ($isWindowsHost) {
    $root = $PSScriptRoot
    Push-Location $root
    try {
        $dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
        $sdkReady = $false
        if ($dotnet) {
            & $dotnet.Source --version 2>$null | Out-Null
            $sdkReady = $LASTEXITCODE -eq 0
        }
        if (-not $sdkReady) {
            if (-not (Get-Command winget -ErrorAction SilentlyContinue)) {
                throw 'Install Windows Package Manager (winget) to install the .NET SDK.'
            }
            Invoke-Native winget @('install', '--id', 'Microsoft.DotNet.SDK.10', '--exact', '--accept-package-agreements', '--accept-source-agreements')
            $env:PATH = "$(Join-Path $env:ProgramFiles 'dotnet');$env:PATH"
        }
        Invoke-Native dotnet @('--version')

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
} else {
    throw 'Drona Annotator is supported only on Windows.'
}
