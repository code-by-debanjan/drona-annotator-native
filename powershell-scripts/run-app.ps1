$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

if ([Environment]::OSVersion.Platform -ne [PlatformID]::Win32NT) {
    throw 'Drona Annotator is supported only on Windows.'
}

$projectPath = Join-Path $PSScriptRoot 'windows\src\Drona.Wpf\Drona.Wpf.csproj'
Push-Location -LiteralPath $PSScriptRoot
try {
    & dotnet run --project $projectPath -c Debug
    if ($LASTEXITCODE -ne 0) { throw "dotnet run failed with exit code $LASTEXITCODE." }
} finally {
    Pop-Location
}
