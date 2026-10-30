param([string]$OutputDirectory = '.verification/packages', [string]$DotnetPath = 'dotnet', [string]$PackageName)
$ErrorActionPreference = 'Stop'
$workspace = Split-Path -Parent $PSScriptRoot
$summary = Join-Path $workspace '.verification/ci/summary.json'
if (!(Test-Path -LiteralPath $summary) -or !(Get-Content -Raw $summary | ConvertFrom-Json).Success) { throw 'Run scripts/ci.ps1 successfully before packaging.' }
$verified = (Get-Content -Raw $summary | ConvertFrom-Json).PublishedFiles
if (!$verified) { throw 'CI report has no immutable distribution inventory.' }
$output = [IO.Path]::GetFullPath((Join-Path $workspace $OutputDirectory))
New-Item -ItemType Directory -Path $output -Force | Out-Null
if (!$PackageName) { $PackageName = 'ReaSpire-candidate-' + [Guid]::NewGuid().ToString('N').Substring(0, 8) }
if ($PackageName -notmatch '^[A-Za-z0-9][A-Za-z0-9._-]*$') { throw 'PackageName must be a single filename without path separators.' }
$stage = Join-Path $output $PackageName
if ((Test-Path -LiteralPath $stage) -or (Test-Path -LiteralPath ($stage + '.zip'))) { throw 'Package output already exists; existing packages are never replaced.' }
New-Item -ItemType Directory -Path (Join-Path $stage 'game') | Out-Null
# Only files of the audited self-contained distribution. No userdata,
# checkpoints, research, source toolchain, original assembly or local evidence.
foreach ($file in $verified) {
    $source = Join-Path $workspace ('game/' + $file.Path)
    $hash = [Convert]::ToHexStringLower([Security.Cryptography.SHA256]::HashData([IO.File]::ReadAllBytes($source)))
    if ($hash -cne $file.Sha256) { throw "Distribution changed since CI: $($file.Path)" }
    $destination = Join-Path $stage ('game/' + $file.Path)
    New-Item -ItemType Directory -Path (Split-Path -Parent $destination) -Force | Out-Null
    Copy-Item -LiteralPath $source -Destination $destination
}
[IO.File]::WriteAllText((Join-Path $stage 'Play.cmd'), "@echo off`r`nstart `"`" `"%~dp0game\ReaSpire.exe`"`r`n")
Copy-Item -LiteralPath (Join-Path $workspace 'docs/release/PLAYER_GUIDE.md') -Destination $stage
Copy-Item -LiteralPath (Join-Path $workspace 'LICENSE') -Destination $stage
$sdkRoot = Split-Path -Parent (Get-Command $DotnetPath -ErrorAction Stop).Source
foreach ($notice in @('LICENSE.txt', 'ThirdPartyNotices.txt')) {
    $noticePath = Join-Path $sdkRoot $notice
    if (!(Test-Path -LiteralPath $noticePath)) { throw "Microsoft runtime notice is unavailable: $noticePath" }
    Copy-Item -LiteralPath $noticePath -Destination (Join-Path $stage ('Microsoft-' + $notice))
}
$files = @(Get-ChildItem -LiteralPath $stage -File -Recurse)
$hashes = foreach ($file in $files) {
    if ($file.Name -match '(?i)(sts2|godot|steam_api|\.pck$|run\.json|settings\.json)') { throw "Forbidden package file: $($file.Name)" }
    [pscustomobject]@{ Path = [IO.Path]::GetRelativePath($stage, $file.FullName); Sha256 = [Convert]::ToHexStringLower([Security.Cryptography.SHA256]::HashData([IO.File]::ReadAllBytes($file.FullName))) }
}
$hashes | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $stage 'checksums.json') -Encoding utf8
$archive = $stage + '.zip'
Compress-Archive -LiteralPath $stage -DestinationPath $archive
$extracted = $stage + '-extracted'
[IO.Compression.ZipFile]::ExtractToDirectory($archive, $extracted)
& (Join-Path $PSScriptRoot 'check-independence.ps1') -DistributionPath (Join-Path $extracted ((Split-Path $stage -Leaf) + '/game')) -DotnetPath $DotnetPath
if ($LASTEXITCODE -ne 0) { throw 'Extracted candidate failed independence checks.' }
Write-Output "Verified package: $archive"
