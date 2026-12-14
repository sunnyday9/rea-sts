# Silent: researched character content

Status: research-complete for the Silent-specific local source inventory; runtime fidelity not yet established.

All source citations below are relative to F:/rea-sts/legacy/recovered-source/MegaCrit/sts2/. This is recovered research material; it must not become a runtime project reference, DLL, asset pack, or copied engine implementation. Numeric statements describe this snapshot, not a live Steam release. Tables paraphrase rules, not original localized card text. REA established original artifact identity separately; its member representation-limit failure does not verify these member values. The local copied-runtime assembly was rebuilt/modified and must not stand in for original evidence.

## Character and exact content denominator

- 70 starting HP and 99 Gold; 12-card deck: 5 StrikeSilent, 5 DefendSilent, Neutralize, Survivor; RingOfTheSnake starter relic. Source: Core/Models/Characters/Silent.cs:34-60.
- Core/Models/CardPools/SilentCardPool.cs:24-119 explicitly enumerates **91** card types: Basic 4, Common 20, Uncommon 38, Rare 27, Ancient 2. Five entries are explicitly multiplayer-only: BladeSymphony, Concoct, Fade, Flanking, Sneaky (each corresponding card declaration cited below). Thus **80** Common/Uncommon/Rare non-multiplayer entries, **4** basics, **2** Ancient entries, **5** multiplayer entries. This number is a source inventory, not a claim every entry is eligible for every reward.
- Generated **Shiv** token is outside the 91-card pool. The 91 card implementations directly refer to no other outside card type through ModelDb.Card, CreateCard or FromCard generic references. Shared colorless/status/curse and global potion/relic pools are separate cross-character coverage obligations; they are not enumerated as Silent-specific content here.
- Eight character relics from Core/Models/RelicPools/SilentRelicPool.cs:17-29; three character potions from Core/Timeline/Epochs/Silent4Epoch.cs:25-39, consumed by Core/Models/PotionPools/SilentPotionPool.cs:16-31.

## Complete card inventory

Cost column is printed base Energy, with X explicitly identified. Upgrade descriptions preserve unmentioned properties. Keywords listed in paraphrases are sourced from CanonicalKeywords or OnUpgrade. Damage/Block values are printed bases before normal combat modifiers. Source line ranges cover constructor, vars, play, upgrade and local hooks.

