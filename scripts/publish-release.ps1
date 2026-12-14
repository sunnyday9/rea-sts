param(
    [Parameter(Mandatory)][ValidatePattern('^v[0-9]+\.[0-9]+\.[0-9]+$')][string]$Version,
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$')][string]$Repository,
    [Parameter(Mandatory)][ValidatePattern('^[0-9]+$')][string]$RunId
)
$ErrorActionPreference = 'Stop'
$workspace = Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $workspace
$notes = Join-Path $workspace "docs/release/versions/$Version.md"
if (!(Test-Path -LiteralPath $notes)) { throw "Release notes are missing: $Version" }
$head = (& git rev-parse HEAD).Trim()
if ($LASTEXITCODE -ne 0) { throw 'Cannot determine the checked-out commit.' }
$tagCommit = (& git rev-list -n 1 $Version).Trim()
if ($LASTEXITCODE -ne 0 -or $tagCommit -cne $head) { throw 'The version tag must point to the checked-out commit.' }
$root = Join-Path $workspace '.verification/release'
$assets = Join-Path $root 'assets'
$checks = Join-Path $root 'checks'
New-Item -ItemType Directory -Path $assets, $checks -Force | Out-Null
& gh run download $RunId --repo $Repository --name windows-candidate --dir $assets
if ($LASTEXITCODE -ne 0) { throw 'Could not download the package from this checked run.' }
& gh run download $RunId --repo $Repository --name windows-checks --dir $checks
if ($LASTEXITCODE -ne 0) { throw 'Could not download the validation reports from this run.' }
function Read-Check([string]$Name) {
    $found = @(Get-ChildItem -LiteralPath $checks -Recurse -File -Filter $Name)
    if ($found.Count -ne 1) { throw "Expected exactly one validation report: $Name" }
    Get-Content -Raw -LiteralPath $found[0].FullName | ConvertFrom-Json
}
$summary = Read-Check 'summary.json'
$core = Read-Check 'core.json'
$ui = Read-Check 'ui.json'
$independence = Read-Check 'standalone-independence.json'
if (!$summary.Success -or !$core.Success -or !$ui.Success -or !$independence.Success) { throw 'Validation did not pass.' }
foreach ($suite in $summary.VectorCoverage.PSObject.Properties) {
    if ($suite.Value.Failed -ne 0) { throw "Behavior assertions failed: $($suite.Name)" }
}
$archive = Join-Path $assets "ReaSpire-$Version-windows-x64.zip"
if (!(Test-Path -LiteralPath $archive)) { throw 'The versioned Windows ZIP was not produced by CI.' }
function Get-Sha256([string]$Path) {
    [Convert]::ToHexStringLower([Security.Cryptography.SHA256]::HashData([IO.File]::ReadAllBytes($Path)))
}
$validation = [ordered]@{
    Version = $Version; Commit = $head
    WorkflowRun = "https://github.com/$Repository/actions/runs/$RunId"
    Package = Split-Path -Leaf $archive; PackageSha256 = Get-Sha256 $archive
    CoreChecks = $core.Tests; UiChecks = $ui.Checks; RendererFixtures = $summary.RendererScenes
    VectorCoverage = $summary.VectorCoverage; StandaloneIndependencePassed = $true
    FullFidelityValidated = $false; FullNativeCampaignsValidated = $false
    Acceptance = 'Playable independent Windows release; balance testing and full native campaigns are not release requirements, per owner instruction.'
    Limitations = @('Some source-derived scenarios remain partially asserted.', 'Multiplayer is unsupported.', 'Not an exact original-game reconstruction.')
}
$validation | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $assets 'validation.json') -Encoding utf8
Copy-Item -LiteralPath (Join-Path $workspace 'docs/release/PLAYER_GUIDE.md') -Destination $assets
$sums = @(Get-ChildItem -LiteralPath $assets -File | Sort-Object Name | ForEach-Object { (Get-Sha256 $_.FullName) + '  ' + $_.Name })
$sums | Set-Content -LiteralPath (Join-Path $assets 'SHA256SUMS.txt') -Encoding ascii
$upload = @(Get-ChildItem -LiteralPath $assets -File | ForEach-Object FullName)
# gh fails if the release exists. Published assets are never clobbered; use a new version.
& gh release create $Version @upload --repo $Repository --verify-tag --title "REA Spire $Version" --notes-file $notes --latest
if ($LASTEXITCODE -ne 0) { throw 'GitHub Release publication failed.' }
