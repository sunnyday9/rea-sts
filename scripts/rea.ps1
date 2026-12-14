$ErrorActionPreference = 'Stop'
$workspace = Split-Path -Parent $PSScriptRoot
$toolRoot = Join-Path $workspace '.tools/rea/node_modules'
$nodePath = Join-Path $toolRoot 'node/bin/node.exe'
$cliPath = Join-Path $toolRoot 'rea-agents/scripts/rea.mjs'
if (!(Test-Path -LiteralPath $nodePath) -or !(Test-Path -LiteralPath $cliPath)) {
    throw 'Local REA is missing. Run scripts/bootstrap-tools.ps1 first.'
}
& $nodePath $cliPath @args
exit $LASTEXITCODE
