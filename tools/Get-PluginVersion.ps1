$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$source = Get-Content -Raw -LiteralPath (Join-Path $root 'src\XingyiStarry.Minimap\XingyiStarryMinimapPlugin.cs')
$match = [regex]::Match($source, 'PluginVersion\s*=\s*"(\d+\.\d+\.\d+)"')
if (-not $match.Success) { throw 'Could not determine PluginVersion.' }
$version = $match.Groups[1].Value
[xml]$project = Get-Content -Raw -LiteralPath (Join-Path $root 'src\XingyiStarry.Minimap\XingyiStarry.Minimap.csproj')
if ($project.Project.PropertyGroup.Version -ne $version) { throw 'Project Version and PluginVersion differ.' }
return $version
