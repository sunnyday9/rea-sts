param([string]$SourceRoot, [string]$OutputPath)
$ErrorActionPreference = 'Stop'
$workspace = Split-Path -Parent $PSScriptRoot
if (!$SourceRoot) { $SourceRoot = Join-Path $workspace 'legacy/recovered-source/MegaCrit/sts2/Core/Models' }
if (!$OutputPath) { $OutputPath = Join-Path $workspace 'docs/research/character-content-inventory.json' }
$root = (Resolve-Path -LiteralPath $SourceRoot).Path
function SourceFact([string]$relative) {
    $path = Join-Path $root $relative
    $bytes = [IO.File]::ReadAllBytes($path)
    [ordered]@{ Path = 'legacy/recovered-source/MegaCrit/sts2/Core/Models/' + $relative.Replace('\','/');
        Sha256 = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes)).ToLowerInvariant() }
}
$characters = foreach ($name in 'Silent','Regent','Necrobinder','Defect') {
    $poolRelative = "CardPools/${name}CardPool.cs"
    $pool = [IO.File]::ReadAllText((Join-Path $root $poolRelative))
    $list = [regex]::Match($pool, 'return new CardModel\[(?<count>\d+)\]\s*\{(?<cards>.*?)\};', 'Singleline')
    if (!$list.Success) { throw "Cannot identify the complete $name pool" }
    $classes = @([regex]::Matches($list.Groups['cards'].Value, 'ModelDb.Card<([^>]+)>') | ForEach-Object { $_.Groups[1].Value })
    if ($classes.Count -ne [int]$list.Groups['count'].Value -or @($classes | Select-Object -Unique).Count -ne $classes.Count) {
        throw "Pool count or identity mismatch for $name"
    }
    $entries = foreach ($class in $classes) {
        $relative = "Cards/$class.cs"
        $source = [IO.File]::ReadAllText((Join-Path $root $relative))
        $constructor = [regex]::Match($source, ': base\((?<cost>[^,]+), CardType\.(?<kind>\w+), CardRarity\.(?<rarity>\w+), TargetType\.(?<target>\w+)\)')
        if (!$constructor.Success) { throw "Card constructor not inventoried: $class" }
        $keywords = @([regex]::Matches($source, 'CardKeyword\.(\w+)') | ForEach-Object { $_.Groups[1].Value } | Select-Object -Unique)
        $powers = @([regex]::Matches($source, '(?:PowerCmd.Apply|PowerVar|GetPower|HasPower)<(\w+)>') | ForEach-Object { $_.Groups[1].Value } | Select-Object -Unique)
        [ordered]@{ Class=$class; Source=(SourceFact $relative); CostExpression=$constructor.Groups['cost'].Value;
            Kind=$constructor.Groups['kind'].Value; Rarity=$constructor.Groups['rarity'].Value;
            Target=$constructor.Groups['target'].Value; MultiplayerOnly=($source -match 'IsMultiplayerOnly\s*=>\s*true');
            KeywordReferences=$keywords; PowerDependencies=$powers; Implementation='pending'; Validation='pending' }
    }
    $relicRelative = "RelicPools/${name}RelicPool.cs"
    $relicSource = [IO.File]::ReadAllText((Join-Path $root $relicRelative))
    $relics = @([regex]::Matches($relicSource, 'ModelDb.Relic<(\w+)>') | ForEach-Object {
        $class=$_.Groups[1].Value
        [ordered]@{Class=$class;Source=(SourceFact "Relics/$class.cs");Implementation='pending';Validation='pending'}
    })
    $epochRelative = "../Timeline/Epochs/${name}4Epoch.cs"
    $epoch = [IO.File]::ReadAllText((Join-Path $root $epochRelative))
    $potions = @([regex]::Matches($epoch,'ModelDb.Potion<(\w+)>') | ForEach-Object {
        $class=$_.Groups[1].Value
        [ordered]@{Class=$class;Source=(SourceFact "Potions/$class.cs");Implementation='pending';Validation='pending'}
    })
    [ordered]@{Character=$name;CharacterSource=(SourceFact "Characters/$name.cs");PoolSource=(SourceFact $poolRelative);
        DeclaredPoolCount=$entries.Count;Cards=@($entries);Relics=$relics;Potions=$potions}
}
$original = Join-Path $workspace '.tools/original/sts2.dll'
$originalSha = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([IO.File]::ReadAllBytes($original))).ToLowerInvariant()
if ($originalSha -ne '0861bfa1df347538d932f22d580e75420f08082792eb914e53b4882764acdbe9') { throw 'Original research artifact changed; revalidate the target.' }
$report = [ordered]@{Version=1;Snapshot='v0.111.0';Commit='41cef1ea';OriginalArtifactSha256=$originalSha;
    EvidenceScope='Static recovered-source inventory, not proof of independent runtime behavior. Keyword references include upgrade removals and hover tips; inspect cited code for semantics. Generated cards outside declared pools require the companion research notes.';
    CompleteImplementation=$false;Characters=@($characters)}
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName([IO.Path]::GetFullPath($OutputPath))) | Out-Null
$report | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath $OutputPath -Encoding utf8
$characters | ForEach-Object { [pscustomobject]@{Character=$_.Character;Cards=$_.DeclaredPoolCount;Relics=$_.Relics.Count;Potions=$_.Potions.Count} }
