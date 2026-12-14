param(
    [string]$GameRoot = '',
    [string]$GameReferencesTag = '',
    [string]$GitHubToken = '',
    [string]$OutputDirectory = (Join-Path $PSScriptRoot 'releases')
)
$ErrorActionPreference = 'Stop'
$version = & (Join-Path $PSScriptRoot 'tools\Get-PluginVersion.ps1')
& (Join-Path $PSScriptRoot 'build.ps1') -Configuration Release -GameRoot $GameRoot -GameReferencesTag $GameReferencesTag -GitHubToken $GitHubToken
$outputRoot = [IO.Path]::GetFullPath($OutputDirectory)
New-Item -ItemType Directory -Path $outputRoot -Force | Out-Null
$bepinexRoot = Join-Path $PSScriptRoot '.deps\BepInEx_win_x64_5.4.23.5'
$archives = @()
foreach ($suffix in @('', '-with-BepInEx', '-annw')) {
    $bundled = $suffix -eq '-with-BepInEx'
    $manual = $suffix -ne '-annw'
    $staging = [IO.Path]::GetFullPath((Join-Path $outputRoot ('.staging-' + [Guid]::NewGuid().ToString('N'))))
    if (-not $staging.StartsWith($outputRoot + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Unsafe staging path: $staging"
    }
    New-Item -ItemType Directory -Path $staging | Out-Null
    try {
        $pluginTarget = Join-Path $staging 'BepInEx\plugins\XingyiStarry.Minimap'
        New-Item -ItemType Directory -Path $pluginTarget -Force | Out-Null
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'dist\BepInEx\plugins\XingyiStarry.Minimap\XingyiStarry.Minimap.dll') -Destination $pluginTarget
        if ($manual) {
            Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'PACKAGE-README.txt') -Destination (Join-Path $staging 'README-XingyiStarry-Minimap.txt')
            Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'LICENSE') -Destination (Join-Path $staging 'LICENSE-XingyiStarry-Minimap.txt')
            Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'THIRD-PARTY-NOTICES.md') -Destination $staging
        }
        if ($bundled) {
            $coreTarget = Join-Path $staging 'BepInEx\core'
            New-Item -ItemType Directory -Path $coreTarget -Force | Out-Null
            Get-ChildItem -LiteralPath (Join-Path $bepinexRoot 'BepInEx\core') -Filter '*.dll' -File |
                ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $coreTarget }
            foreach ($name in @('winhttp.dll', 'doorstop_config.ini')) {
                Copy-Item -LiteralPath (Join-Path $bepinexRoot $name) -Destination $staging
            }
            Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'licenses') -Destination $staging -Recurse
        }
        $archive = Join-Path $outputRoot "XingyiStarry-Minimap-$version$suffix.zip"
        if (Test-Path -LiteralPath $archive) { throw "Refusing to overwrite existing archive: $archive" }
        Compress-Archive -Path (Join-Path $staging '*') -DestinationPath $archive -CompressionLevel Optimal
        $archives += $archive
        Write-Host "Package ready: $archive"
    } finally {
        if (Test-Path -LiteralPath $staging) { Remove-Item -LiteralPath $staging -Recurse -Force }
    }
}
& (Join-Path $PSScriptRoot 'tools\Test-ReleasePackages.ps1') -OutputDirectory $outputRoot
& (Join-Path $PSScriptRoot 'tools\Test-ReleasePackagePolicy.ps1')
Get-FileHash -LiteralPath $archives -Algorithm SHA256 |
    ForEach-Object { "$($_.Hash.ToLowerInvariant())  $(Split-Path -Leaf $_.Path)" } |
    Set-Content -LiteralPath (Join-Path $outputRoot 'SHA256SUMS.txt') -Encoding ascii
