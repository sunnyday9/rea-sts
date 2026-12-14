# Defect: complete local-snapshot character research

Research date: 2026-10-29. Scope: pinned **Slay the Spire 2 v0.111.0, commit 41cef1ea**. The original cached artifact is `.tools/original/sts2.dll`, SHA256 `0861bfa1df347538d932f22d580e75420f08082792eb914e53b4882764acdbe9`, MVID `73b63ee0-6c0a-47bb-b0d1-b21f6d94222e`. The modified assembly under `legacy/copied-runtime/` is a different artifact and must not be used as original evidence.

This document records **recovered-source observations**, not a proof of equivalence to every method in that original DLL. Earlier REA member inspection hit its 64 MiB metadata representation limit; unexamined methods remain unverified. No game assembly, original artwork or recovered implementation is licensed into the standalone runtime by this research. Effects below are specifications for newly written code and tests. No external secondary summary was used.

All source citations below are relative to `F:/rea-sts/legacy/recovered-source/MegaCrit/sts2/Core/` (abbreviated **S**). A citation such as `S/Models/Cards/Zap.cs:19-33` identifies the exact local primary file and inspected lines.

## Character and inventory boundaries

- Starts with **75 HP**, **99 Gold**, **3 orb slots**. The 10-card starter deck is **4 StrikeDefect, 4 DefendDefect, Zap, Dualcast**; starter relic **CrackedCore**. Character unlocks after a run as Necrobinder. Source: `S/Models/Characters/Defect.cs:25-63`.
- `DefectCardPool.GenerateAllCards` declares **91 unique cards**. Source: `S/Models/CardPools/DefectCardPool.cs:25-121`.
- Constructor inspection of all 91 classes finds **4 Basic, 20 Common, 38 Uncommon, 27 Rare, 2 Ancient**. The Ancient entries are **BiasedCognition and Quadcast**. This is the actual local snapshot, not the STS1 roster or balance.
- Five entries explicitly say `MultiplayerOnly`: **EnergySurge, Hibernate, Ignition, ImitationLearning, OneForAll**. Thus **86 entries** are not multiplayer-exclusive; **80 Common/Uncommon/Rare entries** are not multiplayer-exclusive, before epoch filtering. Multiplayer constraints and targeted allies require a real multiplayer model to claim complete multiplayer behavior; mapping them silently to self would be a design change. Sources: these five card files cited in the complete table; `S/Models/CardPoolModel.cs:101-113`.
- `CardPoolModel.AllCards` ignores unlocks, whereas `GetUnlockedCards` filters epochs and player count. Combat generation additionally rejects Basic, Ancient and Event cards and requires `CanBeGeneratedInCombat`. Thus White Noise/Creative AI must not select Biased Cognition merely because it is a Power in the pool. Sources: `S/Models/CardPoolModel.cs:44-60,123-143`; `S/Factories/CardFactory.cs:154-161`.
- Additional direct generated dependencies outside the 91-card pool: **Fuel, Dazed, Wound, Slimed, Burn, Void**. These are catalog obligations too, not reward-eligible Defect cards.
- Character relic pool: **8 entries**, plus the upgraded starter **InfusedCore** reached through **TouchOfOrobas**. Three character potions are unlocked by Defect4Epoch. Sources below.

## Complete 91-card roster and effects

Every declared pool entry appears once below. Energy, rarity, type and target are read from each constructor; `X` overrides constructor numeric cost. Keywords shown are base keywords. Upgrades not described as changing an effect leave that effect unchanged. Damage and Block values are printed base values before combat modifiers. All source spans include variables, on-play logic, keywords and upgrade logic; secondary power semantics are specified after the table.

