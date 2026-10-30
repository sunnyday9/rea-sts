param([switch]$Rebuild, [switch]$SkipBuild)
$ErrorActionPreference = 'Stop'
$workspace = Split-Path -Parent $PSScriptRoot
$game = Join-Path $workspace 'game'
$exe = Join-Path $game 'ReaSpire.exe'
if ($Rebuild -or !(Test-Path -LiteralPath $exe)) {
    if ($SkipBuild) { throw 'The independent game has not been built. Run scripts/build.ps1.' }
    & (Join-Path $PSScriptRoot 'build-independent.ps1')
}
if (!(Test-Path -LiteralPath $exe)) { throw 'Independent executable not found.' }
$running = Get-Process -Name ReaSpire -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe }
if ($running) { Write-Output 'REA Spire is already running.'; return }
Start-Process -FilePath $exe -WorkingDirectory $game -WindowStyle Normal