| Card | Cost / kind / rarity / target | Base rules | Upgrade | Source |
| --- | --- | --- | --- | --- |
| Abrasive | 3 / Power / Rare / Self | Sly. Gain 1 Dexterity and 4 Thorns. | Thorns 6; Dexterity stays 1. | Core/Models/Cards/Abrasive.cs:1-44 |
| Accelerant | 1 / Power / Uncommon / Self | Poison triggers one additional time, each trigger decrementing its stack. | Two additional triggers. | Core/Models/Cards/Accelerant.cs:1-35 |
| Accuracy | 1 / Power / Uncommon / Self | Shiv-tagged powered attacks gain 4 additive damage. | Bonus 6. | Core/Models/Cards/Accuracy.cs:1-33 |
| Acrobatics | 1 / Skill / Uncommon / Self | Draw 3, then select and discard 1. | Draw 4; still discard 1. | Core/Models/Cards/Acrobatics.cs:1-35 |
| Adrenaline | 0 / Skill / Rare / Self | Gain 1 Energy, draw 2. Exhaust. | Gain 2 Energy; draw stays 2. | Core/Models/Cards/Adrenaline.cs:1-43 |
| Afterimage | 1 / Power / Rare / Self | Gain 1 unpowered Block after each subsequent card play. | Innate; amount unchanged. | Core/Models/Cards/Afterimage.cs:1-33 |
| Anticipate | 0 / Skill / Common / Self | Gain 2 temporary Dexterity until own side turn ends. | Temporary Dexterity 4. | Core/Models/Cards/Anticipate.cs:1-33 |
| Assassinate | 0 / Attack / Rare / AnyEnemy | Innate, Exhaust. Deal 10; apply 1 Vulnerable. | Damage 13; Vulnerable 2. | Core/Models/Cards/Assassinate.cs:1-49 |
| Backflip | 1 / Skill / Common / Self | Gain 5 Block and draw 2. | Block 8; draw unchanged. | Core/Models/Cards/Backflip.cs:1-36 |
| Backstab | 0 / Attack / Uncommon / AnyEnemy | Innate, Exhaust. Deal 11. | Damage 15. | Core/Models/Cards/Backstab.cs:1-39 |
| BladeOfInk | 1 / Skill / Rare / Self | Create 2 Shivs, each enchanted Inky: apply 1 Weak on play. | Create 3; Shivs themselves remain base unless another rule upgrades them. | Core/Models/Cards/BladeOfInk.cs:1-44 |
| BladeDance | 1 / Skill / Common / Self | Create 3 Shivs. Exhaust. | Create 4; still Exhaust. | Core/Models/Cards/BladeDance.cs:1-38 |
| BladeSymphony | 2 / Skill / Uncommon / AllAllies | Multiplayer-only: create 2 Shivs for each living player returned by GetTeammatesOf. | Energy cost 2 to 1; count unchanged. | Core/Models/Cards/BladeSymphony.cs:1-50 |
| Blur | 1 / Skill / Uncommon / Self | Gain 5 Block; prevent the next own-turn Block clear (one Blur stack). | Block 8. | Core/Models/Cards/Blur.cs:1-39 |
| BouncingFlask | 2 / Skill / Uncommon / RandomEnemy | Apply 3 Poison to a random enemy, repeated 3 times with fresh targets. | Four applications of 3. | Core/Models/Cards/BouncingFlask.cs:1-77 |
| BubbleBubble | 1 / Skill / Uncommon / AnyEnemy | If the selected enemy already has Poison, apply 9 more; otherwise no Poison effect. | Apply 12, same precondition. | Core/Models/Cards/BubbleBubble.cs:1-55 |
| BulletTime | 3 / Skill / Rare / Self | Set non-X Energy costs of cards currently in hand to 0 for this turn; prevent drawing this turn. | Energy cost 3 to 2. | Core/Models/Cards/BulletTime.cs:1-33 |
| Burst | 1 / Skill / Rare / Self | The next Skill plays an additional time; consumed by qualifying Skill plays. | The next 2 Skills each play an additional time. | Core/Models/Cards/Burst.cs:1-32 |
| CalculatedGamble | 0 / Skill / Uncommon / Self | Discard entire remaining hand, draw that many, then resolve queued Sly auto-plays. Exhaust. | Adds Retain; still Exhaust in this snapshot. | Core/Models/Cards/CalculatedGamble.cs:1-30 |
| CloakAndDagger | 1 / Skill / Common / Self | Gain 6 Block and create 1 Shiv. | Create 2; Block stays 6. | Core/Models/Cards/CloakAndDagger.cs:1-43 |
| CorrosiveWave | 1 / Skill / Rare / Self | For this turn, every card drawn applies 2 Poison to every hittable enemy. | Poison 3 per draw. | Core/Models/Cards/CorrosiveWave.cs:1-35 |
| Concoct | 0 / Skill / Uncommon / AnyAlly | Multiplayer-only: an ally gets a temporary Envenom-like power, applying 3 Poison after its powered attacks cause unblocked damage; expires at opposing side turn end. | Poison 4. | Core/Models/Cards/Concoct.cs:1-37 |
| DaggerSpray | 1 / Attack / Common / AllEnemies | Deal 4 to all enemies twice. | Damage 6 per hit. | Core/Models/Cards/DaggerSpray.cs:1-50 |
| DaggerThrow | 1 / Attack / Common / AnyEnemy | Deal 9, draw 1, then select and discard 1. | Damage 12. | Core/Models/Cards/DaggerThrow.cs:1-45 |
| Dash | 2 / Attack / Uncommon / AnyEnemy | Gain 10 Block, then deal 10. | Block and damage both 13. | Core/Models/Cards/Dash.cs:1-41 |
| DeadlyPoison | 1 / Skill / Common / AnyEnemy | Apply 5 Poison to one enemy. | Poison 7. | Core/Models/Cards/DeadlyPoison.cs:1-42 |
| DefendSilent | 1 / Skill / Basic / Self | Gain 5 Block. | Block 8. | Core/Models/Cards/DefendSilent.cs:1-33 |
| Deflect | 0 / Skill / Common / Self | Gain 4 Block. | Block 7. | Core/Models/Cards/Deflect.cs:1-31 |
| DodgeAndRoll | 1 / Skill / Common / Self | Gain 4 Block and apply BlockNextTurn equal to the actual Block gained. | Printed Block 6; next-turn amount follows actual gain. | Core/Models/Cards/DodgeAndRoll.cs:1-33 |
| EchoingSlash | 1 / Attack / Uncommon / AllEnemies | Deal 10 to every hittable enemy; every kill adds another whole-area hit, recursively until no queued hits remain. | Damage 13 per hit. | Core/Models/Cards/EchoingSlash.cs:1-40 |
| Envenom | 2 / Power / Rare / Self | For the combat, powered attacks causing positive unblocked damage apply 1 Poison per qualifying damage result. | Poison 2. | Core/Models/Cards/Envenom.cs:1-33 |
| EscapePlan | 0 / Skill / Uncommon / Self | Draw 1; if the drawn card is a Skill, gain 3 Block. | Conditional Block 5. | Core/Models/Cards/EscapePlan.cs:1-36 |
| Expertise | 1 / Skill / Uncommon / Self | Draw 2 and give those drawn cards Retain for this turn. | Draw 3; not STS1 draw-to-hand-size behavior. | Core/Models/Cards/Expertise.cs:1-31 |
| Expose | 0 / Skill / Uncommon / AnyEnemy | Remove all target Block, remove Artifact, then apply 2 Vulnerable. Exhaust. | Vulnerable 3. | Core/Models/Cards/Expose.cs:1-51 |
| Fade | 0 / Skill / Uncommon / AnyAlly | Multiplayer-only, Retain: give an ally 6 temporary Dexterity. | Temporary Dexterity 9. | Core/Models/Cards/Fade.cs:1-38 |
| FanOfKnives | 2 / Power / Rare / Self | Create 4 Shivs and make Shiv targeting all-enemies for this combat. | Create 5; targeting change unchanged. | Core/Models/Cards/FanOfKnives.cs:1-50 |
| Finisher | 1 / Attack / Uncommon / AnyEnemy | Deal 6 once per own Attack play already finished this turn; this card is not counted before it finishes. | Damage 8 per hit. | Core/Models/Cards/Finisher.cs:1-48 |
| Flanking | 2 / Skill / Rare / AnyEnemy | Multiplayer-only: apply a 2x powered-attack damage multiplier to the enemy for dealers other than the applier; expires when target side turn ends. | Energy cost 2 to 1. | Core/Models/Cards/Flanking.cs:1-30 |
| Flechettes | 1 / Attack / Uncommon / AnyEnemy | Deal 5 once per Skill remaining in hand. | Damage 7 per hit. | Core/Models/Cards/Flechettes.cs:1-44 |
| FlickFlack | 1 / Attack / Common / AllEnemies | Sly. Deal 7 to every enemy. | Damage 9. | Core/Models/Cards/FlickFlack.cs:1-34 |
| Sidestep | 0 / Skill / Uncommon / Self | Gain 1 additional Energy next turn. | Next-turn Energy 2. | Core/Models/Cards/Sidestep.cs:1-32 |
| Footwork | 1 / Power / Uncommon / Self | Gain 2 Dexterity. | Dexterity 3. | Core/Models/Cards/Footwork.cs:1-33 |
| GrandFinale | 0 / Attack / Rare / AllEnemies | Playable only if draw pile is empty; deal 60 to every enemy. | Damage 75. | Core/Models/Cards/GrandFinale.cs:1-45 |
| HandTrick | 1 / Skill / Uncommon / Self | Gain 7 Block, select a non-Sly Skill in hand, and grant it Sly for this turn. | Block 10; selection still one Skill. | Core/Models/Cards/HandTrick.cs:1-41 |
| Haze | 2 / Skill / Uncommon / AllEnemies | Apply 4 Poison and 1 Weak to every enemy. | Poison 6; Weak 2. | Core/Models/Cards/Haze.cs:1-65 |
| HiddenDaggers | 0 / Skill / Uncommon / Self | Select/discard 2 cards, then create 2 Shivs. | Created Shivs are upgraded; discard/count unchanged. | Core/Models/Cards/HiddenDaggers.cs:1-42 |
| InfiniteBlades | 1 / Power / Uncommon / Self | Create 1 Shiv before each hand draw. | Adds Innate; one Shiv remains. | Core/Models/Cards/InfiniteBlades.cs:1-30 |
| KnifeTrap | 2 / Skill / Rare / AnyEnemy | Auto-play every Shiv-tagged card currently in exhaust against the selected enemy; Shivs exhaust again according to their own rule. | Upgrade those Shivs before replaying them. | Core/Models/Cards/KnifeTrap.cs:1-48 |
| LeadingStrike | 1 / Attack / Common / AnyEnemy | Deal 3 and create 2 Shivs. | Damage 6; still 2 Shivs. | Core/Models/Cards/LeadingStrike.cs:1-49 |
| LegSweep | 2 / Skill / Uncommon / AnyEnemy | Gain 11 Block and apply 2 Weak. | Block 14; Weak 3. | Core/Models/Cards/LegSweep.cs:1-44 |
| Malaise | X / Skill / Rare / AnyEnemy | X Energy. Apply -X Strength and X Weak to selected enemy. Exhaust. | Use X+1 for both debuffs. | Core/Models/Cards/Malaise.cs:1-43 |
| MasterPlanner | 2 / Power / Rare / Self | For the combat, own Skill cards gain Sly after they finish playing. | Energy cost 2 to 1. | Core/Models/Cards/MasterPlanner.cs:1-30 |
| MementoMori | 1 / Attack / Uncommon / AnyEnemy | Deal 9 plus 4 per own active-discard history entry this turn. | Base 11 plus 5 per discard. | Core/Models/Cards/MementoMori.cs:1-43 |
| Mirage | 1 / Skill / Uncommon / Self | Gain Block equal to total Poison stacks on living enemies. Exhaust. | Removes Exhaust; amount formula unchanged. | Core/Models/Cards/Mirage.cs:1-44 |
| Murder | 3 / Attack / Rare / AnyEnemy | Deal 1 plus the number of own cards drawn during this combat. | Energy cost 3 to 2; damage formula unchanged. | Core/Models/Cards/Murder.cs:1-42 |
| Neutralize | 0 / Attack / Basic / AnyEnemy | Deal 3 and apply 1 Weak. | Damage 4; Weak 2. | Core/Models/Cards/Neutralize.cs:1-54 |
| Nightmare | 3 / Skill / Rare / Self | Select a card in hand; add 3 clones at next pre-hand-draw phase. Exhaust. Selected clone clears affliction. | Energy cost 3 to 2. | Core/Models/Cards/Nightmare.cs:1-54 |
| NoxiousFumes | 1 / Power / Uncommon / Self | At own side turn start, apply 2 Poison to all enemies. | Poison 3 per turn. | Core/Models/Cards/NoxiousFumes.cs:1-35 |
| Outbreak | 3 / Skill / Rare / AllEnemies | Apply 9 Poison to all enemies, then manually trigger each target's Poison (including Accelerant repeats). | Apply 12 before triggering. | Core/Models/Cards/Outbreak.cs:1-50 |
| PhantomBlades | 1 / Power / Uncommon / Self | Give all existing/new Shivs Retain; first own Shiv play each turn gains +9 additive damage. | First-Shiv bonus +12. | Core/Models/Cards/PhantomBlades.cs:1-39 |
| PiercingWail | 1 / Skill / Common / AllEnemies | Apply 6 temporary Strength loss to all enemies. Exhaust; temporary Strength restores at each affected owner's side-turn end. | Strength loss 8. | Core/Models/Cards/PiercingWail.cs:1-41 |
| Pinpoint | 3 / Attack / Uncommon / AnyEnemy | Deal 15; cost is reduced by 1 this turn per own Skill played, including Skills before this card entered combat (except clones' entry adjustment). | Damage 19; cost reductions unchanged. | Core/Models/Cards/Pinpoint.cs:1-70 |
| PoisonedStab | 1 / Attack / Common / AnyEnemy | Deal 6 and apply 3 Poison. | Damage 8; Poison 4. | Core/Models/Cards/PoisonedStab.cs:1-43 |
| Pounce | 2 / Attack / Uncommon / AnyEnemy | Deal 14; make the next qualifying Skill free. | Damage 20. | Core/Models/Cards/Pounce.cs:1-35 |
| PreciseCut | 0 / Attack / Uncommon / AnyEnemy | Deal 13 minus 2 per other card in hand. | Base 16 minus 2 per other card. | Core/Models/Cards/PreciseCut.cs:1-48 |
| Predator | 2 / Attack / Common / AnyEnemy | Deal 15; draw 2 extra cards next turn. | Damage 20. | Core/Models/Cards/Predator.cs:1-35 |
| Prepared | 0 / Skill / Common / Self | Draw 1, then select/discard 1. | Draw and discard 2. | Core/Models/Cards/Prepared.cs:1-31 |
| Reflex | 3 / Skill / Uncommon / Self | Sly. Draw 2; manually playable for 3 Energy in this snapshot. | Draw 3; cost stays 3. | Core/Models/Cards/Reflex.cs:1-31 |
| Ricochet | 2 / Attack / Common / RandomEnemy | Sly. Deal 3 to random enemies 4 times. | Five hits of 3. | Core/Models/Cards/Ricochet.cs:1-38 |
| SerpentForm | 3 / Power / Rare / Self | After each subsequent own card play, deal 4 unpowered damage to a random enemy. | Unpowered damage 6. | Core/Models/Cards/SerpentForm.cs:1-30 |
| ShadowStep | 1 / Skill / Rare / Self | Discard entire remaining hand; gain one DoubleDamage stack at next own side-turn start. | Energy cost 1 to 0. Canonical CardsVar(3) is unused by OnPlay; it does NOT draw 3 here. | Core/Models/Cards/ShadowStep.cs:1-30 |
| Shadowmeld | 1 / Skill / Rare / Self | For this turn, multiply own Block gains by 2 (stacking uses 2^power amount). | Energy cost 1 to 0. | Core/Models/Cards/Shadowmeld.cs:1-35 |
| Skewer | X / Attack / Uncommon / AnyEnemy | X Energy. Deal 8 to chosen enemy X times. | Damage 11 per hit. | Core/Models/Cards/Skewer.cs:1-38 |
| Slice | 0 / Attack / Common / AnyEnemy | Deal 6. | Damage 9. | Core/Models/Cards/Slice.cs:1-45 |
| Snakebite | 2 / Skill / Common / AnyEnemy | Retain. Apply 7 Poison. | Poison 10. | Core/Models/Cards/Snakebite.cs:1-38 |
| Sneaky | 2 / Power / Rare / Self | Multiplayer-only, Sly: gain 1 unpowered Block after an Attack is played by another card owner. | Block 2. | Core/Models/Cards/Sneaky.cs:1-37 |
| Speedster | 2 / Power / Uncommon / Self | When own cards are drawn outside the regular hand draw during own side, deal 2 unpowered damage to all enemies. | Adds Innate; damage stays 2. | Core/Models/Cards/Speedster.cs:1-29 |
| StormOfSteel | 1 / Skill / Rare / Self | Discard remaining hand, then create that many Shivs. | Created Shivs upgraded. | Core/Models/Cards/StormOfSteel.cs:1-36 |
| Strangle | 1 / Attack / Uncommon / AnyEnemy | Deal 8; subsequent own card plays deal 2 unblockable unpowered damage to this enemy until its side turn ends. Does not trigger on itself. | Attack 10; subsequent damage 3. | Core/Models/Cards/Strangle.cs:1-40 |
| StrikeSilent | 1 / Attack / Basic / AnyEnemy | Deal 6. | Damage 9. | Core/Models/Cards/StrikeSilent.cs:1-41 |
| SuckerPunch | 1 / Attack / Common / AnyEnemy | Deal 8 and apply 1 Weak. | Damage 10; Weak 2. | Core/Models/Cards/SuckerPunch.cs:1-43 |
| Suppress | 0 / Attack / Ancient / AnyEnemy | Ancient, Innate. Deal 11 and apply 3 Weak. | Damage 17; Weak 5. | Core/Models/Cards/Suppress.cs:1-56 |
| Survivor | 1 / Skill / Basic / Self | Gain 8 Block, select/discard 1. | Block 11. | Core/Models/Cards/Survivor.cs:1-38 |
| Tactician | 3 / Skill / Uncommon / Self | Sly. Gain 1 Energy; manually costs 3 Energy in this snapshot. | Gain 2 Energy; cost stays 3. | Core/Models/Cards/Tactician.cs:1-33 |
| TheHunt | 1 / Attack / Rare / AnyEnemy | Deal 10. If a valid Fatal kill occurs, add an extra separate three-choice card reward. Exhaust; cannot be generated in combat. | Damage 15. | Core/Models/Cards/TheHunt.cs:1-57 |
| ToolsOfTheTrade | 1 / Power / Rare / Self | Each hand draw gets one extra card, then at player-turn start select/discard 1. | Energy cost 1 to 0. | Core/Models/Cards/ToolsOfTheTrade.cs:1-26 |
| Tracking | 2 / Power / Rare / Self | Powered attacks from owner or its pets deal 50% more to Weak targets. | Energy cost 2 to 1. | Core/Models/Cards/Tracking.cs:1-30 |
| Untouchable | 2 / Skill / Common / Self | Sly. Gain 6 Block. | Block 9. | Core/Models/Cards/Untouchable.cs:1-33 |
| UpMySleeve | 2 / Skill / Uncommon / Self | Create 3 Shivs; this card costs 1 less for the rest of combat after each play. | Create 4; combat cost reduction unchanged. | Core/Models/Cards/UpMySleeve.cs:1-53 |
| WellLaidPlans | 2 / Power / Rare / Self | Prevent hand flush for the rest of combat (retain entire hand, not STS1 choose-1/2 behavior). | Energy cost 2 to 1. | Core/Models/Cards/WellLaidPlans.cs:1-26 |
| WraithForm | 3 / Power / Ancient / Self | Ancient. Gain 2 Intangible; lose 1 Dexterity at each own side-turn start for rest of combat. | Intangible 3; Dexterity loss unchanged. | Core/Models/Cards/WraithForm.cs:1-42 |

## Generated token and enchantment

- **Shiv**: 0 Energy, Attack, Token rarity, 4 damage upgraded to 6, Exhaust; tagged Shiv. Normally enemy-targeted; FanOfKnivesPower makes it all-enemy. Generated copies go to hand through normal generated-card placement; token generation is not a normal reward. Sources: Core/Models/Cards/Shiv.cs:23-54,58-80,83-104.
- **Inky**: applies 1 Weak when its enchanted card is played, to selected target or all hittable enemies when all-enemy targeting; BladeOfInk applies one enchantment to each generated Shiv. Sources: Core/Models/Enchantments/Inky.cs:19-35 and Core/Models/Cards/BladeOfInk.cs:25-42.
- Accuracy, PhantomBlades, HelicalDart and KnifeTrap test the **Shiv tag**, not a display name or generated-card ID. Preserve upgrade, enchantment and combat modification state when cloning or replaying cards.

## Eight Silent-specific relics

| Relic | Rarity | Researched effect | Source |
| --- | --- | --- | --- |
| RingOfTheSnake | Starter | Add 2 to regular hand draw on first own combat turn only. | Core/Models/Relics/RingOfTheSnake.cs:8-24 |
| HelicalDart | Rare | After playing a Shiv-tagged card, gain 1 temporary Dexterity until own side turn ends; stacks through HelicalDartPower. | Core/Models/Relics/HelicalDart.cs:17-28; Core/Models/Powers/HelicalDartPower.cs:5-7; Core/Models/Powers/TemporaryDexterityPower.cs:129-152 |
| NinjaScroll | Shop | Before first hand draw, add 3 Shivs. They take hand space before regular draw. | Core/Models/Relics/NinjaScroll.cs:17-28 |
| PaperKrane | Rare | Weak powered attacks aimed at owner use multiplier reduced by 0.15: base 0.75 becomes 0.60. The Weak power explicitly consults target's relic; this method need not be an override. | Core/Models/Relics/PaperKrane.cs:12-26; Core/Models/Powers/WeakPower.cs:23-46 |
| SneckoSkull | Common | Owner-applied Poison gets +1 additive stack per application; not per subsequent tick. | Core/Models/Relics/SneckoSkull.cs:17-29 |
| Tingsha | Uncommon | Each active discard by owner during own side causes 3 unpowered damage to a random hittable enemy. | Core/Models/Relics/Tingsha.cs:14-27 |
| ToughBandages | Rare | Each active discard by owner during own side grants 3 unpowered Block. | Core/Models/Relics/ToughBandages.cs:14-25 |
| TwistedFunnel | Uncommon | At first own side-turn start, apply 4 Poison to every hittable enemy. | Core/Models/Relics/TwistedFunnel.cs:20-40 |

These 8 entries are only the character pool. Shared relics such as ArchaicTooth remain relevant. ArchaicTooth specifically maps Neutralize to Suppress (Core/Models/Relics/ArchaicTooth.cs:26-47). Its full acquisition and replacement process should be covered in the global Ancient/relic work, not silently treated as an ordinary Silent card reward.

## Three Silent-specific potions

All are CombatOnly. The AnyPlayer target on two potions must not be silently flattened if multiplayer is part of the complete target.

| Potion | Rarity / target | Effect | Source |
| --- | --- | --- | --- |
| PoisonPotion | Common / AnyEnemy | Apply 6 Poison to selected living valid enemy. | Core/Models/Potions/PoisonPotion.cs:21-40 |
| GhostInAJar | Rare / AnyPlayer | Apply 1 Intangible to selected valid player. | Core/Models/Potions/GhostInAJar.cs:16-29 |
| CunningPotion | Uncommon / AnyPlayer | Create 3 Shivs in selected player's hand and upgrade them. | Core/Models/Potions/CunningPotion.cs:17-33 |

## Cross-card engine semantics and timing

1. **Sly is auto-play on active discard.** The queue collects Sly cards while moving each discarded card and firing discard history/hooks; optional draw occurs next; queued Sly cards auto-play last, in queue order. Auto-play spends zero Energy/stars and chooses a random valid enemy if no target was supplied. Sources: Core/Commands/CardCmd.cs:172-204,51-130. Do not implement Reflex/Tactician using STS1's unplayable-only behavior: here they are 3-cost playable Sly Skills.
2. **End-turn flush is not active discard.** Flush moves unretained hand cards directly with CardPileCmd.Add, then calls AfterFlush. It does not call CardCmd.Discard/DiscardAndDraw. Sly, Tingsha, ToughBandages and active-discard history must not fire on ordinary hand flush. Source: Core/Combat/CombatManager.cs:1791-1813.
3. **Retain and no-flush are different state.** A card's temporary/permanent retain can keep it through cleanup. WellLaidPlansPower returns false from ShouldFlush for owner, retaining the whole hand. PhantomBlades permanently adds Retain to existing/new Shivs in the combat. Sources: Core/Models/CardModel.cs:591-613; Core/Models/Powers/WellLaidPlansPower.cs:6-18; Core/Models/Powers/PhantomBladesPower.cs:28-48.
4. **Poison** is unpowered and unblockable. At affected creature side-turn start, trigger once plus sum of living opponents' Accelerant amounts, capped by current Poison. Each iteration deals current stacks then decrements if still alive. Thus 5 Poison plus Accelerant 1 deals 5 then 4 and leaves 3. Outbreak calls this same Trigger manually after application. Sources: Core/Models/Powers/PoisonPower.cs:25-80; Core/Models/Cards/Outbreak.cs:27-48.
5. **Afterimage/SerpentForm/Strangle capture amount before play, resolve after play.** They must not apply their new stacks retroactively to the card that created them. Data dictionaries key the card and old power amount. Sources: Core/Models/Powers/AfterimagePower.cs:14-49; SerpentFormPower.cs:17-24,71-91; StranglePower.cs:16-22,36-63, all within Core/Models/Powers/.
6. **Powered attacks, unpowered damage and unblockable damage differ.** Strength, Weak, Vulnerable and attack-only modifiers must not automatically alter SerpentForm/Speedster/Tingsha unpowered damage, Poison or Strangle unblockable damage. Envenom requires positive unblocked damage from a powered attack. Thorns triggers before each powered attack hit even if blocked. Sources: Core/Models/Powers/EnvenomPower.cs:21-27; ThornsPower.cs:17-25; PoisonPower.cs:71; StranglePower.cs:50-56.
7. **Temporary Dexterity** first adds real Dexterity and later subtracts its tracked delta when the affected owner's side turn ends, preserving unrelated Dexterity changes. Anticipate, Fade and HelicalDart use this class. Temporary Strength with negative sign similarly underlies PiercingWail. Sources: Core/Models/Powers/TemporaryDexterityPower.cs:129-152; AnticipatePower.cs:5-7; FadePower.cs:5-7; HelicalDartPower.cs:5-7; PiercingWailPower.cs:5-9.
8. **Intangible** caps each positive damage/HP-loss event at 1 and decrements at enemy side-turn end. WraithForm's permanent debuff subtracts 1 Dexterity at each own side-turn start, independently of the Intangible duration. Sources: Core/Models/Powers/IntangiblePower.cs:19-34,47-71; WraithFormPower.cs:21-28.
9. **Skill replay and free Skill state** differ. Burst adds one play to each qualifying next Skill and consumes a Burst stack, expiring at own side-turn end. FreeSkillPower reduces a Skill in hand/play to zero and consumes one stack before the play. MasterPlanner applies Sly only after own Skill resolves. Sources: Core/Models/Powers/BurstPower.cs:20-44; FreeSkillPower.cs:14-61; MasterPlannerPower.cs:15-27.
10. **Turn draw vs additional draws** differ. Speedster triggers only extra draws during owner's active side (not ordinary beginning-turn draw). CorrosiveWave triggers on all own draws while active and is removed at own side-turn end. ToolsOfTheTrade changes normal hand draw and separately requests discards at player-turn start. Sources: Core/Models/Powers/SpeedsterPower.cs:15-22; CorrosiveWavePower.cs:26-49; ToolsOfTheTradePower.cs:18-34.
11. **Next-turn queues**: Sidestep Energy is granted after energy reset; Predator extra draw waits for a subsequent turn via AmountOnTurnStart, and Nightmare inserts selected cloned cards before normal hand draw. DodgeAndRoll stores actual first Block gain, then grants that saved amount as unpowered Block after Block clearing. Sources: Core/Models/Powers/EnergyNextTurnPower.cs:19-26; DrawCardsNextTurnPower.cs:28-48; NightmarePower.cs:41-60; BlockNextTurnPower.cs:22-29.
12. **Cost scopes and histories** are required: free-this-turn (BulletTime), per-Skill turn reduction (Pinpoint), per-play combat reduction (UpMySleeve), X capture (Malaise/Skewer), skills-in-hand (Flechettes), other cards-in-hand (PreciseCut), finished Attacks this turn (Finisher), active discards this turn (MementoMori), and all own draws this combat (Murder). Their card methods are cited in the full table. A single integer cost override and total cards-played counter cannot represent these semantics.
13. **Targeting and multiplayer cannot be inferred away.** Five explicit multiplayer-only cards need actual ally models/events or a declared missing-obligation state. Flanking excludes its applier from its target-damage multiplier; Concoct expires at opposing side end; Fade affects one ally; Sneaky triggers on another owner's Attack. Sources: Core/Models/Powers/FlankingPower.cs:35-56; ConcoctPower.cs:21-33; SneakyPower.cs:20-25; corresponding card files.
14. **Selection must suspend/resume rules correctly.** Discard selectors (Acrobatics, DaggerThrow, Survivor, Prepared, HiddenDaggers, ToolsOfTheTrade) must let the player choose cards, not automatically discard leftmost. Nightmare selects any hand card and stores a clean-affliction clone; HandTrick selects only non-Sly Skills. Appropriate remaining effects execute after selection, with correct active-discard ordering.

## Unlock and acquisition obligations

- Silent card pool applies Silent2, Silent5, Silent7 epoch filters (Core/Models/CardPools/SilentCardPool.cs:122-137).
- Silent2 unlocks Snakebite/BubbleBubble/Accelerant; Silent5 unlocks Reflex/MasterPlanner/HandTrick; Silent7 unlocks HiddenDaggers/BladeOfInk/PhantomBlades. Sources: corresponding Core/Timeline/Epochs/Silent2Epoch.cs:32-36, Silent5Epoch.cs:32-36, Silent7Epoch.cs:32-36.
- Silent3 unlocks ToughBandages/PaperKrane/Tingsha; Silent6 unlocks TwistedFunnel/SneckoSkull/HelicalDart; Silent4 unlocks the three potions. Sources: corresponding Core/Timeline/Epochs/Silent3Epoch.cs:32-36, Silent6Epoch.cs:32-36, Silent4Epoch.cs:25-39; relic filters in Core/Models/RelicPools/SilentRelicPool.cs:32-43.
- Multiplayer filtering is applied by CardPoolModel.GetUnlockedCards; singleplayer removes MultiplayerOnly entries (Core/Models/CardPoolModel.cs:101-113). Catalog visibility and reward eligibility should therefore be separate.
- Suppress and WraithForm are Ancient entries, not ordinary Rare rewards. Suppress acquisition has an explicit ArchaicTooth mapping. The precise source acquisition route for WraithForm has **not** been established in this research; keep that obligation open rather than inventing a normal reward source.
- Shared card/relic/potion pools, Ancient encounters, global events, enchantments, afflictions, shop distribution, unlock progression, multiplayer infrastructure and global acquisition paths are outside the Silent-specific denominator above. “All Silent cards present” does not certify these systems complete.

## Implementation coverage checklist

- [ ] Character selection, correct HP/deck/relic, identity saved and restored.
- [ ] All 91 catalog entries and upgrades; generated Shiv; Inky.
- [ ] Correct singleplayer/multiplayer/Basic/Ancient reward eligibility.
- [ ] All 8 Silent relic effects and 3 targeted potion effects.
- [ ] Explicit active-discard operations vs end-turn flush, ordered Sly queue.
- [ ] Persistent card instance identity, enchantment, upgrade, temporary retain/Sly and scoped cost modifiers.
- [ ] Player-directed selection plus pending action save/load.
- [ ] Full power timings, duration, attack/unpowered/blocked distinctions and turn history.
- [ ] Generated/replayed/clone cards obey normal hand limits and result piles.
- [ ] Combat checkpoint roundtrips preserve all pending mechanics and RNG.
- [ ] Bilingual catalog, upgrade previews, target/keyword explanation and distinct procedural artwork.
- [ ] Multiplayer-only actions are actually supported or honestly shown as unimplemented obligations.
- [ ] Epoch/Ancient acquisition rules supported or honestly shown as unimplemented obligations.
- [ ] Per-card base/upgrade focused engine fixtures and interaction checks; do not use no-throw/all-cards-loop alone as rule fidelity evidence.

## Evidence limits

This note establishes source inventory and statically observed rule behavior. It is not an execution trace of the original binary and does not resolve the original REA member representation limit. The parent investigation pins release_info v0.111.0 / commit 41cef1ea and original artifact SHA256 0861bfa1df347538d932f22d580e75420f08082792eb914e53b4882764acdbe9; verify that identity against the parent's retained artifact evidence before release claims. This note did not independently re-run REA against that binary. No original executable, engine, resource pack or artwork was run or deployed for this research.

The scratch extraction in .verification/research-silent/cards-extracted.json records the per-card source lines used to populate this table; it is development evidence only, not game content.


## Source-derived specification data

Reviewable paraphrased behavior specifications (not engine code) are recorded in:

- .verification/research-silent/card-specs.json: all 91 Silent pool entries plus generated Shiv, with exact base/upgraded keyword arrays, printed costs, target scopes, bilingual independently written names/descriptions, and source provenance.
- .verification/research-silent/relic-specs.json: all 8 character relics.
- .verification/research-silent/potion-specs.json: all 3 character potions.
- .verification/research-silent/spec-validation.json: schema/pool/source-path/bilingual-field consistency check. This is not runtime validation.

Later scope resolution: CombatState.GetTeammatesOf explicitly includes the queried creature (Core/Combat/CombatState.cs:395-401). BladeSymphony therefore adds 2 Shivs to every living player on the owner's side, including the owner, even though the card is marked MultiplayerOnly. Spec data reflects that scope. No ally action has been silently changed to self-only.
