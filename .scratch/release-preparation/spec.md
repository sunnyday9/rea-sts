# Publish the playable v0.1.0 release

Status: ready-for-agent
Progress: complete
Resolution: completed

The owner's latest instruction supersedes the earlier finished-game condition:
publish the current runnable version, including GitHub CI/CD and a release.
Balance testing and full campaigns for every character are explicitly unnecessary.
Publish only after hosted checks pass; retain the documented partial fidelity
limits. This authorization covers the push, version tag and release publication.

## Published result

Published normal release v0.1.0 from commit
`b886e894d8b69778b7b3b8a3f34c223da3695540`, preserving remote history and LICENSE.
The clean source contains 107 tracked files without original runtime/source or
player data. Main CI 41063417806 and release CI/CD 41064238147 both passed.
The release workflow published its tested Windows ZIP, checksums, guide and
validation report. All four downloaded assets match GitHub's SHA-256 digests;
the checksum file and validation report agree with the downloaded ZIP.

Release: https://github.com/sunnyday9/rea-sts/releases/tag/v0.1.0
Evidence: `evidence/release-v0.1.0.json`.
Remaining fidelity work is disclosed rather than marked complete. Real player
data and the existing local game deployment were left unchanged.

Existing remote is public and contains README.md and LICENSE. Local master has
no commits and its index includes 3,539 recovered src/sts2 paths from the prior
experiment. Never publish that index. A separate allowlisted export contains
independent code and reviewed authored data only; preserve the remote history
and license when eventually integrating an approved publication.

## Results

Prepared read-only GitHub Actions CI, candidate packaging, a source allowlist,
pinned SDK/actions, player/build/release guides and explicit readiness status.
Imported the existing remote MIT LICENSE unchanged and included Microsoft runtime
notices in candidate packages. Clean-export CI passed 46 engine checks, 27 UI
checks, 176 render fixtures, metadata comparison and isolation. Tested the
extracted ZIP and rejected a distribution changed after CI. No pushes, tags,
repository setting changes or Releases were performed. Hosted CI remains unrun.
Evidence: `evidence/release-preparation.json`. Final-release blockers remain open.

2026-10-30 continuation: current local CI passes 73 engine checks, 28 UI checks,
176 renderer fixtures and all covered assertions across 962 source-derived
scenarios (596 complete, 366 partial). Rebuilt and isolated the candidate ZIP;
native evidence covers a Necrobinder encounter/rewards/Chinese checkpoint flow,
with current-package resume checked separately after a tooltip wording update.
The real save/settings hashes are unchanged. Hosted CI, push/tag and final
Release remain unperformed because the finished-game condition is not met.
