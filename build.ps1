param(
    [string]$GameRoot = '',
    [ValidateSet('Release', 'Debug')][string]$Configuration = 'Release',
    [string]$GameReferencesTag = '',
    [string]$GitHubToken = ''
)
$ErrorActionPreference = 'Stop'
if ($GameReferencesTag) {
    if ($GameRoot) { throw 'Specify either -GameRoot or -GameReferencesTag, not both.' }
    & (Join-Path $PSScriptRoot 'tools\Ensure-GameReferences.ps1') -Tag $GameReferencesTag -Token $GitHubToken
    $GameRoot = Join-Path $PSScriptRoot ".deps\game-references\$GameReferencesTag"
}
if (-not $GameRoot) { $GameRoot = Join-Path $PSScriptRoot '..\Tactical Annihilation' }
$gamePath = [IO.Path]::GetFullPath($GameRoot)
foreach ($process in Get-Process -Name AnnW -ErrorAction SilentlyContinue) {
    if ($process.Path -eq (Join-Path $gamePath 'AnnW.exe')) { throw 'Exit the target AnnW instance before building.' }
}
& (Join-Path $PSScriptRoot 'tools\Ensure-BepInEx.ps1')
& (Join-Path $PSScriptRoot 'tools\Test-GameReferences.ps1') -GameRoot $gamePath
$project = Join-Path $PSScriptRoot 'src\XingyiStarry.Minimap\XingyiStarry.Minimap.csproj'
& dotnet build $project -c $Configuration "-p:GameRoot=$gamePath" -p:UseSharedCompilation=false -p:NuGetAudit=false -p:DebugType=None
if ($LASTEXITCODE -ne 0) { throw 'Minimap build failed.' }
$destination = Join-Path $PSScriptRoot 'dist\BepInEx\plugins\XingyiStarry.Minimap'
New-Item -ItemType Directory -Path $destination -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $PSScriptRoot "src\XingyiStarry.Minimap\bin\$Configuration\netstandard2.1\XingyiStarry.Minimap.dll") -Destination $destination -Force
Write-Host "Built: $destination"
