# Defect phase and mutable-card audit

Research date: 2026-10-30. Target: retained v0.111.0 / `41cef1ea` research
snapshot. This is a source-derived audit, not original-game execution or proof
of original-assembly method equivalence. The original REA member extraction was
partial. Only this report was edited by this research task; no engine or existing
vector files were changed.

## Confirmed discrepancies to reproduce and fix

### Emotion Chip must honor Cables and runs after regular draw

Emotion Chip implements `AfterPlayerTurnStart` and uses a hook-enabled passive
activation for every orb. Gold Plated Cables adds one trigger for the front orb.
Loop uses the direct default activation and must **not** receive that extra
trigger. Regular hand draw precedes `AfterPlayerTurnStart` in the original turn
setup. Sources: [EmotionChip.cs:40-54](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Relics/EmotionChip.cs#L40),
[GoldPlatedCables.cs:10-20](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Relics/GoldPlatedCables.cs#L10),
[LoopPower.cs:15-21](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/LoopPower.cs#L15),
[OrbCmd.cs:155-169](../../legacy/recovered-source/MegaCrit/sts2/Core/Commands/OrbCmd.cs#L155),
[CombatManager.cs:920-926](../../legacy/recovered-source/MegaCrit/sts2/Core/Combat/CombatManager.cs#L920).

At audit time `BeginPlayerTurn` activated Emotion Chip before hand draw, with a
single direct `OrbPassive` per orb. It therefore omitted Cables. This is an
engine discrepancy, not an error in the existing direct-Loop expectation.

Public-action reproduction: initialize a controlled combat with 75 HP, zero
Block, one Frost orb, Cables and Emotion Chip, `loop=2`, no cards/other powers,
and an enemy whose next attack deals 5. Call `EndTurn()`. Natural Frost/Cables
grants 4 Block, the attack loses 1 HP, the next turn clears Block, Chip grants
4 Block and Loop grants 4 Block. Expected final HP 74 and Block 8. The audited
engine gives only 6 final Block. A control without Emotion Chip should end with
Block 4, proving Loop itself does not double through Cables.

Do not infer a universal relative ordering between independent post-draw hooks
from this Frost example; its numerical result is deliberately order-insensitive.

### Lethal Hailstorm must stop before orb passives

Hailstorm belongs to `BeforeSideTurnEnd`, checks whether at least one Frost orb
exists, and deals its amount once rather than once per Frost. The turn manager
checks victory immediately after that hook and before `DoTurnEnd`, whose first
operation is natural orb passives. Sources:
[HailstormPower.cs:30-39](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/HailstormPower.cs#L30),
[CombatManager.cs:1559-1563](../../legacy/recovered-source/MegaCrit/sts2/Core/Combat/CombatManager.cs#L1559),
[CombatManager.cs:1601-1607](../../legacy/recovered-source/MegaCrit/sts2/Core/Combat/CombatManager.cs#L1601).

At audit time `EndTurnCore` checked victory only after both Hailstorm and the
orb loop. Public reproduction: enemy HP 6, `hailstorm=6`, orbs Frost followed by
Glass with charge 4, zero Block. Keep a reference to the controlled battle and
call `EndTurn()`. Expected Reward screen, captured Block 0, and Glass charge
still 4. The audited engine runs the Frost and Glass passives after the lethal
Hailstorm, incorrectly granting 2 Block and reducing Glass charge to 3.

A separate multiplicity reproduction uses enemy HP 7, the same Hailstorm, two
Frost orbs and a 5-damage enemy intent. Expected continued combat, enemy HP 1,
player HP 74 from an initial 75: Hailstorm hits once, natural Frost supplies 4
Block, then one enemy damage gets through. A per-Frost Hailstorm implementation
would instead win before the attack.

### Burn is blockable unpowered damage, not direct HP loss

Burn uses damage 2 with `Unpowered | Move`, sent through the ordinary creature
damage command. The audited engine's `LoseHp(2, true)` bypasses Block.
Source: [Burn.cs:18-35](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Burn.cs#L18).

Public reproduction: 75 HP, a Burn in hand, Block 5, no orbs/powers/relics, an
enemy with a zero-damage move, and `EndTurn()`. Expected HP 75 after Burn; next
turn Block clearing makes final Block 0. With Block 1, expected HP 74. Neither
case should lose 2 HP unconditionally. Burn's damage must not be redirected to
Osty: interception requires a powered attack in
[DieForYouPower.cs:15-31](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/DieForYouPower.cs#L15).
If reusing the current `HurtPlayer` helper, first distinguish unpowered damage
from enemy attacks so its blanket Osty interception does not create a new defect.

### Rocket Punch conflates combat cost and until-played discounts

Rocket Punch reacts to every owned, player-created Status and adds an
**until-played** discount. Transfigure adds a separate combat-long cost increase.
Those scopes must survive independently. Sources:
[RocketPunch.cs:35-49](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/RocketPunch.cs#L35),
[Transfigure.cs:30-41](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Transfigure.cs#L30).

The audited engine instead lowers `CombatCost` inside `GenerateStatus` and clears
`CombatCost` when Rocket Punch plays. Public sequence: hold Transfigure, Rocket
Punch and Boost Away with enough Energy; play Transfigure and select Rocket
Punch, then Boost Away, then Rocket Punch. Expected cost progression is 3 after
Transfigure, 2 after the generated Dazed, and 3 after Rocket Punch resolves,
preserving Transfigure's increase. The audited engine resets it to printed 2.
Keep the existing independent `UntilPlayedCostDelta` field for this discount.

The hooks are also attached only to the special `GenerateStatus` helper rather
than generic owned card generation. This misses player-created Status cards
through other generation routes. Smokestack and Trash to Treasure have the same
generic event contract: [SmokestackPower.cs:17-24](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/SmokestackPower.cs#L17),
[TrashToTreasurePower.cs:16-27](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/TrashToTreasurePower.cs#L16).
Move these effects into a central generation hook with explicit creator provenance;
do not trigger them for enemy-created statuses merely added to the player's deck.

## Existing expectation-data issues and fixture gaps

- `modded-increased-cost-persists-to-next-play` declares an empty draw and
  discard pile but expects one actual card drawn. The source asks to draw one;
  it does not manufacture a card from an empty pile. Supply a real draw card or
  expect zero actual draws. Its cost expectations remain valid: current cost 1
  is paid and the next combat cost becomes 2.
  [Modded.cs:13-28](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Modded.cs#L13).
- The ordinary Genetic Algorithm vectors request `hasDeckVersion=true` and
  expect permanent-deck updates. The adapter must connect the played combat copy
  to its permanent deck card, initialize saved `IncreasedBlock`, and preserve
  that association through save/reload. A fixture that merely creates unrelated
  hand/deck copies cannot test that expectation. This is a fixture gap, not
  evidence that a missing deck association in the engine should be ignored.
  [GeneticAlgorithm.cs:22-69](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/GeneticAlgorithm.cs#L22).
- Isolated phase vectors intentionally exclude later phases. Passing their
  expected Block values to a full `EndTurn()` action is invalid: the next turn
  normally clears Block. Use the full-turn reproductions above, or retain a
  partial designation until the checker can assert the appropriate boundary.
  Do not add reflection-only production APIs just to call private phase helpers.
- The source confirms the current single-pass Hailstorm values, direct Loop
  ignoring Cables, Glass decay only after positive modified passive value, and
  repeated Dualcast evokes of the same front orb. These expectations should not
  be weakened to make a full-turn adapter pass.
  [GlassOrb.cs:27-46](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Orbs/GlassOrb.cs#L27),
  [Dualcast.cs:23-32](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Dualcast.cs#L23).

## Validation boundary

This report supplies source-derived reproductions for independent engine checks.
It does not report executed red/green regressions; the implementation task must
run those tests and retain exact failures and repairs. Original binary/engine
execution, every hook ordering, and all universal relic/enchantment interactions
remain outside this research task. No runtime code or assets were copied from
the retained source.
