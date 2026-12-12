param([string]$Destination = (Join-Path $PSScriptRoot '..\.deps\BepInEx_win_x64_5.4.23.5'))
$ErrorActionPreference = 'Stop'
$expected = '82F9878551030F54657792C0740D9D51A09500EEAE1FBA21106B0C441E6732C4'
$coreHash = '8255B28902886085C578B9E427D3073C97002DB85176D2090CDEDA90EF14CE70'
$doorstopHash = '8C6CDBC38836DEE87E3368F5DE1994D7C0CCEBF29E4CE7ABA3C0981F9375412C'
$target = [IO.Path]::GetFullPath($Destination)
$core = Join-Path $target 'BepInEx\core\BepInEx.dll'
$doorstop = Join-Path $target 'winhttp.dll'
if ((Test-Path -LiteralPath $core) -and (Test-Path -LiteralPath $doorstop)) {
    if (((Get-FileHash -LiteralPath $core -Algorithm SHA256).Hash -eq $coreHash) -and
        ((Get-FileHash -LiteralPath $doorstop -Algorithm SHA256).Hash -eq $doorstopHash)) {
        Write-Host "Official BepInEx 5.4.23.5 ready: $target"
        return
    }
}
$downloads = Join-Path (Split-Path -Parent $target) 'downloads'
New-Item -ItemType Directory -Path $downloads -Force | Out-Null
$archive = Join-Path $downloads 'BepInEx_win_x64_5.4.23.5.zip'
if (-not (Test-Path -LiteralPath $archive)) {
    Invoke-WebRequest -Uri 'https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.5/BepInEx_win_x64_5.4.23.5.zip' -OutFile $archive
}
if ((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ne $expected) {
    throw 'Official BepInEx archive SHA-256 mismatch.'
}
New-Item -ItemType Directory -Path $target -Force | Out-Null
Expand-Archive -LiteralPath $archive -DestinationPath $target -Force
if (((Get-FileHash -LiteralPath $core -Algorithm SHA256).Hash -ne $coreHash) -or
    ((Get-FileHash -LiteralPath $doorstop -Algorithm SHA256).Hash -ne $doorstopHash)) {
    throw 'Extracted BepInEx files failed SHA-256 verification.'
}
Write-Host "Official BepInEx 5.4.23.5 ready: $target"