| Card class | Energy / type / rarity / target | Base keywords | Base behavior | Upgrade | Primary source |
| --- | --- | --- | --- | --- | --- |
| AdaptiveStrike | 2 / Attack / Rare / AnyEnemy | — | Deal 18 damage; create a clone in discard costing 0 for this combat. | Damage 23. | `S/Models/Cards/AdaptiveStrike.cs:1-38` |
| AllForOne | 2 / Attack / Rare / AnyEnemy | — | Deal 10 damage; return qualifying non-X zero-cost combat cards from discard to hand. | Damage 14. | `S/Models/Cards/AllForOne.cs:1-53` |
| BallLightning | 1 / Attack / Common / AnyEnemy | — | Deal 7 damage; channel Lightning. | Damage 10. | `S/Models/Cards/BallLightning.cs:1-42` |
| Barrage | 1 / Attack / Common / AnyEnemy | — | Deal 5 damage once per channeled orb. | Damage 7 per hit. | `S/Models/Cards/Barrage.cs:1-46` |
| BeamCell | 0 / Attack / Common / AnyEnemy | — | Deal 3 damage; apply 1 Vulnerable. | Damage 4; Vulnerable 2. | `S/Models/Cards/BeamCell.cs:1-43` |
| BiasedCognition | 1 / Power / Ancient / Self | — | Gain 5 Focus; lose 1 Focus at each subsequent owner-side turn start. | Initial Focus 6. Ancient rarity; not ordinary combat generation. | `S/Models/Cards/BiasedCognition.cs:1-38` |
| BoostAway | 0 / Skill / Common / Self | — | Gain 6 Block; generate a Dazed in discard. | Block 9. | `S/Models/Cards/BoostAway.cs:1-37` |
| BootSequence | 0 / Skill / Uncommon / Self | Innate, Exhaust | Innate, Exhaust; gain 10 Block. | Block 13. | `S/Models/Cards/BootSequence.cs:1-37` |
| Buffer | 2 / Power / Rare / Self | — | Gain 1 Buffer: prevent the next otherwise-positive HP loss, after other reductions. | Buffer 2. | `S/Models/Cards/Buffer.cs:1-30` |
| BulkUp | 2 / Power / Uncommon / Self | — | Remove 1 orb slot, discarding overflow orbs from the back without evoking; gain 2 Strength and 2 Dexterity. | Strength and Dexterity 3 each. | `S/Models/Cards/BulkUp.cs:1-47` |
| Capacitor | 1 / Power / Uncommon / Self | — | Gain 2 orb slots (global maximum 10). | Gain 3 slots. | `S/Models/Cards/Capacitor.cs:1-29` |
| Chaos | 1 / Skill / Uncommon / Self | — | Channel 1 random orb from Lightning/Frost/Dark/Plasma/Glass. | Channel 2 random orbs. | `S/Models/Cards/Chaos.cs:1-35` |
| ChargeBattery | 1 / Skill / Common / Self | — | Gain 7 Block and 1 Energy next turn. | Block 10. | `S/Models/Cards/ChargeBattery.cs:1-41` |
| Chill | 0 / Skill / Uncommon / Self | Exhaust | Exhaust; channel 1 Frost per hittable enemy. | Remove Exhaust. | `S/Models/Cards/Chill.cs:1-42` |
| Claw | 0 / Attack / Common / AnyEnemy | — | Deal 3 damage; increase every Claw in this combat by 2 damage, including this instance. | Base damage 4; increase 3. | `S/Models/Cards/Claw.cs:1-76` |
| ColdSnap | 1 / Attack / Common / AnyEnemy | — | Deal 6 damage; channel Frost. | Damage 9. | `S/Models/Cards/ColdSnap.cs:1-42` |
| Compact | 1 / Skill / Uncommon / Self | — | Gain 6 Block; transform all transformable Status cards in hand into Fuel. | Block 7; generated Fuel is upgraded. | `S/Models/Cards/Compact.cs:1-53` |
| CompileDriver | 1 / Attack / Common / AnyEnemy | — | Deal 7 damage; draw 1 per distinct orb type currently channeled. | Damage 10. | `S/Models/Cards/CompileDriver.cs:1-45` |
| ConsumingShadow | 2 / Power / Rare / Self | — | Channel 2 Dark; at owner-side turn end evoke the last orb once per power stack. | Channel 3 Dark; power stack remains 1. | `S/Models/Cards/ConsumingShadow.cs:1-47` |
| Coolant | 1 / Power / Rare / Self | — | At owner-side turn start gain 2 Block per distinct channeled orb type (unpowered Block). | Multiplier 3. | `S/Models/Cards/Coolant.cs:1-33` |
| Coolheaded | 1 / Skill / Common / Self | — | Channel Frost; draw 1. | Draw 2. | `S/Models/Cards/Coolheaded.cs:1-38` |
| CreativeAi | 3 / Power / Rare / Self | — | Before each hand draw generate a random eligible own-pool Power into hand. | Cost 2 instead of 3. | `S/Models/Cards/CreativeAi.cs:1-32` |
| Darkness | 1 / Skill / Uncommon / Self | — | Channel Dark; trigger every Dark orb passive once, including the new one. | Trigger each Dark passive twice. | `S/Models/Cards/Darkness.cs:1-39` |
| DefendDefect | 1 / Skill / Basic / Self | — | Gain 5 Block. | Block 8. | `S/Models/Cards/DefendDefect.cs:1-33` |
| Defragment | 1 / Power / Rare / Self | — | Gain 1 Focus for combat. | Focus 2. | `S/Models/Cards/Defragment.cs:1-33` |
| DoubleEnergy | 1 / Skill / Uncommon / Self | Exhaust | Exhaust; gain Energy equal to remaining Energy after paying this card. | Cost 0 instead of 1. | `S/Models/Cards/DoubleEnergy.cs:1-31` |
| Dualcast | 1 / Skill / Basic / Self | — | Evoke the front orb twice, removing it only on the final evoke. | Cost 0 instead of 1. | `S/Models/Cards/Dualcast.cs:1-36` |
| EchoForm | 3 / Power / Rare / Self | Ethereal | Ethereal; duplicate the first logical card play of each turn (one extra play; stacks extend how many first cards qualify). | Remove Ethereal. | `S/Models/Cards/EchoForm.cs:1-34` |
| EnergySurge | 1 / Skill / Uncommon / AllAllies | Exhaust | Multiplayer only; Exhaust; give each alive player teammate 2 Energy. | Energy 3. | `S/Models/Cards/EnergySurge.cs:1-44` |
| Feral | 2 / Power / Uncommon / Self | — | The first zero-Energy non-duplicate Attack each turn returns to hand instead of normal play destination; applying mid-turn counts prior zero-cost Attacks. | Cost 1 instead of 2. | `S/Models/Cards/Feral.cs:1-30` |
| FightThrough | 1 / Skill / Uncommon / Self | — | Gain 13 Block; generate 2 Wounds into discard. | Block 17. | `S/Models/Cards/FightThrough.cs:1-39` |
| FlakCannon | 2 / Attack / Rare / RandomEnemy | Exhaust | Collect all non-exhausted Status cards across combat piles, exhaust them, then deal 8 damage to random enemies once per collected Status. | Damage 11 per hit. | `S/Models/Cards/FlakCannon.cs:1-57` |
| FocusedStrike | 1 / Attack / Common / AnyEnemy | — | Deal 9 damage; gain 1 temporary Focus until owner-side turn end. | Damage 11; temporary Focus 2. | `S/Models/Cards/FocusedStrike.cs:1-45` |
| Ftl | 0 / Attack / Uncommon / AnyEnemy | — | Deal 5 damage; draw 1 if fewer than 3 own cards have finished play this turn before FTL finishes. | Damage 6; threshold 4. | `S/Models/Cards/Ftl.cs:1-59` |
| Fusion | 1 / Skill / Uncommon / Self | Exhaust | Exhaust; channel Plasma. | Remove Exhaust. | `S/Models/Cards/Fusion.cs:1-36` |
| GeneticAlgorithm | 1 / Skill / Rare / Self | Exhaust | Exhaust; gain this card instance's stored Block (initially 1), then permanently increase combat instance and deck original by 3. | Increase 4 per use; initial Block remains 1. | `S/Models/Cards/GeneticAlgorithm.cs:1-92` |
| Glacier | 2 / Skill / Uncommon / Self | — | Gain 6 Block; channel 2 Frost. | Block 9. | `S/Models/Cards/Glacier.cs:1-44` |
| Glasswork | 1 / Skill / Uncommon / Self | — | Gain 5 Block; channel Glass. | Block 8. | `S/Models/Cards/Glasswork.cs:1-41` |
| GoForTheEyes | 0 / Attack / Common / AnyEnemy | — | Deal 3 damage; if target intends an attack, apply 1 Weak. | Damage 4; Weak 2. | `S/Models/Cards/GoForTheEyes.cs:1-60` |
| GunkUp | 1 / Attack / Common / AnyEnemy | — | Deal 4 damage 3 times; generate a Slimed in discard. | Damage 5 per hit. | `S/Models/Cards/GunkUp.cs:1-46` |
| Hailstorm | 1 / Power / Uncommon / Self | — | At owner-side turn end, if at least 1 Frost orb is currently channeled, deal 6 unpowered damage to all hittable enemies (once, independent of Frost count). | Damage 8. | `S/Models/Cards/Hailstorm.cs:1-34` |
| HelixDrill | 0 / Attack / Rare / AnyEnemy | — | Deal 3 damage once per Energy spent this turn (history-derived, with own cost adjustment while in play). | Damage 5 per hit. | `S/Models/Cards/HelixDrill.cs:1-63` |
| Hibernate | 2 / Skill / Uncommon / Self | — | Multiplayer only; gain Hibernate for this turn and channel 2 Frost; Frost passive/evoke also grants other players Block. | Channel 3 Frost. | `S/Models/Cards/Hibernate.cs:1-44` |
| Hologram | 1 / Skill / Common / Self | Exhaust | Exhaust; gain 3 Block; choose 1 discard card and move it to hand. | Block 5; remove Exhaust. | `S/Models/Cards/Hologram.cs:1-41` |
| Hotfix | 0 / Skill / Common / Self | Exhaust | Exhaust; gain 2 temporary Focus until owner-side turn end. | Remove Exhaust. | `S/Models/Cards/Hotfix.cs:1-35` |
| Hyperbeam | 2 / Attack / Rare / AllEnemies | — | Deal 24 damage to all enemies; lose 3 Focus temporarily until owner-side turn end. | Damage 30; temporary Focus penalty remains 3. | `S/Models/Cards/Hyperbeam.cs:1-63` |
| IceLance | 3 / Attack / Rare / AnyEnemy | — | Deal 19 damage; channel 3 Frost. | Damage 24. | `S/Models/Cards/IceLance.cs:1-49` |
| Ignition | 1 / Skill / Uncommon / AnyAlly | Exhaust | Multiplayer only; Exhaust; channel Plasma for selected ally. | Remove Exhaust. | `S/Models/Cards/Ignition.cs:1-40` |
| ImitationLearning | 1 / Skill / Rare / AnyAlly | Exhaust | Multiplayer only; Exhaust; choose ally; automatically copy/play their next 2 qualifying Power plays for self; same-target uses stack. | Copy next 3. | `S/Models/Cards/ImitationLearning.cs:1-48` |
| Iteration | 1 / Power / Uncommon / Self | — | When the first Status is drawn each turn, draw 2 additional cards. | Additional draw 3. | `S/Models/Cards/Iteration.cs:1-30` |
| Leap | 1 / Skill / Common / Self | — | Gain 9 Block. | Block 12. | `S/Models/Cards/Leap.cs:1-31` |
| LightningRod | 1 / Skill / Common / Self | — | Gain 4 Block; gain 2 turns of Lightning Rod: channel 1 Lightning after each next Energy reset, decrementing once per turn. | Block 7; duration still 2. | `S/Models/Cards/LightningRod.cs:1-46` |
| Loop | 1 / Power / Uncommon / Self | — | At own player-turn start trigger front orb's passive once per stack. | 2 triggers per stack card. | `S/Models/Cards/Loop.cs:1-32` |
| MachineLearning | 1 / Power / Rare / Self | — | Increase normal hand draw by 1 each turn. | Add Innate. | `S/Models/Cards/MachineLearning.cs:1-30` |
| MeteorStrike | 5 / Attack / Rare / AnyEnemy | — | Deal 24 damage; channel 3 Plasma. | Damage 30. | `S/Models/Cards/MeteorStrike.cs:1-59` |
| Modded | 0 / Skill / Rare / Self | — | Gain 1 orb slot; draw 1; this card's cost increases by 1 for the rest of combat. | Draw 2. | `S/Models/Cards/Modded.cs:1-35` |
| MomentumStrike | 1 / Attack / Common / AnyEnemy | — | Deal 11 damage; this card costs 0 for the rest of combat. | Damage 15. | `S/Models/Cards/MomentumStrike.cs:1-36` |
| MultiCast | X / Skill / Rare / Self | — | X cost; evoke the front orb X times, removing it only on final evoke. | X+1 evokes. | `S/Models/Cards/MultiCast.cs:1-33` |
| Null | 2 / Attack / Uncommon / AnyEnemy | — | Deal 10 damage; apply 1 Weak; channel Dark. | Damage 13; Weak 2. | `S/Models/Cards/Null.cs:1-50` |
| OneForAll | 1 / Power / Rare / AllAllies | — | Multiplayer only; all players gain +3 powered Attack damage on non-X cards that spend 0 Energy. | Bonus 4. | `S/Models/Cards/OneForAll.cs:1-37` |
| Overclock | 0 / Skill / Uncommon / Self | — | Draw 2; generate Burn in discard. | Draw 3. | `S/Models/Cards/Overclock.cs:1-40` |
| Quadcast | 1 / Skill / Ancient / Self | — | Ancient rarity; evoke front orb 4 times, removing only on fourth. | Cost 0 instead of 1. | `S/Models/Cards/Quadcast.cs:1-42` |
| Rainbow | 2 / Skill / Rare / Self | Exhaust | Exhaust; channel Lightning, then Frost, then Dark. | Remove Exhaust. | `S/Models/Cards/Rainbow.cs:1-40` |
| Reboot | 0 / Skill / Rare / Self | Exhaust | Exhaust; move hand into draw pile, shuffle draw pile, draw 4. | Draw 6. | `S/Models/Cards/Reboot.cs:1-37` |
| Refract | 3 / Attack / Uncommon / AnyEnemy | — | Deal 10 damage twice; channel 2 Glass. | Damage 13 per hit. | `S/Models/Cards/Refract.cs:1-51` |
| RocketPunch | 2 / Attack / Uncommon / AnyEnemy | — | Deal 13 damage; draw 1. While in combat, each Status generated by this card's owner for their own combat reduces this instance's cost by 1 until played. | Damage 14; draw 2. | `S/Models/Cards/RocketPunch.cs:1-58` |
| Scavenge | 1 / Skill / Uncommon / Self | Exhaust | Choose 1 hand card to exhaust (if any), then gain 2 Energy next turn. | Next-turn Energy 3. | `S/Models/Cards/Scavenge.cs:1-43` |
| Scrape | 1 / Attack / Uncommon / AnyEnemy | — | Deal 7 damage; draw 4 and discard those drawn cards unless their modified cost is zero and they are not X-cost. | Damage 10; draw 5. | `S/Models/Cards/Scrape.cs:1-41` |
| ShadowShield | 2 / Skill / Uncommon / Self | — | Gain 11 Block; channel Dark. | Block 15. | `S/Models/Cards/ShadowShield.cs:1-41` |
| Shatter | 1 / Attack / Rare / AllEnemies | Exhaust | Exhaust; deal 7 damage to all enemies; evoke every initially channeled orb twice, removing each on its second evoke. | Damage 11. | `S/Models/Cards/Shatter.cs:1-44` |
| SignalBoost | 1 / Skill / Rare / Self | Exhaust | Exhaust; duplicate the next Power card play (one extra play); charges are consumed as qualifying plays occur. | Cost 0 instead of 1. | `S/Models/Cards/SignalBoost.cs:1-32` |
| Skim | 1 / Skill / Uncommon / Self | — | Draw 3. | Draw 4. | `S/Models/Cards/Skim.cs:1-28` |
| Smokestack | 1 / Power / Uncommon / Self | — | Whenever owner generates a Status for combat, deal 5 unpowered damage to all hittable enemies. | Damage 7. | `S/Models/Cards/Smokestack.cs:1-30` |
| Spinner | 1 / Power / Rare / Self | — | After each Energy reset channel 1 Glass per stack. | Also channel 1 Glass immediately when played. | `S/Models/Cards/Spinner.cs:1-37` |
| Storm | 1 / Power / Uncommon / Self | — | After playing a subsequent Power, channel 1 Lightning per pre-existing Storm stack; tracks amount before play to prevent self-trigger/new-stack overcount. | Channels 2 per stack card. | `S/Models/Cards/Storm.cs:1-38` |
| StrikeDefect | 1 / Attack / Basic / AnyEnemy | — | Deal 6 damage. | Damage 9. | `S/Models/Cards/StrikeDefect.cs:1-41` |
| Subroutine | 1 / Power / Uncommon / Self | — | After playing a subsequent Power, gain 1 Energy per pre-existing Subroutine stack; tracks amount before play to prevent self-trigger/new-stack overcount. | Cost 0 instead of 1. | `S/Models/Cards/Subroutine.cs:1-26` |
| Sunder | 3 / Attack / Uncommon / AnyEnemy | — | Deal 26 damage; if this attack kills target, gain 3 Energy. | Damage 34. | `S/Models/Cards/Sunder.cs:1-45` |
| Supercritical | 0 / Skill / Rare / Self | Exhaust | Exhaust; gain 4 Energy. | Energy 6. | `S/Models/Cards/Supercritical.cs:1-34` |
| SweepingBeam | 1 / Attack / Common / AllEnemies | — | Deal 6 damage to all enemies; draw 1. | Damage 9. | `S/Models/Cards/SweepingBeam.cs:1-52` |
| Synchronize | 1 / Skill / Uncommon / Self | — | Gain temporary Focus equal to number of distinct orb types until owner-side turn end. | Twice the distinct-type count. | `S/Models/Cards/Synchronize.cs:1-43` |
| Synthesis | 2 / Attack / Uncommon / AnyEnemy | — | Deal 14 damage; next Power played from hand/play costs 0; charge consumed on use. | Damage 20. | `S/Models/Cards/Synthesis.cs:1-35` |
| Tempest | X / Skill / Uncommon / Self | — | X cost; channel X Lightning orbs. | Channel X+1. No Exhaust in this snapshot. | `S/Models/Cards/Tempest.cs:1-39` |
| TeslaCoil | 0 / Attack / Uncommon / AnyEnemy | — | Deal 3 damage; trigger every channeled Lightning passive against the selected target once. | Damage 4; trigger each twice. | `S/Models/Cards/TeslaCoil.cs:1-47` |
| Thunder | 1 / Power / Uncommon / Self | — | When own Lightning is evoked, deal 8 additional unpowered damage to its surviving evoke targets. | Additional damage 11. | `S/Models/Cards/Thunder.cs:1-38` |
| TrashToTreasure | 1 / Power / Rare / Self | — | Whenever owner generates a Status for combat, channel 1 random orb per stack. | Cost 0 instead of 1. | `S/Models/Cards/TrashToTreasure.cs:1-30` |
| Turbo | 0 / Skill / Common / Self | — | Gain 2 Energy; generate a Void in discard. | Energy 3. | `S/Models/Cards/Turbo.cs:1-38` |
| Uproar | 2 / Attack / Common / AnyEnemy | — | Deal 6 damage twice; randomly autoplay an eligible Attack from draw pile (fallback permits unplayable Attacks if no normal candidate). | Damage 8 per hit. | `S/Models/Cards/Uproar.cs:1-47` |
| Voltaic | 3 / Skill / Rare / Self | Exhaust | Exhaust; channel Lightning equal to all own Lightning channels recorded in current combat history, count snapshotted before generation. | Remove Exhaust. | `S/Models/Cards/Voltaic.cs:1-54` |
| WhiteNoise | 1 / Skill / Uncommon / Self | Exhaust | Exhaust; create random eligible own-pool Power in hand, free this turn. | Cost 0 instead of 1. | `S/Models/Cards/WhiteNoise.cs:1-37` |
| Zap | 1 / Skill / Basic / Self | — | Channel Lightning. | Cost 0 instead of 1. | `S/Models/Cards/Zap.cs:1-34` |

