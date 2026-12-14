param(
    [string]$InstallationPath = 'D:\SteamLibrary\steamapps\common\Slay the Spire 2'
)
$ErrorActionPreference = 'Stop'
$workspace = Split-Path -Parent $PSScriptRoot
$rea = Join-Path $PSScriptRoot 'rea.ps1'
$evidenceDir = Join-Path $workspace ('evidence/raw/' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $evidenceDir | Out-Null
$assembly = Join-Path $InstallationPath 'data_sts2_windows_x86_64/sts2.dll'
& $rea inspect-managed-artifact $assembly --json > (Join-Path $evidenceDir 'assembly.json')
if ($LASTEXITCODE -ne 0) { throw 'REA assembly inspection failed.' }
& $rea inspect-artifact (Join-Path $InstallationPath 'SlayTheSpire2.pck') --detail summary --evidence_output (Join-Path $evidenceDir 'pck-evidence.json') --json > (Join-Path $evidenceDir 'pck-summary.json')
if ($LASTEXITCODE -ne 0) { throw 'REA PCK inspection failed.' }
Write-Output "REA evidence saved under $evidenceDir"
