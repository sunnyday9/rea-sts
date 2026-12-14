param([string]$DotnetPath)
$ErrorActionPreference = 'Stop'
$workspace = Split-Path -Parent $PSScriptRoot
$sdk = Join-Path $workspace '.tools/dotnet-9.0.320'
$dotnet = Join-Path $sdk 'dotnet.exe'
if ($DotnetPath) { $dotnet = (Get-Command $DotnetPath -ErrorAction Stop).Source }
$output = Join-Path $workspace 'game'
$exe = Join-Path $output 'ReaSpire.exe'
if (!(Test-Path -LiteralPath $dotnet)) { throw 'Install the workspace tools with scripts/bootstrap-tools.ps1 first.' }
$running = Get-Process -Name ReaSpire -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe }
if ($running) { throw 'Close REA Spire before rebuilding.' }
$oldRoot = $env:DOTNET_ROOT
$oldHome = $env:DOTNET_CLI_HOME
$oldPackages = $env:NUGET_PACKAGES
$oldTelemetry = $env:DOTNET_CLI_TELEMETRY_OPTOUT
try {
    $env:DOTNET_ROOT = $sdk
    $env:DOTNET_CLI_HOME = Join-Path $workspace '.tools/dotnet-home'
    $env:NUGET_PACKAGES = Join-Path $workspace '.tools/nuget'
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    & $dotnet publish (Join-Path $workspace 'standalone/Spire.App/Spire.App.csproj') -c Release -r win-x64 --self-contained true --output $output -p:PublishSingleFile=false -p:PublishTrimmed=false --nologo --verbosity minimal
    if ($LASTEXITCODE -ne 0) { throw 'Publishing the independent game failed.' }
    if (!(Test-Path -LiteralPath $exe)) { throw 'The independent game executable was not produced.' }
    Write-Output "Ready: $exe"
} finally {
    $env:DOTNET_ROOT = $oldRoot
    $env:DOTNET_CLI_HOME = $oldHome
    $env:NUGET_PACKAGES = $oldPackages
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = $oldTelemetry
}
