param([string]$DotnetPath = 'dotnet')
$ErrorActionPreference = 'Stop'
$workspace = Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $workspace
$dotnet = (Get-Command $DotnetPath -ErrorAction Stop).Source
$reportRoot = Join-Path $workspace '.verification/ci'
New-Item -ItemType Directory -Path $reportRoot -Force | Out-Null
& $dotnet build standalone/Spire.Checks -c Release --nologo -warnaserror
if ($LASTEXITCODE -ne 0) { throw 'Core/check build failed.' }
& $dotnet standalone/Spire.Checks/bin/Release/net9.0/Spire.Checks.dll --report (Join-Path $reportRoot 'core.json')
if ($LASTEXITCODE -ne 0) { throw 'Core checks failed.' }
& (Join-Path $PSScriptRoot 'check-character-content.ps1') -SkipSourceFileAudit -ReportPath (Join-Path $reportRoot 'metadata.json')
$baseline = Get-Content -Raw -LiteralPath (Join-Path $workspace 'docs/research/validation-baseline.json') | ConvertFrom-Json
$vectorCoverage = @{}
foreach ($hero in @('silent', 'defect', 'regent', 'necrobinder', 'colorless')) {
    & $dotnet standalone/Spire.Checks/bin/Release/net9.0/Spire.Checks.dll --character-vectors "docs/research/character-vectors/$hero.json" --report (Join-Path $reportRoot "$hero-vectors.json")
    if ($LASTEXITCODE -notin @(0, 3)) { throw "Behavior vector failures: $hero" }
    $vector = Get-Content -Raw -LiteralPath (Join-Path $reportRoot "$hero-vectors.json") | ConvertFrom-Json
    $minimum = $baseline.Suites.$hero
    if ($vector.Failed -ne 0 -or $vector.Passed -lt $minimum.MinimumComplete -or $vector.Partial -gt $minimum.MaximumPartial -or ($vector.Passed + $vector.Partial + $vector.Failed) -ne $minimum.Scenarios) { throw "Behavior coverage regressed: $hero" }
    $vectorCoverage[$hero] = @{ Complete = $vector.Passed; Partial = $vector.Partial; Failed = $vector.Failed }
    # Exit 3 is explicitly partial coverage, not complete fidelity acceptance.
}
& (Join-Path $PSScriptRoot 'build.ps1') -DotnetPath $dotnet
if ($LASTEXITCODE -ne 0) { throw 'Application publish failed.' }
$exe = Join-Path $workspace 'game/ReaSpire.exe'
function Invoke-AppCheck([string[]]$Arguments) {
    $process = Start-Process -FilePath $exe -ArgumentList $Arguments -WindowStyle Hidden -PassThru
    if (!$process.WaitForExit(180000)) { $process.Kill(); throw 'Application check timed out.' }
    if ($process.ExitCode -ne 0) { throw "Application check failed: $($Arguments -join ' ')" }
}
# Start-Process joins arguments; explicitly quote report paths containing spaces.
Invoke-AppCheck @('--ui-self-check', '--report', ('"' + (Join-Path $reportRoot 'ui.json') + '"'))
Invoke-AppCheck @('--render-previews', ('"' + (Join-Path $reportRoot 'renders') + '"'))
& (Join-Path $PSScriptRoot 'check-independence.ps1') -DotnetPath $dotnet
if ($LASTEXITCODE -ne 0) { throw 'Distribution isolation failed.' }
$results = @{}
foreach ($name in @('core', 'ui', 'metadata')) {
    $data = Get-Content -Raw -LiteralPath (Join-Path $reportRoot "$name.json") | ConvertFrom-Json
    if (!$data.Success) { throw "Unsuccessful report: $name" }
    $results[$name] = $true
}
$render = Get-Content -Raw -LiteralPath (Join-Path $reportRoot 'renders/render-manifest.json') | ConvertFrom-Json
if (!$render.Success) { throw 'Renderer verification failed.' }
$published = @(Get-ChildItem -LiteralPath (Join-Path $workspace 'game') -File -Recurse | Where-Object { $_.FullName -notlike ((Join-Path $workspace 'game/userdata') + '*') } | ForEach-Object {
    [pscustomobject]@{ Path = [IO.Path]::GetRelativePath((Join-Path $workspace 'game'), $_.FullName); Sha256 = [Convert]::ToHexStringLower([Security.Cryptography.SHA256]::HashData([IO.File]::ReadAllBytes($_.FullName))) }
})
[pscustomobject]@{ Success = $true; Checks = $results; VectorCoverage = $vectorCoverage; PublishedFiles = $published; RendererScenes = $render.Scenes.Count; FullFidelityValidated = $false; NativeGameplayValidated = $false } |
    ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $reportRoot 'summary.json') -Encoding utf8
Write-Output 'CI passed. Full fidelity and native gameplay acceptance remain separate gates.'