## Orb engine: five types, exact ordering and state

| Orb | Natural passive | Evoke | State and source |
| --- | --- | --- | --- |
| Lightning | At owner turn end, 3 + Focus unpowered damage to a random hittable opponent. Explicit target can override randomness for direct passive commands. | 8 + Focus to random hittable opponent. | `S/Models/Orbs/LightningOrb.cs:23-63` |
| Frost | At owner turn end, 2 + Focus unpowered Block. | 5 + Focus unpowered Block. | Hibernate additionally grants the same Block to other players. `S/Models/Orbs/FrostOrb.cs:21-66` |
| Dark | At owner turn end, add 6 + Focus to this orb's stored evoke damage (stored damage initially 6). | Stored damage to lowest-current-HP hittable enemy. | Focus modifies future growth, not stored evoke damage retroactively. `S/Models/Orbs/DarkOrb.cs:17-54` |
| Plasma | At owner turn start, gain 1 Energy. | Gain 2 Energy. | Does not call the orb-value modifier; Focus does not affect it. `S/Models/Orbs/PlasmaOrb.cs:17-40` |
| Glass | At owner turn end, deal current base (initially 4) + Focus unpowered damage to all hittable enemies; if positive, reduce stored base by 1, floor 0. | Twice current modified passive value to all hittable enemies, without the passive base decrement. | Each orb needs its own base-value state. If current modified passive is 0, passive does not decrement it. `S/Models/Orbs/GlassOrb.cs:15-51` |

