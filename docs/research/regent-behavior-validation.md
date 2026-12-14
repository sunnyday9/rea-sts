# Regent: source-derived behavioral validation fixtures

Status: independent research expectations authored; execution and engine corrections belong to the root validation task. The file does not claim original-game equivalence.

`character-vectors/regent.json` contains **189 scenarios**: the 86 solo declared Regent pool entries and four generated cards in both base/upgraded forms (180 immediate-play scenarios), plus nine multi-card interaction scenarios. Five multiplayer-only declared entries are excluded from this solo suite. The two Ancient entries are included.

Every card source file was read and its SHA256 checked against the retained reviewed specification. Expectations were derived from the retained primary source, not from `standalone/` implementation, captured engine outputs or generated golden files. Existing bilingual prose was an index; numeric amounts and source command order were rechecked in each referenced source file.

## Fixture boundary

- Default: one source card in hand, 8 Energy, 20 Stars, zero Strength/Dexterity/Block, 1000-HP unblocked enemy, no relics/powers, 12 plain Strike draw cards. Starting Stars do not count as Stars gained this turn. Draw IDs are next-to-draw first.
- Selectors have a deliberately available, named candidate and explicit `ResolveChoice` steps. Quasar tests its allowed skip. No selector should silently choose a first card to satisfy the fixture.
- Star-X spends the full 20 available Stars; energy-X captures all 8 Energy. Both are distinct resources.
- Result-pile expectations cover ordinary Discard, Exhaust, Power removal, Particle Wall returning to Hand and Shining Strike returning to Draw.
- Forge starts with no Blade; `forgedBladeDamage` means base10 plus this command's Forge amount on the newly generated Blade. It is not a global historical bonus.
- Void Form ends the turn during its action. Its full-action expectation is 3 refilled Energy (delta -5 from8), five normal draws and persistent Void Form2, not merely the state halfway through OnPlay.
- `unverifiedBehavior` is an explicit coverage gap. It must remain partial unless the runner implements and executes the corresponding assertions. A passing immediate-power-application fixture does not establish the power's full lifetime hooks.

## Important independent calculations

