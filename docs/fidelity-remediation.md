# What remains unfinished

The target is the independent single-player campaign with the complete researched
solo content for the four added characters. Original assets, multiplayer and exact
original campaign/seed reproduction are not promised features. This is still a
playable implementation with partial fidelity; catalogue counts do not establish finished rules.

## Fixed during this audit

- Burn now uses Block, without incorrectly sending its damage through Osty.
- Emotion Chip runs after the hand draw and respects Gold-Plated Cables.
- Rocket Punch uses an until-played discount and preserves combat-long changes.
  Shared Status generation now triggers its discount and related power hooks.
- Flak Cannon and Scavenge no longer incorrectly exhaust themselves. Their source
  hover tips describe exhausting other cards, not a keyword on the played card.
- Séance produces a fresh base Soul even when the selected card is upgraded.
- Hang uses the researched cap and avoids overflowing its damage calculation.
- Misery excludes beneficial powers and correctly handles negative Strength and
  temporary Strength restoration, including the underlying power-change hooks.
- Lethal Hailstorm ends combat before further Orb passives can trigger.
- Random combat generation excludes all eight source-forbidden entries, while
  ordinary reward availability is preserved where applicable.
- Dodge and Roll, Glitterstream and Prolong share the delayed Block trigger;
  Barricade/Blur delay it until Block is actually cleared.
- Camp upgrade previews preserve permanent bonuses on mutable cards.
- Shared player-applied debuffs now trigger Sleight of Flesh across character
  card handlers, including Poison and temporary Strength reductions.
- Seeking Edge reapplication forges again while keeping a single power stack.
- Oblivion captures its old stacks before a card, triggers after that card
  completes, survives pending-choice checkpoints and expires after the player turn.
- Repeated Conqueror extends its duration and decrements once per enemy turn.

The targeted regressions include recorded failures before the corresponding fixes.
Primary source notes are under `docs/research/`, including `defect-phase-validation.md`,
`card-keyword-audit.md`, and `misery-behavior-validation.md`. The keyword audit covered
all 440 added Content JSON entries and their upgrade keyword mutations.

## Remaining game validation

| Suite | Fully asserted scenarios | Partially asserted scenarios |
| --- | ---: | ---: |
| Silent | 112 | 99 |
| Defect | 136 | 90 |
| Regent | 159 | 30 |
| Necrobinder | 96 | 122 |
| Colorless | 93 | 25 |
| Total | 596 | 366 |

All 962 scenarios run without failures in their covered assertions. A partial
scenario can already check immediate damage, cost or Block, while still lacking
assertions for a later hook. These counts describe verification, not 366 missing
cards. Regent, Necrobinder and Colorless now have source-derived behavioral suites
rather than dispatch-only coverage. Remaining checks include:

1. Full-turn lifetimes, delayed/autoplay ordering, recursive draws and replays,
   per-instance cost/history changes and exact selector constraints.
2. Permanent deck-version changes and remaining relic/potion combinations, along
   with applicable applier/ownership distinctions in shared effects.
3. Optional future validation: complete native campaigns for every character on the extracted candidate,
   including choices, upgrades, rewards, shops and save/resume. Earlier native
   evidence covers a limited Silent flow, not these completed campaigns.
4. Optional future validation: balance and usability evaluation beyond deterministic simple policies. An
   automated defeat without a stall is not a campaign-completion or balance pass.

Native continuation evidence now includes a five-turn Necrobinder victory over
Mossjaw, all three reward types, a return to the map and Chinese save/resume on
the preceding package. The current package also resumed that isolated checkpoint
after a starter-relic wording update. This adds encounter coverage; it does not
establish all-character full-campaign coverage. The real player save and
settings were not used or replaced by this test.

CI runs all five suites. `docs/research/validation-baseline.json` prevents scenario
counts or verified coverage from silently regressing; it does not approve partial
coverage as finished fidelity. The candidate also has 73 engine regression checks,
28 bilingual UI/checkpoint checks, 176 renderer fixtures and package-isolation checks.
See `evidence/fidelity-remediation-progress.json` for the current local results.
The latest additions are detailed in `docs/research/shared-debuff-validation.md`.

## Playable-release acceptance, 2026-10-30

The owner subsequently authorized publishing the runnable version and explicitly
removed balance testing and full campaigns as release requirements. This
supersedes the earlier finished-game condition. Partial scenarios above remain
future work and disclosed limits; publication does not relabel them as complete.

v0.1.0 must pass hosted CI, the coverage baseline and extracted-package isolation.
Only an allowlisted independent source export is integrated into existing GitHub
history. The tag workflow then publishes its own tested artifact with checksums
and a validation report. See `release/RELEASE_PROCESS.md` and
`release-readiness.json`. Native and save-preservation records remain in the
private workspace; hosted evidence is in Actions artifacts and release validation.