Focus permits negative values and clamps a modified orb value at zero (`S/Models/Powers/FocusPower.cs:12-20`). Lightning, Frost and Glass directly modify passive/evoke values; Dark modifies growth only; Plasma opts out. These unpowered effects do not receive ordinary Strength, Weak or Vulnerable attack modifiers (`S/Models/Powers/StrengthPower.cs:17-27`, `S/Models/Powers/WeakPower.cs:25-35`, `S/Models/Powers/VulnerablePower.cs:28-38`). Other global modifiers still need explicit evaluation.

The queue preserves insertion order; **front = first/oldest**, **back = last/newest**. Capacity is bounded at 10 when adding slots. On channeling into a full queue, evoke and remove front before enqueueing the new orb. Removing slots removes back orbs until count fits, **without evoking**. Capacity 0 rejects enqueue; a character whose *base* slot count is zero receives 1 slot on first channel if current capacity is zero; this does not automatically restore slots for a Defect who reduced its capacity to zero. Sources: `S/Entities/Orbs/OrbQueue.cs:15-77`; `S/Commands/OrbCmd.cs:23-46,68-89`.

Evoke removes the chosen orb before resolving its evoke when `dequeue=true`, then dispatches the post-evoke hook with returned targets. Repeated evocations use `dequeue=false` until the last repeat; they are repeated effects of the *same* orb, not a loop over multiple front slots. Sources: `S/Commands/OrbCmd.cs:94-150`; Dualcast/MultiCast/Quadcast/Shatter source spans in the card table.

