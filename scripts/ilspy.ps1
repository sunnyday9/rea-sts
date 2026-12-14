$ErrorActionPreference = 'Stop'
$workspace = Split-Path -Parent $PSScriptRoot
$sdkRoot = Join-Path $workspace '.tools/dotnet-9.0.320'
$ilspy = Join-Path $workspace '.tools/ilspy/ilspycmd.exe'
if (!(Test-Path -LiteralPath $ilspy) -or !(Test-Path -LiteralPath (Join-Path $sdkRoot 'dotnet.exe'))) {
    throw 'The workspace-local ILSpy or .NET installation is missing.'
}
$previousDotnetRoot = $env:DOTNET_ROOT
$previousRollForward = $env:DOTNET_ROLL_FORWARD
try {
    $env:DOTNET_ROOT = $sdkRoot
    $env:DOTNET_ROLL_FORWARD = 'Major'
    & $ilspy @args
    $toolExitCode = $LASTEXITCODE
} finally {
    $env:DOTNET_ROOT = $previousDotnetRoot
    $env:DOTNET_ROLL_FORWARD = $previousRollForward
}
exit $toolExitCode