| Rule | Source-derived expectation | Primary source |
| --- | --- | --- |
| Beat Into Shape | The newly dealt hit is subtracted from the history-derived calculated Forge; with no earlier hit Forge is5/7, not10/14. | [BeatIntoShape.cs:22-52](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/BeatIntoShape.cs#L22) |
| Crescent Spear | It counts its own Star-bearing in-flight card. With only that card and plain Strikes, damage is10/11. Canonical no-Star cards must not be counted as zero-cost Stars cards. | [CrescentSpear.cs:18-40](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/CrescentSpear.cs#L18) |
| Heavenly Drill | Captured energy-X8 causes16 hits, dealing128/160 at8/10 each. | [HeavenlyDrill.cs:1](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/HeavenlyDrill.cs#L1) |
| Stardust | Captured star-X20 gives20 hits, dealing100/140 with one living enemy. | [Stardust.cs:14-32](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Stardust.cs#L14) |
| Glitterstream | Deferred Block5/7 is calculated at play time using then-current Block modifiers; fixture has zero modifiers. | [Glitterstream.cs:28-46](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Glitterstream.cs#L28) |
| Decisions, Decisions | Draw3/5 then select a Defend and auto-play the same owned card three times, producing15 Block while spending no Energy on those automatic Defends. | [DecisionsDecisions.cs:30-50](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/DecisionsDecisions.cs#L30) |
| Orbital spending | Orbit's own cost is paid before it is applied; four subsequent one-energy Defends return one Energy. From8 the final balance is3. | [OrbitPower.cs:45-62](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/OrbitPower.cs#L45) |
| Monologue capture | Its own play is not registered by the newly created BeforeCardPlayed hook; only the following two Defends grant temporary Strength2. | [MonologuePower.cs:68-101](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/MonologuePower.cs#L68) |

## Source-cited multi-card scenarios

- **black-hole-positive-stars-after-application**: {"enemyHpDelta": -3, "stars": 22, "energyDelta": -2}. Sources: [BlackHolePower.cs:1-42](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/BlackHolePower.cs#L1), [Venerate.cs:1-29](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Venerate.cs#L1).
- **child-of-stars-unpowered-block-per-star**: {"playerBlock": 9, "stars": 19, "energyDelta": -1}. Sources: [ChildOfTheStarsPower.cs:1-23](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/ChildOfTheStarsPower.cs#L1), [CloakOfStars.cs:1-33](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/CloakOfStars.cs#L1).
- **arsenal-generated-card-grants-strength-after-attack**: {"enemyHpDelta": -10, "playerStrength": 1, "stars": 20, "energyDelta": -1}. Sources: [ArsenalPower.cs:1-27](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/ArsenalPower.cs#L1), [CollisionCourse.cs:1-38](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/CollisionCourse.cs#L1).
- **pillar-generated-card-unpowered-block**: {"enemyHpDelta": -10, "playerBlock": 2, "energyDelta": -1}. Sources: [PillarOfCreationPower.cs:1-27](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/PillarOfCreationPower.cs#L1), [CollisionCourse.cs:1-38](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/CollisionCourse.cs#L1).
- **parry-sovereign-blade-attack-then-block**: {"enemyHpDelta": -10, "playerBlock": 10, "energyDelta": -3}. Sources: [ParryPower.cs:1-14](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/ParryPower.cs#L1), [SovereignBlade.cs:1-252](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/SovereignBlade.cs#L1).
- **sword-sage-plays-a-second-blade-attack**: {"enemyHpDelta": -20, "energyDelta": -4}. Sources: [SwordSagePower.cs:1-77](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/SwordSagePower.cs#L1), [SovereignBlade.cs:1-252](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/SovereignBlade.cs#L1).
- **monarch-gaze-strength-loss-per-hit**: {"enemyHpDelta": -18, "enemyStrength": -3, "energyDelta": -4}. Sources: [MonarchsGazePower.cs:1-23](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/MonarchsGazePower.cs#L1), [CelestialMight.cs:1-38](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/CelestialMight.cs#L1).
- **orbit-counts-spending-after-application**: {"playerBlock": 20, "energyDelta": -5}. Sources: [OrbitPower.cs:1-54](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/OrbitPower.cs#L1).
- **monologue-only-subsequent-cards-grant-strength**: {"playerBlock": 10, "playerStrength": 2, "energyDelta": -2}. Sources: [MonologuePower.cs:1-89](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Powers/MonologuePower.cs#L1).

## Immediate-play card coverage and source anchors

| Card ID | Source |
| --- | --- |
| `alignment` | [Alignment.cs:1-34](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Alignment.cs#L1) |
| `arsenal` | [Arsenal.cs:1-33](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Arsenal.cs#L1) |
| `astral_pulse` | [AstralPulse.cs:1-35](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/AstralPulse.cs#L1) |
| `beat_into_shape` | [BeatIntoShape.cs:1-54](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/BeatIntoShape.cs#L1) |
| `begone` | [Begone.cs:1-34](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Begone.cs#L1) |
| `big_bang` | [BigBang.cs:1-52](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/BigBang.cs#L1) |
| `black_hole` | [BlackHole.cs:1-30](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/BlackHole.cs#L1) |
| `bombardment` | [Bombardment.cs:1-61](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Bombardment.cs#L1) |
| `bulwark` | [Bulwark.cs:1-41](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Bulwark.cs#L1) |
| `bundle_of_joy` | [BundleOfJoy.cs:1-36](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/BundleOfJoy.cs#L1) |
| `celestial_might` | [CelestialMight.cs:1-38](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/CelestialMight.cs#L1) |
| `charge` | [Charge.cs:1-37](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Charge.cs#L1) |
| `child_of_the_stars` | [ChildOfTheStars.cs:1-35](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/ChildOfTheStars.cs#L1) |
| `cloak_of_stars` | [CloakOfStars.cs:1-33](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/CloakOfStars.cs#L1) |
| `collision_course` | [CollisionCourse.cs:1-38](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/CollisionCourse.cs#L1) |
| `comet` | [Comet.cs:1-63](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Comet.cs#L1) |
| `conqueror` | [Conqueror.cs:1-36](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Conqueror.cs#L1) |
| `convergence` | [Convergence.cs:1-43](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Convergence.cs#L1) |
| `cosmic_indifference` | [CosmicIndifference.cs:1-57](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/CosmicIndifference.cs#L1) |
| `crash_landing` | [CrashLanding.cs:1-43](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/CrashLanding.cs#L1) |
| `crescent_spear` | [CrescentSpear.cs:1-42](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/CrescentSpear.cs#L1) |
| `crush_under` | [CrushUnder.cs:1-54](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/CrushUnder.cs#L1) |
| `decisions_decisions` | [DecisionsDecisions.cs:1-52](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/DecisionsDecisions.cs#L1) |
| `regent_defend` | [DefendRegent.cs:1-33](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/DefendRegent.cs#L1) |
| `devastate` | [Devastate.cs:1-35](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Devastate.cs#L1) |
| `dying_star` | [DyingStar.cs:1-55](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/DyingStar.cs#L1) |
| `falling_star` | [FallingStar.cs:1-50](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/FallingStar.cs#L1) |
| `foregone_conclusion` | [ForegoneConclusion.cs:1-30](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/ForegoneConclusion.cs#L1) |
| `furnace` | [Furnace.cs:1-33](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Furnace.cs#L1) |
| `gamma_blast` | [GammaBlast.cs:1-50](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/GammaBlast.cs#L1) |
| `gather_light` | [GatherLight.cs:1-36](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/GatherLight.cs#L1) |
| `genesis` | [Genesis.cs:1-32](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Genesis.cs#L1) |
| `glimmer` | [Glimmer.cs:1-41](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Glimmer.cs#L1) |
| `glitterstream` | [Glitterstream.cs:1-45](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Glitterstream.cs#L1) |
| `glow` | [Glow.cs:1-36](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Glow.cs#L1) |
| `guards` | [Guards.cs:1-37](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Guards.cs#L1) |
| `guiding_star` | [GuidingStar.cs:1-58](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/GuidingStar.cs#L1) |
| `heavenly_drill` | [HeavenlyDrill.cs:1-47](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/HeavenlyDrill.cs#L1) |
| `hegemony` | [Hegemony.cs:1-49](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Hegemony.cs#L1) |
| `heirloom_hammer` | [HeirloomHammer.cs:1-48](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/HeirloomHammer.cs#L1) |
| `hidden_cache` | [HiddenCache.cs:1-35](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/HiddenCache.cs#L1) |
| `i_am_invincible` | [IAmInvincible.cs:1-45](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/IAmInvincible.cs#L1) |
| `kingly_kick` | [KinglyKick.cs:1-43](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/KinglyKick.cs#L1) |
| `kingly_punch` | [KinglyPunch.cs:1-73](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/KinglyPunch.cs#L1) |
| `knockout_blow` | [KnockoutBlow.cs:1-48](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/KnockoutBlow.cs#L1) |
| `know_thy_place` | [KnowThyPlace.cs:1-46](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/KnowThyPlace.cs#L1) |
| `lunar_blast` | [LunarBlast.cs:1-46](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/LunarBlast.cs#L1) |
| `make_it_so` | [MakeItSo.cs:1-52](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/MakeItSo.cs#L1) |
| `manifest_authority` | [ManifestAuthority.cs:1-46](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/ManifestAuthority.cs#L1) |
| `meteor_shower` | [MeteorShower.cs:1-48](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/MeteorShower.cs#L1) |
| `monarchs_gaze` | [MonarchsGaze.cs:1-35](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/MonarchsGaze.cs#L1) |
| `monologue` | [Monologue.cs:1-39](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Monologue.cs#L1) |
| `neutron_aegis` | [NeutronAegis.cs:1-34](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/NeutronAegis.cs#L1) |
| `orbit` | [Orbit.cs:1-33](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Orbit.cs#L1) |
| `pale_blue_dot` | [PaleBlueDot.cs:1-34](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/PaleBlueDot.cs#L1) |
| `parry` | [Parry.cs:1-37](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Parry.cs#L1) |
| `particle_wall` | [ParticleWall.cs:1-44](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/ParticleWall.cs#L1) |
| `patter` | [Patter.cs:1-42](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Patter.cs#L1) |
| `photon_cut` | [PhotonCut.cs:1-44](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/PhotonCut.cs#L1) |
| `pillar_of_creation` | [PillarOfCreation.cs:1-33](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/PillarOfCreation.cs#L1) |
| `prophesize` | [Prophesize.cs:1-29](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Prophesize.cs#L1) |
| `quasar` | [Quasar.cs:1-35](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Quasar.cs#L1) |
| `radiate` | [Radiate.cs:1-48](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Radiate.cs#L1) |
| `refine_blade` | [RefineBlade.cs:1-38](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/RefineBlade.cs#L1) |
| `reflect` | [Reflect.cs:1-36](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Reflect.cs#L1) |
| `resonance` | [Resonance.cs:1-41](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Resonance.cs#L1) |
| `royal_gamble` | [RoyalGamble.cs:1-33](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/RoyalGamble.cs#L1) |
| `royalties` | [Royalties.cs:1-32](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Royalties.cs#L1) |
| `seeking_edge` | [SeekingEdge.cs:1-34](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/SeekingEdge.cs#L1) |
| `seven_stars` | [SevenStars.cs:1-39](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/SevenStars.cs#L1) |
| `shining_strike` | [ShiningStrike.cs:1-51](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/ShiningStrike.cs#L1) |
| `solar_strike` | [SolarStrike.cs:1-41](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/SolarStrike.cs#L1) |
| `spectrum_shift` | [SpectrumShift.cs:1-30](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/SpectrumShift.cs#L1) |
| `spoils_of_battle` | [SpoilsOfBattle.cs:1-36](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/SpoilsOfBattle.cs#L1) |
| `stardust` | [Stardust.cs:1-34](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Stardust.cs#L1) |
| `regent_strike` | [StrikeRegent.cs:1-41](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/StrikeRegent.cs#L1) |
| `summon_forth` | [SummonForth.cs:1-48](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/SummonForth.cs#L1) |
| `supermassive` | [Supermassive.cs:1-42](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Supermassive.cs#L1) |
| `sword_sage` | [SwordSage.cs:1-42](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/SwordSage.cs#L1) |
| `terraforming` | [Terraforming.cs:1-32](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Terraforming.cs#L1) |
| `the_sealed_throne` | [TheSealedThrone.cs:1-28](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/TheSealedThrone.cs#L1) |
| `the_smith` | [TheSmith.cs:1-34](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/TheSmith.cs#L1) |
| `tyranny` | [Tyranny.cs:1-30](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Tyranny.cs#L1) |
| `venerate` | [Venerate.cs:1-29](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Venerate.cs#L1) |
| `void_form` | [VoidForm.cs:1-33](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/VoidForm.cs#L1) |
| `wrought_in_war` | [WroughtInWar.cs:1-42](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/WroughtInWar.cs#L1) |
| `sovereign_blade` | [SovereignBlade.cs:1-252](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/SovereignBlade.cs#L1) |
| `minion_strike` | [MinionStrike.cs:1-46](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/MinionStrike.cs#L1) |
| `minion_sacrifice` | [MinionSacrifice.cs:1-35](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/MinionSacrifice.cs#L1) |
| `minion_dive_bomb` | [MinionDiveBomb.cs:1-39](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/MinionDiveBomb.cs#L1) |

## Remaining behavioral work

This suite deliberately does not claim all permutations or original assembly method equivalence. The following phases need separate stateful scenarios even when immediate application assertions pass:

- Furnace/Genesis/Foregone Conclusion/Glitterstream/Glow/Guiding Star/Hegemony/Hidden Cache normal next-turn ordering and exact deferred amounts with nonzero modifiers.
- I Am Invincible end-turn auto-post-play top-of-draw behavior, Bombardment start-turn replay from Exhaust, Kingly Kick/Punch per-instance draw mutations and Make It So's third-Skill return.
- Pale Blue Dot once-per-turn threshold/reset, Spectrum Shift before regular hand draw and Tyranny's start-turn selected exhaust.
- Forge with multiple existing/exhausted Blades, clones, transformations, overflow/full hands, Seeking Edge multi-enemy targeting, Parry Block modifiers and Sword Sage repeated application/removal.
- Full-turn expiry of Conqueror, Crush Under, Dying Star, Monologue Strength and Reflect; damage attribution and non-powered versus powered distinctions.
- Colorless distinctness and eligibility under Quasar, Bundle of Joy and Manifest Authority, with exact choice/cancellation/upgrade semantics.
- Knockout Blow fatal versus nonfatal results, shield/weak/vulnerable arithmetic, Star-cost payment failure preservation and all character relic/potion interactions.

These gaps should remain on the parent release-readiness checklist; this research file is not a release approval.