Natural start/end orb traversal uses a **snapshot of the queue in order**, preventing a newly channeled orb from accidentally joining the current traversal. The source checks combat termination between entries. Natural passives pass through passive-count hooks; `OrbCmd.Passive` defaults to bypassing those hooks unless `countAffectedByHooks=true`. Gold Plated Cables therefore must **not** automatically double Loop, Darkness or Tesla Coil direct passive commands. Sources: `S/Entities/Orbs/OrbQueue.cs:80-101`; `S/Models/OrbModel.cs:233-280`; `S/Commands/OrbCmd.cs:155-168`.

Turn ordering anchors:

1. The player's Energy resets; `AfterEnergyReset` effects run (including Spinner, Lightning Rod, delayed Energy); `BeforeHandDraw` effects such as Creative AI run; normal draw and `AfterPlayerTurnStart` effects such as Loop and Emotion Chip follow. `S/Combat/CombatManager.cs:879-926`.
2. Side-start hooks and the natural start-orb traversal occur before normal play. Plasma natural passives run in that traversal. `S/Combat/CombatManager.cs:781-794`.
3. `BeforeSideTurnEnd` runs before player end processing; Hailstorm checks Frost presence there. Natural end-orb passives precede hand turn-end effects and Ethereal exhaust handling. `S/Combat/CombatManager.cs:1559,1598-1624`.
4. `AfterSideTurnEnd` effects run later, including Consuming Shadow and temporary Focus reversion. Relative ordering among different models sharing a hook is not fully established by the individual files. `S/Combat/CombatManager.cs:1774`; `S/Models/Powers/TemporaryFocusPower.cs:130-150`.

