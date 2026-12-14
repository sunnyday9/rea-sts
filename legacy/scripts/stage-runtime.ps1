param(
    [string]$InstallationPath = 'D:\SteamLibrary\steamapps\common\Slay the Spire 2'
)
$ErrorActionPreference = 'Stop'
$workspace = Split-Path -Parent $PSScriptRoot
$originalAssembly = Join-Path $InstallationPath 'data_sts2_windows_x86_64/sts2.dll'
$expectedHash = '0861BFA1DF347538D932F22D580E75420F08082792EB914E53B4882764ACDBE9'
if ((Get-FileHash -Algorithm SHA256 -LiteralPath $originalAssembly).Hash -ne $expectedHash) {
    throw 'The installed assembly differs from the recovered v0.111.0 target. Revalidate before staging a newer build.'
}
$originalDir = Join-Path $workspace '.tools/original'
New-Item -ItemType Directory -Path $originalDir -Force | Out-Null
Copy-Item -LiteralPath $originalAssembly -Destination (Join-Path $originalDir 'sts2.dll')
$runtimePath = Join-Path $workspace 'runtime/Slay the Spire 2'
& robocopy $InstallationPath $runtimePath /E /COPY:DAT /DCOPY:DAT /R:1 /W:1 /NFL /NDL /NJH /NJS
if ($LASTEXITCODE -ge 8) { throw 'Copying the game runtime failed.' }
Copy-Item -LiteralPath (Join-Path $workspace 'runtime-config/override.cfg') -Destination $runtimePath
Write-Output "Staged runtime: $runtimePath"
