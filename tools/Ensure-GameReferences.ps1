param(
    [Parameter(Mandatory = $true)][string]$Tag,
    [string]$Token = ''
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$manifest = Get-Content -Raw -LiteralPath (Join-Path $root 'game-references.json') | ConvertFrom-Json
if ($Tag -ne $manifest.tag) { throw "Expected pinned game reference tag $($manifest.tag)." }
$destination = Join-Path $root ".deps\game-references\$Tag"
if (Test-Path -LiteralPath $destination) {
    try {
        & (Join-Path $PSScriptRoot 'Test-GameReferences.ps1') -GameRoot $destination
        return
    } catch { Write-Host 'Restoring the pinned reference set.' }
}
if (-not $Token) { $Token = $env:GH_PACKAGES_TOKEN }
if (-not $Token) { $Token = $env:GITHUB_TOKEN }
if (-not $Token -and (Get-Command gh -ErrorAction SilentlyContinue)) {
    $Token = (& gh auth token).Trim()
    if ($LASTEXITCODE -ne 0) { $Token = '' }
}
if (-not $Token) { throw 'Package read access is required. Set GH_PACKAGES_TOKEN or sign in with gh.' }
$depsRoot = [IO.Path]::GetFullPath((Join-Path $root '.deps'))
$work = [IO.Path]::GetFullPath((Join-Path $depsRoot ('.restore-' + [Guid]::NewGuid().ToString('N'))))
if (-not $work.StartsWith($depsRoot + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
    throw "Unsafe temporary path: $work"
}
New-Item -ItemType Directory -Path $work -Force | Out-Null
try {
    $config = Join-Path $work 'NuGet.Config'
    '<configuration><packageSources><clear /></packageSources></configuration>' | Set-Content -LiteralPath $config -Encoding utf8
    & dotnet nuget add source $manifest.source --name github --username $manifest.owner --password $Token --store-password-in-clear-text --configfile $config | Out-Host
    if ($LASTEXITCODE -ne 0) { throw 'Could not configure the private package source.' }
    $project = Join-Path $work 'Restore.csproj'
    @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>net8.0</TargetFramework></PropertyGroup>
  <ItemGroup><PackageReference Include="$($manifest.packageId)" Version="[$($manifest.version)]" /></ItemGroup>
</Project>
"@ | Set-Content -LiteralPath $project -Encoding utf8
    $packages = Join-Path $work 'packages'
    & dotnet restore $project --configfile $config --packages $packages --no-cache -p:NuGetAudit=false | Out-Host
    if ($LASTEXITCODE -ne 0) { throw 'Game reference restore failed.' }
    $package = Join-Path $packages "$($manifest.packageId.ToLowerInvariant())\$($manifest.version)\refs"
    & (Join-Path $PSScriptRoot 'Test-GameReferences.ps1') -GameRoot $package
    New-Item -ItemType Directory -Path (Join-Path $destination 'AnnW_Data\Managed') -Force | Out-Null
    foreach ($entry in $manifest.files) {
        Copy-Item -LiteralPath (Join-Path $package "AnnW_Data\Managed\$($entry.file)") -Destination (Join-Path $destination 'AnnW_Data\Managed') -Force
    }
    & (Join-Path $PSScriptRoot 'Test-GameReferences.ps1') -GameRoot $destination
} finally {
    if (Test-Path -LiteralPath $work) { Remove-Item -LiteralPath $work -Recurse -Force }
}
