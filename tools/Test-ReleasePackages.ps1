param([Parameter(Mandatory = $true)][string]$OutputDirectory)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
$version = & (Join-Path $PSScriptRoot 'Get-PluginVersion.ps1')
foreach ($suffix in @('', '-with-BepInEx')) {
    $archive = Join-Path $OutputDirectory "XingyiStarry-Minimap-$version$suffix.zip"
    $zip = [IO.Compression.ZipFile]::OpenRead($archive)
    try {
        $entries = @($zip.Entries | Where-Object { $_.Name } | ForEach-Object { $_.FullName.Replace('\', '/') })
        foreach ($required in @('BepInEx/plugins/XingyiStarry.Minimap/XingyiStarry.Minimap.dll', 'README-XingyiStarry-Minimap.txt', 'LICENSE-XingyiStarry-Minimap.txt', 'THIRD-PARTY-NOTICES.md')) {
            if ($required -notin $entries) { throw "Missing $required in $archive" }
        }
        if ($entries -match 'EarlyPatcher|DebugTools|NoSteam|Assembly-CSharp|UnityEngine|Unity\.TextMeshPro|\.pdb$|\.nupkg$|NuGet\.Config') {
            throw "Unexpected development/game files in $archive"
        }
        $pluginDlls = @($entries | Where-Object { $_ -like 'BepInEx/plugins/*' })
        if ($pluginDlls.Count -ne 1) { throw "Unexpected plugin payload in $archive" }
        if ($suffix) {
            foreach ($required in @('BepInEx/core/BepInEx.dll', 'BepInEx/core/0Harmony.dll', 'winhttp.dll', 'doorstop_config.ini', 'licenses/UnityDoorstop-4.5.0-LGPL-2.1.txt')) {
                if ($required -notin $entries) { throw "Missing $required in $archive" }
            }
        } elseif ($entries -match '^BepInEx/core/|^winhttp\.dll$|^doorstop_config\.ini$') {
            throw 'Standard archive must not contain BepInEx core.'
        }
    } finally { $zip.Dispose() }
}
Write-Host 'Both release archives passed payload validation.'
