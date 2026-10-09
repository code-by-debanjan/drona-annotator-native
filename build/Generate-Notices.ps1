param(
    [string]$AssetsPath = "$PSScriptRoot\..\windows\src\Drona.Wpf\obj\project.assets.json",
    [string]$OutputPath = "$PSScriptRoot\..\windows\src\Drona.Wpf\Assets\Licenses\ThirdPartyNotices.txt"
)
$ErrorActionPreference = 'Stop'
$assets = Get-Content -LiteralPath $AssetsPath -Raw -Encoding UTF8 | ConvertFrom-Json
$text = [System.Text.StringBuilder]::new()
[void]$text.AppendLine('Drona Annotator - Third-party notices')
[void]$text.AppendLine('Runtime NuGet dependencies:')
$packages = @($assets.libraries.PSObject.Properties | Where-Object { $_.Value.type -eq 'package' } | Sort-Object Name)
if ($packages.Count -eq 0) { throw 'No runtime dependency notices were found.' }
foreach ($package in $packages) {
    $folder = $null
    foreach ($root in $assets.packageFolders.PSObject.Properties.Name) {
        $candidate = Join-Path $root $package.Value.path
        if (Test-Path -LiteralPath $candidate) { $folder = $candidate; break }
    }
    if ($null -eq $folder) { throw "Package files missing: $($package.Name)" }
    $nuspec = Get-ChildItem -LiteralPath $folder -Filter *.nuspec | Select-Object -First 1
    [xml]$metadata = Get-Content -LiteralPath $nuspec.FullName -Raw -Encoding UTF8
    $license = $metadata.SelectSingleNode("//*[local-name()='metadata']/*[local-name()='license']")
    if ($null -eq $license) { throw "A license must be reviewed for $($package.Name)" }
    [void]$text.AppendLine('')
    [void]$text.AppendLine($package.Name)
    [void]$text.AppendLine("License: $($license.InnerText)")
    $licenseFiles = @($package.Value.files | Where-Object { $_ -match '(^|/)(LICENSE[^/]*|License\.md|ThirdPartyNotices\.txt)$' })
    if ($license.GetAttribute('type') -eq 'file') { $licenseFiles += $license.InnerText }
    foreach ($file in ($licenseFiles | Select-Object -Unique)) {
        [void]$text.AppendLine((Get-Content -LiteralPath (Join-Path $folder $file) -Raw -Encoding UTF8))
    }
}
[void]$text.AppendLine('')
[void]$text.AppendLine('Fonts: Windows-provided fonts only; no third-party font files are bundled.')
[void]$text.AppendLine('Icons: original Drona vector icons and placeholder app icon; no third-party icon set is bundled.')
[void]$text.AppendLine('The .NET and Windows Desktop frameworks are provided by Microsoft under their own licenses.')
[System.IO.Directory]::CreateDirectory([System.IO.Path]::GetDirectoryName([System.IO.Path]::GetFullPath($OutputPath))) | Out-Null
[System.IO.File]::WriteAllText([System.IO.Path]::GetFullPath($OutputPath), $text.ToString(), [System.Text.UTF8Encoding]::new($false))
if ((Get-Item -LiteralPath $OutputPath).Length -eq 0) { throw 'Third-party notices are empty.' }
Write-Output "Generated notices for $($packages.Count) runtime package(s)."