## Secondary powers and lifecycle obligations

These are required behaviors, not merely status labels. The card table's base/upgraded amounts feed the respective power.

| Power | Source-observed rule | Primary source |
| --- | --- | --- |
| BiasedCognitionPower | Each owner-side turn start applies negative Focus equal to amount. | `S/Models/Powers/BiasedCognitionPower.cs:15-28` |
| BufferPower | Late HP-loss modification returns zero for owner and consumes one charge after modifying; multiplayer scales charges by `2 * (players - 1) + 1`. | `S/Models/Powers/BufferPower.cs:12-37` |
| FeralPower | Return qualifying zero-Energy non-duplicate Attacks to hand for first N such plays this turn; initialize count using existing history when applied mid-turn; reset at owner turn start. | `S/Models/Powers/FeralPower.cs:24-86` |
| FocusedStrikePower / HotfixPower / SynchronizePower | Positive temporary Focus; expires after owner-side turn end. | `S/Models/Powers/FocusedStrikePower.cs:5-7`, `HotfixPower.cs:5-7`, `SynchronizePower.cs:5-7`; `TemporaryFocusPower.cs:130-150` |
| HyperbeamFocusDownPower | Negative temporary Focus; expires after owner-side turn end, restoring the amount. | `S/Models/Powers/HyperbeamFocusDownPower.cs:5-9`; `TemporaryFocusPower.cs:130-150` |
| CreativeAiPower | Before each owner's hand draw, generate amount random eligible own-pool Powers into hand at their normal current cost. | `S/Models/Powers/CreativeAiPower.cs:19-34` |
| EchoFormPower | First N logical card plays each turn get one extra play; count only first-in-series to avoid duplicates consuming new logical-card positions. | `S/Models/Powers/EchoFormPower.cs:56-67,76-93` |
| ImitationLearningPower | Instanced by chosen ally; before ally's first-in-series Power play capture a self-owned clone, then after that play consume a charge and autoplay clone. | `S/Models/Powers/ImitationLearningPower.cs:24-38,59-92` |
| IterationPower | Draw amount more cards when first Status is drawn this turn, using combat history; later Status draws do not retrigger. | `S/Models/Powers/IterationPower.cs:18-28` |
| LightningRodPower | After own Energy reset channel Lightning then decrement; choosing after reset protects overflow Frost Block/Plasma Energy from being cleared. | `S/Models/Powers/LightningRodPower.cs:24-37` |
| LoopPower | After own player-turn start, trigger front orb passive amount times if any orb exists. Direct passive calls bypass natural passive-count hooks. | `S/Models/Powers/LoopPower.cs:15-23` |
| MachineLearningPower | Add amount to owner's normal hand draw count. | `S/Models/Powers/MachineLearningPower.cs:12-19` |
| OneForAllPower | Add amount to powered Attacks whose non-X card spent 0 Energy; preview uses current modified cost. | `S/Models/Powers/OneForAllPower.cs:14-40` |
| SignalBoostPower | Add 1 to qualifying Power play count; decrement a charge after applying. Does not simply multiply once per charge. | `S/Models/Powers/SignalBoostPower.cs:15-30` |
| SmokestackPower | On owner-created combat Status generation, deal amount unpowered AOE damage. Creation by an enemy or another player does not qualify. | `S/Models/Powers/SmokestackPower.cs:17-24` |
| SpinnerPower | After own Energy reset, channel amount Glass orbs. | `S/Models/Powers/SpinnerPower.cs:24-32` |
| StormPower | Capture pre-play amount for owned Powers; after that exact card finishes, channel captured amount Lightning. New Storm stacks do not retroactively boost the triggering card. | `S/Models/Powers/StormPower.cs:14-21,39-62` |
| SubroutinePower | Same pre-play capture pattern as Storm; gain captured amount Energy after owned Power finishes. | `S/Models/Powers/SubroutinePower.cs:12-19,31-54` |
| FreePowerPower | Next eligible hand/play Power costs zero; consume charge before that Power plays. | `S/Models/Powers/FreePowerPower.cs:14-62` |
| ThunderPower | After own Lightning evoke, deal amount unpowered extra damage to surviving returned evoke targets; does not trigger on Lightning passive. | `S/Models/Powers/ThunderPower.cs:26-35` |
| TrashToTreasurePower | On owner-created combat Status generation, channel amount random orbs. | `S/Models/Powers/TrashToTreasurePower.cs:16-26` |
| ConsumingShadowPower | After owner-side turn end, evoke last orb amount times; queue mutations matter. | `S/Models/Powers/ConsumingShadowPower.cs:18-26` |
| CoolantPower | After owner-side turn start, gain unpowered Block equal to distinct current orb types times amount. | `S/Models/Powers/CoolantPower.cs:21-30` |
| HailstormPower | Before owner-side turn end, if at least 1 Frost exists, deal amount unpowered AOE damage once; no per-Frost multiplier and no on-channel trigger. | `S/Models/Powers/HailstormPower.cs:18-39` |
| HibernatePower | Frost orbs inspect it to share Block with other players; decrement at owner's next player-turn start. | `S/Models/Powers/HibernatePower.cs:12-32`; `S/Models/Orbs/FrostOrb.cs:30-66` |
| EnergyNextTurnPower | After owner's Energy reset, gain amount Energy then remove the power. | `S/Models/Powers/EnergyNextTurnPower.cs:19-25` |

