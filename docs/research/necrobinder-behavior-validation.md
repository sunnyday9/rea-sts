# Necrobinder behavioral validation research

Research target: retained v0.111.0 snapshot, commit `41cef1ea`. These are independent
source-derived expectations, not results captured from the standalone engine and
not proof of equivalence with the original assembly. No original code, assets or
runtime files were added to the standalone application.

## Delivered expectations

`character-vectors/necrobinder.json` contains **218 scenarios**: base and upgrade
cases for all **86 solo declared Necrobinder pool entries**, plus Soul and
Sweeping Gaze, followed by focused missing-Osty, revival, damage-recording and
Doom alternatives. Each scenario cites the retained card source file, play-body
line range and SHA256. Multiplayer-only cards are excluded from solo execution.

The fixture has a single ordinary 1000-HP enemy, no Strength, Dexterity, Weak or
Vulnerable modifiers, and a living Osty at 6/10 HP. Ordinary cards receive 20
Energy; X cards receive 3. Draw identifiers are next-to-draw first. Expected
numbers describe completion of the specified play and selections, before ending
the turn. The normal card case checks paid cost, owned-card destination and
keywords alongside the card's immediate behavioral effects. Complex later hooks
remain explicit `unverifiedHooks` expectations rather than disappearing from
coverage. Generated cards are checked separately from printed pool declarations.

## Rules deliberately distinguished

- A living Summon increases maximum HP and heals by the increase. Revival sets a
  fresh maximum equal to the Summon amount. It does not preserve the dead pet's
  old maximum. Sources: [OstyCmd.cs:35-89](../../legacy/recovered-source/MegaCrit/sts2/Core/Commands/OstyCmd.cs#L35),
  [CreatureCmd.GainMaxHp:841-853](../../legacy/recovered-source/MegaCrit/sts2/Core/Commands/CreatureCmd.cs#L841).
- Unleash adds **current** Osty HP; Protector adds **maximum** Osty HP. Fixture
  HP 6/10 makes those distinct. Sources:
  [Unleash.cs:18-50](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Unleash.cs#L18),
  [Protector.cs:20-51](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Protector.cs#L20).
- Missing Osty suppresses Fetch's damage **and** draw. Other basic Osty attacks
  similarly do no damage. High Five explicitly becomes unplayable; Sic Em still
  applies its mark despite a missing Osty. Sources:
  [Fetch.cs:32-54](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Fetch.cs#L32),
  [HighFive.cs:15-47](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/HighFive.cs#L15),
  [SicEm.cs:32-49](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/SicEm.cs#L32).
- Bone Shards gains Block and kills Osty only within the living-Osty branch.
  Sacrifice snapshots three times maximum HP before killing the pet and gaining
  Block. Sources:
  [BoneShards.cs:29-50](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/BoneShards.cs#L29),
  [Sacrifice.cs:20-46](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Sacrifice.cs#L20).
- Blight Strike's Doom uses recorded total attack damage, including blocked
  damage; Capture Spirit is unblockable/unpowered. An overkill case checks only
  HP loss and explicitly leaves power application to a dead target unresolved.
  Sources: [BlightStrike.cs:26-41](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/BlightStrike.cs#L26),
  [CaptureSpirit.cs:15-42](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/CaptureSpirit.cs#L15).
- No Escape adds five Doom for each **complete** existing ten. Times Up's attack
  uses the target's current Doom. Sources:
  [NoEscape.cs:20-49](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/NoEscape.cs#L20),
  [TimesUp.cs:18-41](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/TimesUp.cs#L18).
- End of Days executes doomed **enemies immediately** after its application;
  its command explicitly supplies HittableEnemies. This is not an immediate
  execution of player self-Doom. Source:
  [EndOfDays.cs:31-53](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/EndOfDays.cs#L31).
- Dirge captures X, issues X separate Summon commands, then creates X Souls;
  upgraded Dirge upgrades those Souls. This differs from a single combined
  Summon command for hook counts. Source:
  [Dirge.cs:29-53](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Dirge.cs#L29).
- Death's Door normally gains one Block instance and gains three instances
  after the owner's Doom application that turn. Source:
  [DeathsDoor.cs:31-54](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/DeathsDoor.cs#L31).
- Oblivion captures the amount before each played card so a newly applied
  Oblivion cannot trigger on itself. Source:
  [OblivionPower.cs:13-70](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/OblivionPower.cs#L13).

## Confirmed implementation-relevant findings

1. **Seance creates a fresh base Soul.** It calls TransformTo<Soul>, whose
   explicit replacement is returned unchanged by CardTransformation. No upgrade
   is copied from Seance or the selected card. The generic transform preserves
   pile position, not old card state. The upgraded-Seance vector therefore
   expects a base Soul. Sources:
   [Seance.cs:24-38](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Seance.cs#L24),
   [CardCmd.cs:337-355](../../legacy/recovered-source/MegaCrit/sts2/Core/Commands/CardCmd.cs#L337),
   [CardTransformation.cs:58-65](../../legacy/recovered-source/MegaCrit/sts2/Core/Entities/Cards/CardTransformation.cs#L58),
   [CardCmd.cs:410-449](../../legacy/recovered-source/MegaCrit/sts2/Core/Commands/CardCmd.cs#L410).
2. **Hang's accumulated-power cap is 999999999**, not 999999. The attack occurs
   before the power increment. Very large attack arithmetic also needs review
   because the source damage model uses decimal quantities. Source:
   [Hang.cs:22-34](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Hang.cs#L22).
3. **Eidolon cannot be randomly generated in combat.** Being a solo Rare card
   does not imply eligibility for Call of the Void or other generation pools.
   It remains obtainable through ordinary applicable card rewards. Source:
   [Eidolon.cs:13-36](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Eidolon.cs#L13).

## Explicitly incomplete verification

The vectors are test input, not a passing execution report. Adapters must hydrate
Osty current/max HP and existing enemy Doom; verify source-named power aliases
rather than silently dropping them. In particular ForbiddenGrimoirePower maps to
an implementation's removal-reward counter, FriendshipPower to its maximum
Energy modifier, and VeilpiercerPower to the next-Ethereal free-cost effect.
Those aliases belong to the checker, not to source expectations.

Later-turn source hooks, applier identity, power stacking, random insertion
positions, deep generated-card state, permanent deck-version mutation and exact
relic interactions remain explicitly uncovered wherever `unverifiedHooks` is
present. The new tests do not by themselves close multiplayer, original global
content pools, human-played campaign coverage or original IL method equivalence.
Any discrepancy must be traced back to the cited source; expectations must not
be rewritten merely to make the standalone engine pass.
