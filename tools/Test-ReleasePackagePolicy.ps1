$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression

$version = & (Join-Path $PSScriptRoot 'Get-PluginVersion.ps1')
$validator = Join-Path $PSScriptRoot 'Test-ReleasePackages.ps1'
$tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$testRoot = [IO.Path]::GetFullPath((Join-Path $tempRoot ('annw-minimap-package-policy-' + [Guid]::NewGuid().ToString('N'))))
if (-not $testRoot.StartsWith($tempRoot, [StringComparison]::OrdinalIgnoreCase)) {
    throw "Unsafe test path: $testRoot"
}

function Add-ZipEntry {
    param(
        [IO.Compression.ZipArchive]$Zip,
        [string]$Path,
        [byte[]]$Bytes
    )
    $entry = $Zip.CreateEntry($Path)
    $stream = $entry.Open()
    try { $stream.Write($Bytes, 0, $Bytes.Length) } finally { $stream.Dispose() }
}

function New-FixtureSet {
    param(
        [string]$Name,
        [hashtable]$ExtraAnnwEntries = @{}
    )
    $directory = Join-Path $testRoot $Name
    New-Item -ItemType Directory -Path $directory | Out-Null
    foreach ($suffix in @('', '-with-BepInEx', '-annw')) {
        $archive = Join-Path $directory "XingyiStarry-Minimap-$version$suffix.zip"
        $stream = [IO.File]::Open($archive, [IO.FileMode]::CreateNew)
        $zip = [IO.Compression.ZipArchive]::new($stream, [IO.Compression.ZipArchiveMode]::Create)
        try {
            Add-ZipEntry -Zip $zip -Path 'BepInEx/plugins/XingyiStarry.Minimap/XingyiStarry.Minimap.dll' -Bytes ([Text.Encoding]::UTF8.GetBytes('synthetic-plugin'))
            if ($suffix -ne '-annw') {
                Add-ZipEntry -Zip $zip -Path 'README-XingyiStarry-Minimap.txt' -Bytes ([Text.Encoding]::UTF8.GetBytes('readme'))
                Add-ZipEntry -Zip $zip -Path 'LICENSE-XingyiStarry-Minimap.txt' -Bytes ([Text.Encoding]::UTF8.GetBytes('license'))
                Add-ZipEntry -Zip $zip -Path 'THIRD-PARTY-NOTICES.md' -Bytes ([Text.Encoding]::UTF8.GetBytes('notices'))
            }
            if ($suffix -eq '-with-BepInEx') {
                Add-ZipEntry -Zip $zip -Path 'BepInEx/core/BepInEx.dll' -Bytes ([Text.Encoding]::UTF8.GetBytes('bepinex'))
                Add-ZipEntry -Zip $zip -Path 'BepInEx/core/0Harmony.dll' -Bytes ([Text.Encoding]::UTF8.GetBytes('harmony'))
                Add-ZipEntry -Zip $zip -Path 'winhttp.dll' -Bytes ([Text.Encoding]::UTF8.GetBytes('doorstop'))
                Add-ZipEntry -Zip $zip -Path 'doorstop_config.ini' -Bytes ([Text.Encoding]::UTF8.GetBytes('config'))
                Add-ZipEntry -Zip $zip -Path 'licenses/UnityDoorstop-4.5.0-LGPL-2.1.txt' -Bytes ([Text.Encoding]::UTF8.GetBytes('lgpl'))
            }
            if ($suffix -eq '-annw') {
                foreach ($path in $ExtraAnnwEntries.Keys) {
                    Add-ZipEntry -Zip $zip -Path $path -Bytes ([Text.Encoding]::UTF8.GetBytes($ExtraAnnwEntries[$path]))
                }
            }
        } finally {
            $zip.Dispose()
            $stream.Dispose()
        }
    }
    return $directory
}

function Assert-InvalidFixture {
    param([string]$Directory)
    $rejected = $false
    try { & $validator -OutputDirectory $Directory } catch { $rejected = $true }
    if (-not $rejected) { throw "Invalid ANNW fixture was accepted: $Directory" }
}

New-Item -ItemType Directory -Path $testRoot | Out-Null
try {
    $valid = New-FixtureSet -Name 'valid'
    & $validator -OutputDirectory $valid

    $invalidCases = @(
        @{ Name = 'root-readme'; Entries = @{ 'README.txt' = 'not allowed' } },
        @{ Name = 'plugin-license'; Entries = @{ 'BepInEx/plugins/XingyiStarry.Minimap/LICENSE.txt' = 'not allowed' } },
        @{ Name = 'runtime'; Entries = @{ 'BepInEx/core/BepInEx.dll' = 'not allowed' } },
        @{ Name = 'extra-payload'; Entries = @{ 'BepInEx/plugins/XingyiStarry.Minimap/Extra.dll' = 'not allowed' } },
        @{ Name = 'backslash-path'; Entries = @{ 'BepInEx\plugins\XingyiStarry.Minimap\Extra.dll' = 'not allowed' } }
    )
    foreach ($case in $invalidCases) {
        $directory = New-FixtureSet -Name $case.Name -ExtraAnnwEntries $case.Entries
        Assert-InvalidFixture -Directory $directory
    }
    Write-Host 'Synthetic ANNW package policy tests passed.'
} finally {
    if (Test-Path -LiteralPath $testRoot) { Remove-Item -LiteralPath $testRoot -Recurse -Force }
}
