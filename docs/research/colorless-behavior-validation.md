# Colorless: source-derived behavioral validation fixtures

Status: research expectations authored; execution and implementation corrections remain the root validation task. This document does not assert behavioral equivalence or release approval.

`character-vectors/colorless.json` contains **118 scenarios**: all **53 solo** declared Colorless entries, base/upgraded (106), and twelve focused interactions. The 12 multiplayer-only entries are excluded. Alchemize, Hand of Greed and Hidden Gem are still tested as playable cards even though they are excluded from ordinary combat generation; source acquisition/generation eligibility is separate from manual play validity.

Every retained card source was read and SHA256-compared with the reviewed specification. Numeric constructor values, upgrades and command ordering were rechecked in primary source. No standalone implementation or captured runtime output was used to produce expectations.

## Fixture contract

- The **owner is Regent**, using `setup.characterId=regent`; `colorless` denotes a pool, not a valid playable character identity. This matters for Calamity, Discovery, Jackpot, Splash and Alchemize.
- Default state has 8 Energy, 20 Stars, zero Strength/Dexterity/Block, a 1000-HP unblocked single enemy, one source card in hand, twelve ordinary Strikes in Draw, and no relics or powers. Draw IDs are next-to-draw first.
- Energy-X Volley spends8 and hits8 times, dealing80/112 with a sole living enemy. Mind Blast sees12 cards in Draw and deals12 at either upgrade state. Gold Axe sees zero finished cards during its initial manual play, before its own completion.
- Selectors use named, available cards and explicit ResolveChoice steps. Discovery/Splash exercise allowed skip, while Secret Technique/Weapon, Purity, Seeker Strike and Thinking Ahead exercise selected moves.
- `unverifiedBehavior` and unsupported rich state expectations must remain partial until actual assertions exist. Immediate power amounts do not establish whole power lifetimes.

## Important source distinctions

