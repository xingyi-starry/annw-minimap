param([string]$GameRoot = (Join-Path $PSScriptRoot '..\Tactical Annihilation'))
$ErrorActionPreference = 'Stop'
$gamePath = [IO.Path]::GetFullPath($GameRoot)
foreach ($file in @('AnnW.exe', 'BepInEx\core\BepInEx.dll')) {
    if (-not (Test-Path -LiteralPath (Join-Path $gamePath $file))) { throw "Game with BepInEx 5 required: missing $file" }
}
& (Join-Path $PSScriptRoot 'build.ps1') -GameRoot $gamePath
$destination = Join-Path $gamePath 'BepInEx\plugins\XingyiStarry.Minimap'
New-Item -ItemType Directory -Path $destination -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'dist\BepInEx\plugins\XingyiStarry.Minimap\XingyiStarry.Minimap.dll') -Destination $destination -Force
Write-Host "Installed: $destination"
