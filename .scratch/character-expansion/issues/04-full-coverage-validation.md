# Verify complete researched character coverage

Status: ready-for-agent
Progress: in progress; partial fidelity coverage
Blocked by: 02-character-engine.md, 03-character-interface.md

Compare implemented content to the full pinned source inventory. Test every card
and upgrade with meaningful rule assertions, character relic/potion effects,
reward/shop exclusions, saves, bounded expeditions and native player flows.
Publish and audit only independent files. Report partial coverage honestly until
all required behavior is implemented and verified; no no-op card fallbacks.

## Comments

2026-10-30: Published metadata coverage 364/364, 46 core checks, 27 UI/checkpoint
checks, 176 render fixtures, source-derived numeric/behavior vectors, REA records,
package isolation and targeted native acceptance. Silent vectors: 86 complete,
125 partial, zero failed. Defect: 89 complete, 137 partial, zero failed. Partial
expectations include phases, choice details and mutable-card history. Regent,
Necrobinder and Colorless have dispatch and focused regression coverage, not an
equivalent exhaustive vector suite. Twelve simple character policies finish in
defeat without stalls; this is not balance approval or complete campaign/native
coverage. Exact global generation pools also differ from the original campaign.

Next: finish assertions for the retained vectors in `docs/research/character-vectors/`,
add independent source-derived Regent/Necrobinder/Colorless behavioral vectors,
and verify remaining phase/relic/choice interactions. Keep this ticket open and
retain `FullFidelityValidated: false` in the build manifest.

## 2026-10-30 fidelity remediation

Added independently source-derived Regent, Necrobinder and Colorless suites and
expanded existing assertions. Across five suites: 962 scenarios,593 fully
asserted,369 partial,zero assertion failures. Audited440 added card definitions
for canonical/upgrade keywords and explicit combat-generation exclusions.
Fixed concrete source discrepancies; see docs/fidelity-remediation.md. Engine
regressions now55. Native campaigns and the remaining phase/history/ownership
assertions stay open; no final-release approval or public push is implied.

## 2026-10-30 continuation

Added 18 public-action regressions for shared Sleight of Flesh applications,
Seeking Edge stacking, Oblivion's old-stack/expiry/checkpoint behavior and
Conqueror's stacked duration. Engine checks: 73. Hydrated Genetic Algorithm's
stored Block and permanent deck association in the vector adapter, including
save/reload: five suites now have 596 complete / 366 partial / zero failures.
See `docs/research/shared-debuff-validation.md`. Full native campaigns and the
remaining partial assertions stay open.

Native follow-up: completed Necrobinder's opening Mossjaw encounter in five
turns, claimed gold/potion/Deathbringer, switched to Chinese, resumed and checked
the saved deck. After the tooltip wording update, the current extracted package
also resumed the isolated checkpoint normally. Reports distinguish these two
immutable packages; neither is full campaign acceptance. Real userdata stayed
hash-identical. The 101-file allowlisted source export passed CI independently
with 73 core checks, 28 UI checks and 176 renderer fixtures; source hashes were
unchanged after the build. See `evidence/continuation-source-review.json`.

Owner decision: balance testing and full character campaigns are no longer
release requirements. The runnable version was published as v0.1.0 after hosted
CI/CD passed. This issue remains open for the 366 partially asserted scenarios
and future fidelity improvements; publication does not close those assertions.
