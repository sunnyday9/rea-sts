param([switch]$SkipBuild)
$ErrorActionPreference = 'Stop'
$workspace = Split-Path -Parent $PSScriptRoot
$runtimePath = Join-Path $workspace 'runtime/Slay the Spire 2'
$exePath = Join-Path $runtimePath 'SlayTheSpire2.exe'
if (!(Test-Path -LiteralPath $exePath)) { throw 'Run scripts/stage-runtime.ps1 first.' }
Copy-Item -LiteralPath (Join-Path $workspace 'runtime-config/override.cfg') -Destination $runtimePath
if (!$SkipBuild) { & (Join-Path $PSScriptRoot 'build.ps1') }
$gameArgs = @('--rendering-method', 'gl_compatibility', '--rendering-driver', 'opengl3', '--force-steam', 'off') + $args
Push-Location $runtimePath
try {
    & $exePath @gameArgs
} finally {
    Pop-Location
}