## Generated cards and selection contracts

| Dependency | Observed behavior | Primary source |
| --- | --- | --- |
| Fuel | Token Skill, 0 Energy, Exhaust, gain 1 Energy; upgraded gain 2. | `S/Models/Cards/Fuel.cs:17-33` |
| Dazed | Status, Unplayable and Ethereal; cannot upgrade. | `S/Models/Cards/Dazed.cs:8-18` |
| Wound | Status, Unplayable; cannot upgrade. | `S/Models/Cards/Wound.cs:8-14` |
| Burn | Status, Unplayable; end-in-hand deal 2 unpowered Move damage to self through damage resolution; cannot upgrade. Do not replace this with unconditional HP loss without evaluating Block. | `S/Models/Cards/Burn.cs:16-35` |
| Slimed | **Playable Status**, 1 Energy, Exhaust, draw 1; cannot upgrade. A universal rule forbidding every Status would be wrong. | `S/Models/Cards/Slimed.cs:15-33` |
| Void | Status, Unplayable and Ethereal; when this exact card is drawn lose 1 Energy; cannot upgrade. | `S/Models/Cards/Void.cs:12-33` |

Hologram must select a discard card; Scavenge must select a hand card excluding itself; Compact transforms all eligible Status cards in hand rather than selecting just one. Reboot moves the entire hand to draw then shuffles, not hand-to-discard. Scrape distinguishes returned drawn cards from pre-existing hand cards. All For One must inspect current modified cost, exclude X, and return only Attack/Skill/Power cards. Sources are each card's complete cited on-play span in the roster table.

Per-instance and history state required for save/load continuity: Genetic Algorithm's stored block and run-deck link; Claw's accumulated combat bonus; Modded/MomentumStrike/AdaptiveStrike and Rocket Punch cost modifiers with correct lifetime; ordered orb queue and each Dark/Glass amount; logical play/duplicate tracking; own Energy spent per turn; Status-draw history, generation creator/owner identity and Lightning channel history. These obligations follow from the corresponding cited card/power fields and conditions, not from superficial card descriptions.

## Relics and potions

The declared Defect pool includes all eight entries below (`S/Models/RelicPools/DefectRelicPool.cs:20-34`). Upgraded starter and Ancient acquisition mappings are separate obligations, not ordinary pool drops.

| Relic | Rarity | Effect and timing | Primary source |
| --- | --- | --- | --- |
| CrackedCore | Starter | Before owner's first side turn starts, channel 1 Lightning. | `S/Models/Relics/CrackedCore.cs:19-36` |
| DataDisk | Common | On entering combat room, gain 1 Focus. | `S/Models/Relics/DataDisk.cs:15-27` |
| EmotionChip | Rare | At own player-turn start, if owner had a not-fully-blocked damage-received entry in previous player turn, trigger all current orb passives, with passive-count hooks enabled. Reset active display at combat end. | `S/Models/Relics/EmotionChip.cs:17-61` |
| GoldPlatedCables | Uncommon | Increase natural/hook-enabled passive trigger count for front orb by 1. | `S/Models/Relics/GoldPlatedCables.cs:8-23` |
| PowerCell | Rare | Before owner's first side turn, randomly move up to 2 non-X locally-zero-cost cards from draw to hand; this is a pile move rather than Draw command. | `S/Models/Relics/PowerCell.cs:17-29` |
| Metronome | Rare | On exactly the 7th own orb channel this combat, deal 30 unpowered damage to all hittable enemies; triggers once, not every seventh channel. Reset counter per combat. | `S/Models/Relics/Metronome.cs:44-47,78-106` |
| RunicCapacitor | Shop | After owner's first side turn start, add 3 orb slots. | `S/Models/Relics/RunicCapacitor.cs:14-24` |
| SymbioticVirus | Uncommon | After owner's first side turn start, channel 1 Dark. | `S/Models/Relics/SymbioticVirus.cs:19-36` |
| InfusedCore | Upgraded Starter, outside eight-entry pool | After first side turn start channel 3 Lightning; add 1 to own Lightning modified orb values (both passive and evoke). | `S/Models/Relics/InfusedCore.cs:22-27,36-59` |

