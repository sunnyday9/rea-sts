$ErrorActionPreference = 'Stop'
$workspace = Split-Path -Parent $PSScriptRoot
$runtimeExe = Join-Path $workspace 'runtime/Slay the Spire 2/SlayTheSpire2.exe'
$runningCopy = Get-Process -Name SlayTheSpire2 -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $runtimeExe }
if ($runningCopy) { throw 'Close the reconstructed game before rebuilding its assembly.' }
$sdkRoot = Join-Path $workspace '.tools/dotnet-9.0.320'
$dotnet = Join-Path $sdkRoot 'dotnet.exe'
if (!(Test-Path -LiteralPath $dotnet)) { throw 'Run scripts/bootstrap-tools.ps1 first.' }
$previousDotnetRoot = $env:DOTNET_ROOT
try {
    $env:DOTNET_ROOT = $sdkRoot
    & $dotnet build (Join-Path $workspace 'src/sts2/sts2.csproj') --configuration Release --nologo --verbosity minimal
    if ($LASTEXITCODE -ne 0) { throw 'The recovered C# project did not compile.' }
    $originalAssembly = Join-Path $workspace '.tools/original/sts2.dll'
    if (!(Test-Path -LiteralPath $originalAssembly)) { throw 'Run scripts/stage-runtime.ps1 to retain the original assembly metadata.' }
    if ((Get-FileHash -Algorithm SHA256 -LiteralPath $originalAssembly).Hash -ne '0861BFA1DF347538D932F22D580E75420F08082792EB914E53B4882764ACDBE9') {
        throw 'The original metadata reference differs from the recovered target.'
    }
    $toolOutput = Join-Path $workspace '.tools/initialization-tool/out'
    & $dotnet build (Join-Path $workspace 'tools/RestoreInitializationSemantics/RestoreInitializationSemantics.csproj') --configuration Release --output $toolOutput --nologo --verbosity minimal
    if ($LASTEXITCODE -ne 0) { throw 'The initialization metadata tool did not compile.' }
    $evidenceDir = Join-Path $workspace 'evidence/raw'
    New-Item -ItemType Directory -Path $evidenceDir -Force | Out-Null
    & $dotnet (Join-Path $toolOutput 'RestoreInitializationSemantics.dll') $originalAssembly (Join-Path $workspace 'src/sts2/bin/Release/net9.0/sts2.dll') > (Join-Path $evidenceDir 'initialization-latest.json')
    if ($LASTEXITCODE -ne 0) { throw 'Restoring the original initialization metadata failed.' }
    $runtimeData = Join-Path $workspace 'runtime/Slay the Spire 2/data_sts2_windows_x86_64'
    if (!(Test-Path -LiteralPath $runtimeData)) { throw 'Run scripts/stage-runtime.ps1 first.' }
    Copy-Item -LiteralPath (Join-Path $workspace 'src/sts2/bin/Release/net9.0/sts2.dll') -Destination $runtimeData
    Copy-Item -LiteralPath (Join-Path $workspace 'src/sts2/bin/Release/net9.0/sts2.pdb') -Destination $runtimeData
} finally {
    $env:DOTNET_ROOT = $previousDotnetRoot
}
