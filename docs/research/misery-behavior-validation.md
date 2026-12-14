# Misery: signed Strength, temporary wrappers and debuff-copy semantics

Research target: retained v0.111.0 / `41cef1ea`. This document derives expectations
from the retained primary source; it is not an execution report or proof of
original assembly method equivalence. No runtime implementation was edited.

## Selection and compensation order

Misery snapshots cloned powers whose **current-amount type** is Debuff, records
their amounts, compensates copied internally applied powers for copied temporary
wrappers, then attacks only the selected target. It applies the adjusted snapshot
to every other living enemy. The snapshot happens before the attack, so killing
the selected target does not itself erase the copied data. Source:
[Misery.cs:24-67](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Misery.cs#L24).

StrengthPower normally has Buff type but permits negative amounts. PowerModel
classifies a negative counter that permits negative amounts as Debuff. Thus
negative current Strength is eligible, positive current Strength is not.
Sources: [StrengthPower.cs:8-14](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/StrengthPower.cs#L8),
[PowerModel.cs:460-471](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/PowerModel.cs#L460).

A negative temporary Strength wrapper, such as PiercingWailPower, stores a
**positive** wrapper amount. Its Type is Debuff because IsPositive is false.
Its application immediately adds the negative signed amount to Strength; at the
end of its owner's side turn it removes itself and adds that amount back.
Sources: [PiercingWailPower.cs:5-10](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/PiercingWailPower.cs#L5),
[TemporaryStrengthPower.cs:25-66](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/TemporaryStrengthPower.cs#L25),
[TemporaryStrengthPower.cs:134-155](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/TemporaryStrengthPower.cs#L134).

ITemporaryPower exposes the canonical internally applied power. Misery looks for
that power **in the already filtered snapshot** and adds the copied wrapper amount
to the copied underlying amount, if it finds one. It does not insert an otherwise
excluded positive Strength power. Sources:
[ITemporaryPower.cs:3-16](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/ITemporaryPower.cs#L3),
[Misery.cs:30-41](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Misery.cs#L30).

This compensation prevents the temporary reduction being copied twice: once in
current Strength and again through the wrapper. **Filter eligibility before
compensation. Do not re-filter an adjusted underlying amount merely because the
compensation made it positive.** The source retains the eligible cloned entry
and applies its adjusted dictionary amount.

## Exact isolated fixture expectations

The following assumes the recipient initially has Strength 0 and no temporary
Strength wrapper, no Artifact or modifying power hooks. All temporary reductions
expire at the end of the enemy side turn. The victim survives Misery's attack.

| Victim permanent component | Victim temporary reduction / restoration | Victim current Strength | Copied underlying Strength | Copied wrapper amount | Recipient immediately after Misery | Recipient after wrapper expiry |
| --- | --- | --- | --- | --- | --- | --- |
| -3 | -6 / +6 | -9 | -9 + 6 = -3 | 6 | -3 - 6 = **-9** | **-3** |
| +15 | -6 / +6 | +9 | none: original positive Strength is a Buff | 6 | **-6** | **0** |
| +3 | -6 / +6 | -3 | -3 + 6 = +3 | 6 | +3 - 6 = **-3** | **+3** |
| -3 | none | -3 | -3 | none | **-3** | **-3** |
| +9 | none | +9 | none | none | **0** | **0** |

The distinction between **permanent** and **current** Strength matters. A fixture
with `victim.Strength = -3` and pending restoration 6 represents the third row,
not the first. The first row must initialize current Strength to -9.

A compressed implementation storing only `Strength` and `restore_strength` can
reproduce these simple arithmetic cases by selecting current negative Strength
before correction, adding the copied negative-wrapper amount to the underlying
copy only when the current negative Strength was selected, then applying the
wrapper's new temporary loss to the recipient and increasing its pending restore.
That arithmetic is narrower than a generic source power-instance implementation.

## Minimal public-action tests

Controlled state setup is appropriate for the signed-power fixtures; execute
`GameSession.PlayCard` and `GameSession.EndTurn` for the actual effects, rather
than invoking an internal Misery helper. Use two living enemies with HP well above
9, zero Block and no strength-changing enemy moves during the tested turn.

1. **Permanent negative plus temporary reduction.** Set the victim's current
   Strength to -9 and pending temporary restoration to 6; recipient starts 0.
   Play base Misery targeting the victim. Assert victim loses 7 HP, recipient
   loses no HP, recipient current Strength becomes -9 and pending restoration
   becomes 6. End the turn and assert recipient Strength is -3 and its temporary
   restore entry is gone.
2. **Net positive victim excludes positive Strength.** Set victim current Strength
   +9 and restore 6; recipient starts 0. Play Misery, assert recipient -6/restore6;
   end the turn, assert 0. It must not copy victim's permanent +15 or current +9.
3. **Compensated positive underlying amount survives.** Set victim current Strength
   -3 and restore 6; recipient starts 0. Misery yields recipient -3/restore6;
   expiration yields +3. This catches re-filtering after compensation.
4. **No wrapper.** Copy victim current permanent Strength -3 and verify it remains
   -3 after the turn. A separate +9 victim should leave the recipient unchanged.
5. **Buff exclusion.** Give the victim a positive Buff such as Artifact in addition
   to its valid debuffs. Misery must not add Artifact to recipients. Assert its
   valid Weak/Vulnerable/Doom/Poison amounts still copy and stack where applicable.
6. **Snapshot before lethal damage.** Give the victim 1 HP and a debuff, leave the
   recipient alive. Misery kills the victim and still copies the snapshotted debuff
   to the recipient. Do not read live victim powers only after the attack.
7. **Existing recipient state stacks.** Repeat row one with recipient permanent
   Strength +4: immediately -5, after expiry +1. Replacing rather than adding the
   copied amount would fail this case.

Base/upgraded Misery attack damage is 7/9 and only the upgrade adds Retain;
these signed-copy calculations do not change between its variants.
Source: [Misery.cs:16-20,69-73](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Misery.cs#L16).

## End-to-end wrapper setup using public card plays

Piercing Wail's base play applies a temporary reduction of **6 to every enemy**.
Therefore it cannot be used to prepare only the victim while pretending the
recipient remained unmodified. Source:
[PiercingWail.cs:17-39](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/PiercingWail.cs#L17).

A useful end-to-end public-action sequence starts with victim permanent Strength
-3 and recipient Strength 0. Play base Piercing Wail: victim becomes -9/restore6,
recipient -6/restore6. Now play Misery on the victim: recipient becomes
**-15/restore12**. Ending the enemy side turn restores the recipient to **-3**.
For the positive case, start victim permanent +15: Wail makes victim +9/restore6;
Misery leaves the recipient **-12/restore12**, then **0** after expiry.

If permanent -3 is established through Shared Fate+, remember that it also lowers
the player's Strength by 2, changing Misery's attack damage. Keeping the permanent
component in controlled fixture setup avoids an irrelevant damage modifier in a
minimal signed-copy test. Source:
[SharedFate.cs:20-44](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/SharedFate.cs#L20).

Dark Shackles is a valid single-target wrapper setup, but its base reduction is
**9**, upgraded **15**, not 6. Source:
[DarkShackles.cs:15-43](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/DarkShackles.cs#L15).

## Applier and power-instance limits

Misery preserves each cloned power's original Applier. It finds an existing
recipient instance using that preserved Applier, not automatically the player
who played Misery. PowerCmd distinguishes ordinary powers, always-new instances,
and instances keyed per applier. Existing instances receive ModifyAmount; new
ones run BeforeApplied and the normal application/hook pipeline.
Sources: [Misery.cs:52-65](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Misery.cs#L52),
[PowerCmd.cs:112-181](../../legacy/recovered-source/MegaCrit/sts2/Core/Commands/PowerCmd.cs#L112),
[PowerCmd.cs:219-256](../../legacy/recovered-source/MegaCrit/sts2/Core/Commands/PowerCmd.cs#L219),
[PowerInstanceType.cs:3-20](../../legacy/recovered-source/MegaCrit/sts2/Core/Entities/Powers/PowerInstanceType.cs#L3).

A single dictionary value per power key and a single aggregated restore counter
cannot prove exact preservation of multiple original wrappers, per-applier
Oblivion instances, original sources, artifact interactions or applier-sensitive
Shroud/Sleight of Flesh hooks. Those remain separate fidelity limitations even
when the minimal signed-Strength fixtures pass. Do not claim complete generic
Misery equivalence from a fixed allowlist and the arithmetic table alone.
