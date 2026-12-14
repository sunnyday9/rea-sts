$ErrorActionPreference = 'Stop'
$workspace = Split-Path -Parent $PSScriptRoot
$core = Join-Path $workspace 'game/Spire.Core.dll'
$app = Join-Path $workspace 'game/ReaSpire.dll'
if (!(Test-Path -LiteralPath $core) -or !(Test-Path -LiteralPath $app)) {
    throw 'Build the independent game first with scripts/build.ps1.'
}
$rea = Join-Path $PSScriptRoot 'rea.ps1'
$runId = (Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + [Guid]::NewGuid().ToString('N').Substring(0,6)
$evidence = Join-Path $workspace ('evidence/raw/independent-' + $runId)
New-Item -ItemType Directory -Path $evidence | Out-Null
& $rea inspect-managed-artifact $core --json > (Join-Path $evidence 'core-artifact.json')
if ($LASTEXITCODE -ne 0) { throw 'REA could not inspect the independent core.' }
& $rea inspect-managed-members $core --detail summary --evidence-bundle (Join-Path $evidence 'core-members-bundle.json') --json > (Join-Path $evidence 'core-members-summary.json')
if ($LASTEXITCODE -ne 0) { throw 'REA could not inspect the independent rules members.' }
& $rea inspect-managed-artifact $app --json > (Join-Path $evidence 'app-artifact.json')
if ($LASTEXITCODE -ne 0) { throw 'REA could not inspect the independent application.' }
Write-Output "Independent game REA evidence: $evidence"