TouchOfOrobas maps CrackedCore to InfusedCore and replaces the owned starter on obtain (`S/Models/Relics/TouchOfOrobas.cs:29-51,154-161`). ArchaicTooth maps Dualcast to Quadcast (`S/Models/Relics/ArchaicTooth.cs:26-47`). DustyTome selects an unlocked own-pool Ancient card excluding ArchaicTooth.TranscendenceCards, then creates and upgrades it on obtain. For the declared Defect pool that yields BiasedCognition+, while ArchaicTooth handles Quadcast. Source: `S/Models/Relics/DustyTome.cs:50-64`. Do not place either in ordinary card rewards.

DefectPotionPool delegates to Defect4Epoch.Potions; the epoch explicitly lists these three. Unlock remains gated unless epoch is revealed. Sources: `S/Models/PotionPools/DefectPotionPool.cs:16-31`; `S/Timeline/Epochs/Defect4Epoch.cs:24-38`.

| Potion | Rarity / usage / target | Effect | Primary source |
| --- | --- | --- | --- |
| FocusPotion | Common / CombatOnly / AnyPlayer | Apply 2 Focus to selected player. | `S/Models/Potions/FocusPotion.cs:17-29` |
| EssenceOfDarkness | Rare / CombatOnly / AnyPlayer | Channel Dark once per target's current orb capacity (snapshotted); ordinary overflow evokes apply. | `S/Models/Potions/EssenceOfDarkness.cs:16-36` |
| PotionOfCapacity | Uncommon / CombatOnly / AnyPlayer | Add 2 target orb slots, respecting cap 10. | `S/Models/Potions/PotionOfCapacity.cs:16-28` |

## Unlock gates

| Epoch | Card/relic unlocks | Primary source |
| --- | --- | --- |
| Defect2 | Loop, Null, ConsumingShadow | `S/Timeline/Epochs/Defect2Epoch.cs:24-37` |
| Defect3 | DataDisk, SymbioticVirus, Metronome | `S/Timeline/Epochs/Defect3Epoch.cs:24-37` |
| Defect4 | FocusPotion, EssenceOfDarkness, PotionOfCapacity | `S/Timeline/Epochs/Defect4Epoch.cs:24-38` |
| Defect5 | Barrage, FlakCannon, Smokestack | `S/Timeline/Epochs/Defect5Epoch.cs:24-37` |
| Defect6 | GoldPlatedCables, EmotionChip, PowerCell | `S/Timeline/Epochs/Defect6Epoch.cs:24-37` |
| Defect7 | Turbo, Scavenge, HelixDrill | `S/Timeline/Epochs/Defect7Epoch.cs:24-37` |

The pool applies card epoch filters in `S/Models/CardPools/DefectCardPool.cs:122-137` and relic filters in `S/Models/RelicPools/DefectRelicPool.cs:32-43`. RunicCapacitor is Shop rarity; rarity should not be flattened into a global random-relic list.

## Completeness checklist and unverified boundaries

- [x] All **91** declared Defect cards individually inspected; constructors, base/upgraded variables, play bodies and extra callbacks reflected in table.
- [x] **5** multiplayer-only, **2** Ancient, **4** Basic and **80** solo ordinary-rarity entries distinguished.
- [x] **6** directly generated token/status dependencies identified, including playable Slimed.
- [x] All five orb types, queue behavior, temporary Focus, natural/direct passive distinction and key turn hooks inspected.
- [x] All **8** declared relics, upgraded starter, **3** character potions and epoch filters inspected.
- [x] Selection, per-card mutation and combat history requirements recorded.
- [ ] Implemented and runtime-verified equivalence in standalone: this is a research document, not implementation evidence.
- [ ] Exact numeric rarity odds, every universal relic/enchantment interaction, every Ancient/event offering probability and complete unlock achievement progression are outside this pass.
- [ ] Original-assembly method equivalence remains unproved where REA coverage was partial. No claims of original art/audio, narration/dialogue or network reproduction are made.

Research machine-readable convenience file: `.verification/research-defect/inventory.json` (91 records, metadata and the same paraphrased effects). This is research material, not an application resource or source dependency.

## Bilingual specification data for implementation review

The following additional files are research outputs containing newly authored English and Simplified Chinese descriptions. They contain no original localization, engine code or art:

- `.verification/research-defect/card-specs.json`: all 91 pool cards plus Fuel and five Status dependencies, **97 records**. Both base and upgraded descriptions are complete statements; upgrades are not represented only as numeric deltas. Source costs, keywords, original targets and multiplayer restrictions are retained.
- `.verification/research-defect/relic-specs.json`: the eight pool relics plus InfusedCore, **9 records**.
- `.verification/research-defect/potion-specs.json`: all **3 records**.

Data conventions: `target` is an initial renderer-enum hint limited to Enemy/Self/AllEnemies; `targetScope` retains the original target declaration. A Self hint for AnyAlly, AllAllies or RandomEnemy is **not** authorization to implement those as self-targeting effects. `multiplayerOnly` must gate multiplayer cards until teammates are modeled. `characterId=defect` on shared generated dependencies tracks this research origin, not exclusive ownership of Wound/Burn/etc. `energyCost=99` is an implementation sentinel for Unplayable dependencies; `originalCost=-1` and `costType=Unplayable` preserve that distinction from actual X-cost cards, whose `energyCost=-1` and `costType=X`. `upgradedKeywords` is the full resulting keyword list. English names are normalized source-class labels; Chinese names and all descriptions are authored translations/paraphrases for review rather than extracted original localization.

