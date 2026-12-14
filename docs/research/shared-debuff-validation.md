# Shared debuffs and turn lifetimes

Audited 2026-10-30 against the retained v0.111.0 / `41cef1ea` research
snapshot. The independent runtime does not reference or deploy that snapshot.
This is a source-derived behavioral audit, not an original-game execution claim.

## Source contracts

- `SleightOfFleshPower.AfterPowerAmountChanged` reacts once to a nonzero
  player-applied enemy debuff change, excluding temporary wrapper powers. Its
  Unpowered damage remains blockable. `PowerModel.GetTypeForAmount` classifies
  negative Strength changes as debuffs even when the final Strength is positive.
- `TemporaryStrengthPower.BeforeApplied` changes the underlying Strength;
  that change triggers Sleight, while the wrapper itself does not. Restoration
  uses the affected creature as applier and does not trigger the player's Sleight.
- `SeekingEdgePower.StackType` is Single. Each Seeking Edge card still forges
  7 (11 upgraded), as specified by `SeekingEdge.OnPlay`.
- `OblivionPower.BeforeCardPlayed` captures the old amount and
  `AfterCardPlayed` applies that much Doom. It does not trigger its initial
  application or use the new combined amount on reapplication. It is removed
  after the player side ends. This audit covers the solo player's applier.
- `ConquerorPower` is a Counter, doubles Sovereign Blade damage once and
  decrements after the affected enemy's side turn. Reapplication extends its
  duration, rather than multiplying its damage bonus again.

Sources live under `legacy/recovered-source/MegaCrit/sts2/Core/Models/` in
`Powers/` and `Cards/`, with `PowerModel.cs` in the parent directory. They remain
research material excluded from the source export and playable package.

## Implemented and executed checks

Central player-application helpers now notify Sleight for Poison, Weak,
Vulnerable, negative Strength, Doom and supported named debuffs across character
card handlers. Zero amounts and dead targets do not apply or notify. Enemy
duration ticks and Strength restoration are separate from player applications.
The regression cases cover thirteen representative card combinations, zero
amounts, lethal follow-up suppression and Seeking Edge reapplication.

Oblivion uses a before-play snapshot in the checkpointed card resolution;
tests cover reapplication, a later card, expiry, and save/reload while Survivor
is waiting for a discard. Conqueror is tested across two enemy turns with a
Blade attack while one duration remains. All 18 added regressions pass; the
engine suite now has 73 checks.

`evidence/fidelity-shared-debuff-red.json` records the initial failures. Its
Comet fixture initially omitted Stars, so that case's initial rejection is
fixture evidence, not a demonstrated engine failure; the corrected fixture
supplies Stars. `evidence/fidelity-power-lifetimes-red.json` records the three
valid Oblivion/Conqueror failures. Final results are in
`evidence/fidelity-core-checks.json` after the full candidate rebuild.

## Permanent-card verification

The behavioral adapter now connects Genetic Algorithm's combat copy to its
permanent deck version, hydrates stored Block, and checks both versions after
play. It also executes a real save/load before the stored-Block case. The three
existing source-derived scenarios now fully assert their declared expectations.
Defect coverage rises from 133 complete / 93 partial to 136 / 90 without changing
the source-derived expected values. Other mutable-card shapes remain partial.

## Remaining limits

This does not validate every interaction with Artifact, every applier-sensitive
power, all recursive combinations, multiplayer ownership or full campaigns.
Soot is source content for the Biiig Hug relic, which is not in the promised
independent relic catalogue; none of the included character cards generates it.
Its absence is not counted as an implemented card or a resolved coverage item.
