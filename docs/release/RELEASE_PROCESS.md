# Publication and release process

On 2026-10-30 the owner authorized publishing the runnable version without
requiring balance testing or full campaigns for every character. v0.1.0 is the
first playable release. This instruction supersedes the earlier finished-game
condition. Remaining fidelity gaps stay disclosed in `docs/fidelity-remediation.md`.

## CI and release automation

Branch pushes, pull requests and manual dispatch run `.github/workflows/ci.yml`.
The same workflow is reusable by `.github/workflows/release.yml` for version tags.
It builds with warnings as errors using the SDK pinned in `global.json`, runs
engine regressions and five source-derived suites, compares card metadata, checks
bilingual UI/checkpoints, renders fixtures, and audits an isolated distribution.
Unhandled expectations remain partial; the baseline prevents coverage regression.

Packaging binds each file to the successful CI inventory, excludes userdata and
original game components, adds license notices/checksums, and tests the extracted
ZIP. CI uploads `windows-checks` and `windows-candidate`.

Pushing a `vMAJOR.MINOR.PATCH` tag runs those checks with a versioned package name.
Only after they succeed does the publish job download artifacts from that same
run. It validates reports and the tag/commit, then publishes:

- `ReaSpire-vMAJOR.MINOR.PATCH-windows-x64.zip`
- `SHA256SUMS.txt`
- `validation.json`, with source commit, run URL, checks, coverage and ZIP hash
- `PLAYER_GUIDE.md`

Only the publish job has contents-write permission. Ordinary CI is read-only.
The workflow uses GitHub's automatic token and requires no added release secret.
Existing assets are never overwritten; use a new version. No force-push or tag
replacement is part of the process.

## Preparing a version

1. Update `standalone/Directory.Build.props`, release notes under
   `docs/release/versions/`, and player documentation.
2. Run `./scripts/ci.ps1 -DotnetPath dotnet` on Windows.
3. Push source and inspect hosted CI before tagging that exact commit.
4. Create an annotated tag and push it. Wait for both release jobs.
5. Download the Release ZIP and verify its checksum and extracted behavior.

```powershell
git tag -a v0.1.0 -m "REA Spire v0.1.0"
git push origin v0.1.0
```

## Source publication boundary

The private workspace has an unrelated unborn index containing earlier recovered
source. Never commit or push that index. Use `scripts/export-public-source.ps1`
to create a new allowlisted tree, inspect it, and integrate only those files into
a fresh clone of `sunnyday9/rea-sts`. Preserve existing remote history and the MIT
LICENSE. Exports exclude original assemblies/source/art, SDK/REA tools, player
data, local evidence and Git metadata. Provenance paths in authored specifications
are references, not exported original source.

The public build intentionally skips auditing absent original research files
while checking included specifications and runtime metadata. Full fidelity,
multiplayer, balance and exhaustive native campaigns are separate future work,
not claims established by a green build or this playable release.
