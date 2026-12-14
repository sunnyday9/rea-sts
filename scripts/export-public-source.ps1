param([Parameter(Mandatory)][string]$Destination)
$ErrorActionPreference = 'Stop'
$workspace = Split-Path -Parent $PSScriptRoot
$destinationPath = [IO.Path]::GetFullPath($Destination)
if (Test-Path -LiteralPath $destinationPath) { throw 'Export destination must be new. Existing directories are never reset or overwritten.' }
$paths = @('README.md','README.zh-CN.md','LICENSE','AGENTS.md','CONTEXT.md','.gitignore','.gitattributes','global.json','Play.cmd',
 'scripts/build.ps1','scripts/build-independent.ps1','scripts/run.ps1','scripts/run-independent.ps1',
 'scripts/check-independence.ps1','scripts/check-character-content.ps1','scripts/ci.ps1','scripts/package-candidate.ps1','scripts/export-public-source.ps1','scripts/publish-release.ps1',
 'docs/standalone-mechanics-evidence.md','docs/character-expansion.md','docs/fidelity-remediation.md','docs/release-readiness.json','docs/research/character-content-inventory.json','docs/research/validation-baseline.json',
 'docs/research/shared-debuff-validation.md','docs/research/defect-phase-validation.md','docs/research/card-keyword-audit.md','docs/research/misery-behavior-validation.md')
foreach ($folder in @('standalone','.github/workflows','docs/agents','docs/adr','docs/release','docs/research/character-specs','docs/research/character-vectors')) {
    foreach ($file in Get-ChildItem -LiteralPath (Join-Path $workspace $folder) -File -Recurse) {
        $relative = [IO.Path]::GetRelativePath($workspace, $file.FullName).Replace('\','/')
        if ($relative -match '/(bin|obj)/') { continue }
        if ($file.Extension -notin @('.cs','.csproj','.props','.Config','.json','.tsv','.md','.yml','.yaml')) { throw "Unreviewed export extension: $relative" }
        $paths += $relative
    }
}
New-Item -ItemType Directory -Path $destinationPath | Out-Null
foreach ($path in $paths | Sort-Object -Unique) {
    $target = Join-Path $destinationPath $path
    New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force | Out-Null
    Copy-Item -LiteralPath (Join-Path $workspace $path) -Destination $target
}
Copy-Item -LiteralPath (Join-Path $workspace 'docs/release/SOURCE_README.md') -Destination (Join-Path $destinationPath 'README.md') -Force
[pscustomobject]@{ Destination = $destinationPath; SourceFiles = @($paths | Sort-Object -Unique).Count; OriginalSourceIncluded = $false; PlayerDataIncluded = $false; GitHistoryIncluded = $false } | ConvertTo-Json
