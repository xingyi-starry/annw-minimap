param([Parameter(Mandatory = $true)][string]$GameRoot)
$ErrorActionPreference = 'Stop'
$manifest = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot '..\game-references.json') | ConvertFrom-Json
foreach ($entry in $manifest.files) {
    $file = Join-Path $GameRoot "AnnW_Data\Managed\$($entry.file)"
    if (-not (Test-Path -LiteralPath $file -PathType Leaf)) { throw "Missing game reference: $file" }
    if ((Get-Item -LiteralPath $file).Length -ne [long]$entry.size -or
        (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -ne $entry.sha256) {
        throw "Game reference does not match $($manifest.tag): $($entry.file)"
    }
}
Write-Host "Game references verified: $($manifest.tag)"
