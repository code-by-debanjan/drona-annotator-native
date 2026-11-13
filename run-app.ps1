#requires -Version 7.0
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

Push-Location $PSScriptRoot
try {
    if ($IsWindows) {
        & dotnet run --project windows/src/Drona.Wpf/Drona.Wpf.csproj -c Debug
        if ($LASTEXITCODE -ne 0) { throw "dotnet run failed with exit code $LASTEXITCODE." }
    } elseif ($IsMacOS) {
        $derived = Join-Path $PSScriptRoot 'artifacts/dev-macos'
        & xcodebuild build -project macos/DronaAnnotator.xcodeproj -scheme DronaAnnotator -configuration Debug -destination 'platform=macOS' -derivedDataPath $derived CODE_SIGNING_ALLOWED=NO
        if ($LASTEXITCODE -ne 0) { throw "xcodebuild failed with exit code $LASTEXITCODE." }
        $app = Join-Path $derived 'Build/Products/Debug/DronaAnnotator.app'
        if (-not (Test-Path $app -PathType Container)) { throw "Built app not found: $app" }
        & open $app
        if ($LASTEXITCODE -ne 0) { throw "Could not open $app (exit code $LASTEXITCODE)." }
    } else {
        throw 'Only Windows and macOS are supported.'
    }
} finally {
    Pop-Location
}
