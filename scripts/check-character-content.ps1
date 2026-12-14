param([switch]$SkipSourceFileAudit, [string]$ReportPath)
$ErrorActionPreference = 'Stop'
$workspace = Split-Path -Parent $PSScriptRoot
$inventory = Get-Content -Raw -LiteralPath (Join-Path $workspace 'docs/research/character-content-inventory.json') | ConvertFrom-Json
$specifications = @(
    'docs/research/character-specs/silent.json',
    'docs/research/character-specs/defect.json',
    'docs/research/character-specs/regent-necrobinder.json',
    'docs/research/character-specs/colorless.json'
)
$specs = @{}
foreach ($file in $specifications) {
    foreach ($card in (Get-Content -Raw -LiteralPath (Join-Path $workspace $file) | ConvertFrom-Json)) { $specs[$card.sourceClass] = $card }
}
$authored = @{}
Get-ChildItem -LiteralPath (Join-Path $workspace 'standalone/Spire.Core/Content') -Filter '*.cards.json' | ForEach-Object {
    foreach ($card in (Get-Content -Raw -LiteralPath $_.FullName | ConvertFrom-Json)) { $authored[$card.id] = $card }
}
$results = foreach ($character in $inventory.Characters) {
    foreach ($source in $character.Cards) {
        $spec = $specs[$source.Class]
        if (!$spec) { throw "No reviewed card specification for $($source.Class)" }
        $card = $authored[$spec.id]
        if (!$card) { throw "No authored runtime card for $($spec.id)" }
        foreach ($property in @('energyCost', 'upgradedEnergyCost', 'starCost', 'upgradedStarCost', 'kind', 'rarity', 'target', 'multiplayerOnly')) {
            if ($card.$property -cne $spec.$property) { throw "Runtime metadata differs from reviewed source specification: $($spec.id).$property" }
        }
        foreach ($property in @('keywords', 'upgradedKeywords')) {
            if ((@($card.$property | Sort-Object) -join ',') -cne (@($spec.$property | Sort-Object) -join ',')) { throw "Runtime keywords differ: $($spec.id).$property" }
        }
        if (!$SkipSourceFileAudit) {
            $actualHash = [Convert]::ToHexStringLower([Security.Cryptography.SHA256]::HashData([IO.File]::ReadAllBytes((Join-Path $workspace $source.Source.Path))))
            if ($actualHash -cne $source.Source.Sha256) { throw "Retained research source changed: $($source.Source.Path)" }
        }
        [pscustomobject]@{ Character = $character.Character; Id = $card.id; MetadataMatches = $true; SoloAvailable = !$card.multiplayerOnly; Source = $source.Source }
    }
}
if ($results.Count -ne 364) { throw "Expected 364 declared character pool entries, got $($results.Count)" }
$report = [pscustomobject]@{
    Success = $true; Snapshot = $inventory.Snapshot; Commit = $inventory.Commit
    DeclaredPoolEntries = $results.Count; MultiplayerCatalogueOnly = @($results | Where-Object { !$_.SoloAvailable }).Count
    SourceFilesAudited = !$SkipSourceFileAudit
    Scope = 'Reviewed specification versus runtime metadata for all 364 declared entries. Retained original source hashes are checked only when SourceFilesAudited is true. This is not behavioral equivalence or multiplayer validation.'
    Cards = $results
}
if (!$ReportPath) { $ReportPath = Join-Path $workspace 'evidence/character-content-metadata.json' }
New-Item -ItemType Directory -Path (Split-Path -Parent ([IO.Path]::GetFullPath($ReportPath))) -Force | Out-Null
$report | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath $ReportPath -Encoding utf8
Write-Output "CHARACTER_CONTENT declared=$($results.Count) metadata_matches=$($results.Count) multiplayer_catalogue_only=$($report.MultiplayerCatalogueOnly)"