| Mechanic | Independent expectation | Primary source |
| --- | --- | --- |
| Anointed | Moves only Rare cards directly into hand. It is not a draw command, so moving two Rares does not count as two cards drawn. | [Anointed.cs:1-31](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Anointed.cs#L1) |
| Beat Down | Selects3/4 qualifying discarded Attacks without replacement. An all-Strike fixture gives18/24 damage and pays only the source cost3. | [BeatDown.cs:1-51](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/BeatDown.cs#L1) |
| Catastrophe | Re-selects an eligible Draw card each iteration, falls back to any card only when no playable candidate remains. Identical Strike fixture gives12/18 damage. | [Catastrophe.cs:1-42](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Catastrophe.cs#L1) |
| Fisticuffs | Block derives from recorded total plus overkill, including enemy blocked damage, then applies player powered Block modifiers. Seven attack into5 enemy Block causes2 HP loss and grants7 Block. | [Fisticuffs.cs:1-39](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Fisticuffs.cs#L1) |
| Prolong/Glitterstream | Both apply BlockNextTurnPower; it triggers **after actual Block clear**, grants stored unpowered Block, then removes itself. It does not grant blindly on every next-turn start. | [Prolong.cs:1-33](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Prolong.cs#L1), [Glitterstream.cs:1-45](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Glitterstream.cs#L1), [BlockNextTurnPower.cs:1-28](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/BlockNextTurnPower.cs#L1) |
| Panic Button | Gains its initial Block before applying NoBlock. NoBlock rejects future powered card Block but permits unpowered Child of the Stars Block; it decrements on enemy-side turn ends. | [PanicButton.cs:1-41](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/PanicButton.cs#L1), [NoBlockPower.cs:1-46](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/NoBlockPower.cs#L1) |
| Automation | Counts ten draw events while active and returns1 Energy. Scrawl drawing10 after applying Automation therefore returns1 Energy, without conflating moves-to-hand with draws. | [AutomationPower.cs:1-52](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/AutomationPower.cs#L1), [Scrawl.cs:1-28](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Scrawl.cs#L1) |
| Panache | Does not count its own application. Five later Production plays cause10 damage and net10 Energy, before other effects. | [PanachePower.cs:1-76](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/PanachePower.cs#L1) |
| Hidden Gem | Modifies selected card BaseReplayCount by2/3 for combat, avoiding already-Replay-enchanted entries and preferring Attack/Skill/Power. | [HiddenGem.cs:1-65](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/HiddenGem.cs#L1) |
| The Bomb | Independent power instance stores turns3 separately from damage40/50; source turn-end countdown does not merge all instances into a global timer. | [TheBomb.cs:1-37](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/TheBomb.cs#L1), [TheBombPower.cs:1-59](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/TheBombPower.cs#L1) |
| Restlessness | Draw2/3 and Energy2/3 occur only with no other remaining hand card. A negative fixture retains Defend and gets neither effect. | [Restlessness.cs:1-50](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Restlessness.cs#L1) |

## Focused interaction fixtures

- **colorless-fasten-base-defend-tag-extra-block**: {"playerBlock": 9, "energyDelta": -2}. Sources: [FastenPower.cs:1-42](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/FastenPower.cs#L1), [DefendRegent.cs:1-33](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/DefendRegent.cs#L1).
- **colorless-fasten-upgraded-defend-tag-extra-block**: {"playerBlock": 11, "energyDelta": -2}. Sources: [FastenPower.cs:1-42](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/FastenPower.cs#L1), [DefendRegent.cs:1-33](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/DefendRegent.cs#L1).
- **colorless-calamity-only-subsequent-attack-generates**: {"enemyHpDelta": -6, "energyDelta": -4, "createdCards": [{"kind": "Attack", "characterId": "regent", "count": 1, "upgraded": false}], "unverifiedBehavior": ["Generated Attack eligibility and independent sampling require separate source-pool assertions."]}. Sources: [CalamityPower.cs:1-56](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/CalamityPower.cs#L1).
- **colorless-automation-tenth-draw-energy**: {"drawn": 10, "energyDelta": -1, "handCount": 10}. Sources: [AutomationPower.cs:1-52](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/AutomationPower.cs#L1), [Scrawl.cs:1-28](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Scrawl.cs#L1).
- **colorless-panache-excludes-own-application**: {"enemyHpDelta": -10, "energyDelta": 10}. Sources: [PanachePower.cs:1-76](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/PanachePower.cs#L1).
- **colorless-panic-button-blocks-following-card-block**: {"playerBlock": 30, "energyDelta": -1}. Sources: [NoBlockPower.cs:1-46](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/NoBlockPower.cs#L1), [PanicButton.cs:1-41](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/PanicButton.cs#L1).
- **colorless-panic-button-does-not-block-unpowered-child-block**: {"playerBlock": 34, "enemyHpDelta": -8, "energyDelta": -1, "stars": 18}. Sources: [NoBlockPower.cs:1-46](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/NoBlockPower.cs#L1), [ChildOfTheStarsPower.cs:1-23](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/ChildOfTheStarsPower.cs#L1).
- **colorless-gold-axe-counts-finished-other-cards**: {"enemyHpDelta": 0, "energyDelta": -1}. Sources: [GoldAxe.cs:1-41](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/GoldAxe.cs#L1).
- **colorless-gold-axe-two-finished-cards**: {"enemyHpDelta": -2, "energyDelta": -3, "playerBlock": 10}. Sources: [GoldAxe.cs:1-41](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/GoldAxe.cs#L1).
- **colorless-fisticuffs-counts-blocked-damage**: {"enemyHpDelta": -2, "enemyBlock": 0, "playerBlock": 7, "energyDelta": -1}. Sources: [Fisticuffs.cs:1-39](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Fisticuffs.cs#L1).
- **colorless-restlessness-nonempty-hand-does-nothing**: {"drawn": 0, "energyDelta": 0, "handCount": 1}. Sources: [Restlessness.cs:1-50](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Restlessness.cs#L1).
- **colorless-impatience-with-attack-does-not-draw**: {"drawn": 0, "energyDelta": 0, "handCount": 1}. Sources: [Impatience.cs:1-34](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Impatience.cs#L1).

## Full solo immediate-play source index

| Card | Retained primary source |
| --- | --- |
| `colorless_alchemize` | [Alchemize.cs:1-31](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Alchemize.cs#L1) |
| `colorless_anointed` | [Anointed.cs:1-31](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Anointed.cs#L1) |
| `colorless_automation` | [Automation.cs:1-32](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Automation.cs#L1) |
| `colorless_beat_down` | [BeatDown.cs:1-51](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/BeatDown.cs#L1) |
| `colorless_bolas` | [Bolas.cs:1-55](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Bolas.cs#L1) |
| `colorless_calamity` | [Calamity.cs:1-25](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Calamity.cs#L1) |
| `colorless_catastrophe` | [Catastrophe.cs:1-42](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Catastrophe.cs#L1) |
| `colorless_dark_shackles` | [DarkShackles.cs:1-39](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/DarkShackles.cs#L1) |
| `colorless_discovery` | [Discovery.cs:1-54](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Discovery.cs#L1) |
| `colorless_dramatic_entrance` | [DramaticEntrance.cs:1-44](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/DramaticEntrance.cs#L1) |
| `colorless_entropy` | [Entropy.cs:1-32](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Entropy.cs#L1) |
| `colorless_equilibrium` | [Equilibrium.cs:1-42](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Equilibrium.cs#L1) |
| `colorless_eternal_armor` | [EternalArmor.cs:1-36](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/EternalArmor.cs#L1) |
| `colorless_fasten` | [Fasten.cs:1-54](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Fasten.cs#L1) |
| `colorless_finesse` | [Finesse.cs:1-36](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Finesse.cs#L1) |
| `colorless_fisticuffs` | [Fisticuffs.cs:1-39](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Fisticuffs.cs#L1) |
| `colorless_flash_of_steel` | [FlashOfSteel.cs:1-49](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/FlashOfSteel.cs#L1) |
| `colorless_gold_axe` | [GoldAxe.cs:1-41](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/GoldAxe.cs#L1) |
| `colorless_hand_of_greed` | [HandOfGreed.cs:1-67](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/HandOfGreed.cs#L1) |
| `colorless_hidden_gem` | [HiddenGem.cs:1-65](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/HiddenGem.cs#L1) |
| `colorless_impatience` | [Impatience.cs:1-34](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Impatience.cs#L1) |
| `colorless_jack_of_all_trades` | [JackOfAllTrades.cs:1-39](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/JackOfAllTrades.cs#L1) |
| `colorless_jackpot` | [Jackpot.cs:1-52](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Jackpot.cs#L1) |
| `colorless_master_of_strategy` | [MasterOfStrategy.cs:1-30](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/MasterOfStrategy.cs#L1) |
| `colorless_mayhem` | [Mayhem.cs:1-25](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Mayhem.cs#L1) |
| `colorless_mind_blast` | [MindBlast.cs:1-41](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/MindBlast.cs#L1) |
| `colorless_nostalgia` | [Nostalgia.cs:1-25](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Nostalgia.cs#L1) |
| `colorless_omnislice` | [Omnislice.cs:1-48](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Omnislice.cs#L1) |
| `colorless_panache` | [Panache.cs:1-31](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Panache.cs#L1) |
| `colorless_panic_button` | [PanicButton.cs:1-41](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/PanicButton.cs#L1) |
| `colorless_prep_time` | [PrepTime.cs:1-32](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/PrepTime.cs#L1) |
| `colorless_production` | [Production.cs:1-33](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Production.cs#L1) |
| `colorless_prolong` | [Prolong.cs:1-33](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Prolong.cs#L1) |
| `colorless_prowess` | [Prowess.cs:1-42](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Prowess.cs#L1) |
| `colorless_purity` | [Purity.cs:1-38](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Purity.cs#L1) |
| `colorless_rend` | [Rend.cs:1-51](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Rend.cs#L1) |
| `colorless_restlessness` | [Restlessness.cs:1-50](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Restlessness.cs#L1) |
| `colorless_rolling_boulder` | [RollingBoulder.cs:1-37](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/RollingBoulder.cs#L1) |
| `colorless_salvo` | [Salvo.cs:1-38](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Salvo.cs#L1) |
| `colorless_scrawl` | [Scrawl.cs:1-28](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Scrawl.cs#L1) |
| `colorless_secret_technique` | [SecretTechnique.cs:1-33](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/SecretTechnique.cs#L1) |
| `colorless_secret_weapon` | [SecretWeapon.cs:1-33](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/SecretWeapon.cs#L1) |
| `colorless_seeker_strike` | [SeekerStrike.cs:1-48](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/SeekerStrike.cs#L1) |
| `colorless_shockwave` | [Shockwave.cs:1-48](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Shockwave.cs#L1) |
| `colorless_splash` | [Splash.cs:1-66](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Splash.cs#L1) |
| `colorless_stratagem` | [Stratagem.cs:1-25](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Stratagem.cs#L1) |
| `colorless_the_bomb` | [TheBomb.cs:1-37](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/TheBomb.cs#L1) |
| `colorless_the_gambit` | [TheGambit.cs:1-33](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/TheGambit.cs#L1) |
| `colorless_thinking_ahead` | [ThinkingAhead.cs:1-37](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/ThinkingAhead.cs#L1) |
| `colorless_thrumming_hatchet` | [ThrummingHatchet.cs:1-49](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/ThrummingHatchet.cs#L1) |
| `colorless_ultimate_defend` | [UltimateDefend.cs:1-36](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/UltimateDefend.cs#L1) |
| `colorless_ultimate_strike` | [UltimateStrike.cs:1-35](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/UltimateStrike.cs#L1) |
| `colorless_volley` | [Volley.cs:1-34](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Volley.cs#L1) |

## Remaining lifetime and coverage work

- Gold Axe whole-combat history includes other players in the original; these solo fixtures only establish own prior finished cards. Multiplayer remains unsupported.
- Bolas/Thrumming Hatchet return must track this instance's prior-turn play, not all same-ID copies. Nostalgia uses started Attack/Skill history and only changes a Discard result; pre-application plays, power stacking and non-Discard cards need dedicated scenarios.
- Automation counter persistence across turns, Panache turn reset/reapplication, Calamity captured amount and generation eligibility, Fasten source/dealer/tag distinctions and zero/negative modifiers need more cases.
- Entropy start-turn transform, Mayhem pre-play phase, Prep Time, Rolling Boulder growth, Stratagem post-shuffle choice, Plating phase/decrement and The Bomb independent countdowns need dedicated multi-turn fixtures.
- Prolong plus Glitterstream same-power stacking must wait for a real Block clear under Barricade/Blur; it must remain unpowered and not receive Dexterity twice.
- The Gambit triggers only for positive unblocked powered attack damage. Non-attack HP loss, zero damage, full Block and pet absorption need explicit accepted/rejected cases.
- Fisticuffs/Omnislice need overkill, blocked damage, multiple targets and attribution permutations. Rend must count distinct actual debuffs, excluding temporary wrappers, rather than raw power dictionary entries.
- Discovery/Splash choices must verify distinct offers, own-pool exclusion where applicable, target pool unlock/MP constraints, and Energy/Star cost restoration at next play/turn end.
- Alchemize must respect full potion slots and procurement hooks; sampled original shared potion pool parity is outside these simple availability cases. Hand of Greed must verify Fatal permission and exact20/25 Gold only on valid kills.
- Hidden Gem must preserve permanent deck state, and the selected card's replay state must survive checkpoints. Transform/upgrade/copy interactions are not established by the direct fixture.

Retain these gaps in release readiness until their assertions and execution evidence exist; this file supplies independent expectations rather than approval.
