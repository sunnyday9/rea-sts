# Card keyword metadata audit

Date: 2026-10-30. Scope: all **440 authored entries** under
`standalone/Spire.Core/Content/*.cards.json`, including generated/status entries,
against retained v0.111.0 source. This audit examined **own canonical keywords**
and explicit own `OnUpgrade` additions/removals. It did not infer keywords from
hover tips, descriptions, unrelated target-card modifications, or the independent
game's synthetic `MultiplayerOnly` availability flag.

All 440 entries resolved to direct `CardModel` subclasses; no inherited custom
keyword provider remained unresolved. Forty-two entries had explicit upgrade
keyword mutations. The comparison found **two discrepant cards**, each affecting
both base and upgraded metadata. These are findings against the snapshot before
the implementation task corrects the data. The machine-readable rows, actual and
expected sets, source hashes and upgrade-operation line numbers are in
[`evidence/card-keyword-audit.json`](../../evidence/card-keyword-audit.json).

## Correct default and extraction boundary

`CardModel.CanonicalKeywords` defaults to an empty sequence, so a card with no
override has no canonical keywords. See
[CardModel.cs:499](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/CardModel.cs#L499).
The source enum explicitly describes keywords as automatic behaviors and
distinguishes them from informational hover tips:
[CardKeyword.cs:3-16](../../legacy/recovered-source/MegaCrit/sts2/Core/Entities/Cards/CardKeyword.cs#L3).

The audit reads the declaration belonging to `CanonicalKeywords`, not every
`CardKeyword.*` reference anywhere in a class. It then applies only the owning
card's explicit `AddKeyword` / `RemoveKeyword` operations in `OnUpgrade`.
Examples that matched correctly include Chill and Fusion losing Exhaust,
Echo Form and Void Form losing Ethereal, Hologram and Transfigure losing
Exhaust, and Calculated Gamble **adding Retain while retaining Exhaust**.
This last example must not be changed into the first game's upgrade behavior.

## Confirmed mismatches

| Runtime card | Authored base / upgrade | Source base / upgrade | Meaning |
| --- | --- | --- | --- |
| `flak_cannon` | Exhaust / Exhaust | None / None | It exhausts Status cards, but does not exhaust itself. |
| `scavenge` | Exhaust / Exhaust | None / None | It exhausts the selected hand card, but does not exhaust itself. |

### Flak Cannon

The Exhaust reference is in `ExtraHoverTips`, not a canonical-keyword declaration.
Its play body enumerates Status cards outside the Exhaust pile, exhausts those
cards and attacks once per selected Status. Its upgrade changes damage only.
The class is a direct `CardModel` subclass with no canonical-keyword override.
Sources:
[FlakCannon.cs:15-29](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/FlakCannon.cs#L15),
[FlakCannon.cs:33-44](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/FlakCannon.cs#L33),
[FlakCannon.cs:53-56](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/FlakCannon.cs#L53).

Fix the base/upgraded keyword arrays and the corresponding reviewed specification
and behavior expectations. Review both English and Chinese descriptions for an
incorrect trailing self-Exhaust statement. A meaningful regression should assert
that the selected Status cards reach Exhaust while Flak Cannon reaches Discard.
For four initially eligible Status cards and no existing Exhaust, the final
Exhaust count is four, not five.

### Scavenge

The Exhaust reference occurs only in its hover tips. The play body selects a
different hand card, exhausts it when one is selected, and then grants next-turn
Energy. The upgrade changes Energy from two to three and changes no keyword.
Sources:
[Scavenge.cs:14-20](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Scavenge.cs#L14),
[Scavenge.cs:29-36](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Scavenge.cs#L29),
[Scavenge.cs:39-42](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Scavenge.cs#L39).

Fix the same base/upgraded metadata, specification and textual-description
surfaces as Flak Cannon. After resolving its real card choice, assert the chosen
card is in Exhaust, Scavenge is in Discard, and the correct two/three next-turn
Energy was granted. If no other card can be selected, Scavenge still grants the
Energy and still does not self-exhaust.

## Remaining validation boundary

The other 438 entries matched the canonical and upgrade sets under this audit's
declared scope. This is not a complete card-effect proof: dynamic grants from
other powers, enchantments or card plays, keyword-trigger timing, and interactions
such as Corruption remain behavioral work. The separate 44-card legacy Ironclad
catalogue defined directly in `Catalog.cs` is not one of the Content JSON inputs
and was not audited here. `MultiplayerOnly` is an independent availability marker,
not a keyword in the original source enum.

The previous metadata check compared runtime data with reviewed specifications;
both shared these two erroneous assumptions. Matching those two data sets did
not independently establish correctness against the retained source. Preserve
this distinction in release claims and retain the new direct-source regressions.

## Follow-up: combat generation exclusions

The same 440 direct source classes were checked for an explicit
`CanBeGeneratedInCombat` override. The default is true in
[CardModel.cs:643](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/CardModel.cs#L643).
Exactly eight authored entries explicitly return false; no nontrivial getter
remained unresolved in this set:

| Authored ID | Explicit source exclusion |
| --- | --- |
| `colorless_alchemize` | [Alchemize.cs:12](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Alchemize.cs#L12) |
| `colorless_hand_of_greed` | [HandOfGreed.cs:25](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/HandOfGreed.cs#L25) |
| `colorless_hidden_gem` | [HiddenGem.cs:16](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/HiddenGem.cs#L16) |
| `eidolon` | [Eidolon.cs:13](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Eidolon.cs#L13) |
| `transfigure` | [Transfigure.cs:14](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Transfigure.cs#L14) |
| `royalties` | [Royalties.cs:13](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Royalties.cs#L13) |
| `nightmare` | [Nightmare.cs:21](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Nightmare.cs#L21) |
| `the_hunt` | [TheHunt.cs:22](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/TheHunt.cs#L22) |

At follow-up inspection, the new central runtime predicate already excluded
Eidolon, The Hunt and the three Colorless entries, but still omitted Transfigure,
Royalties and Nightmare. Add those three exclusions to combat random-generation
eligibility. Keep ordinary reward/shop eligibility separate: this property does
not forbid obtaining a card through its normal character reward pool. In
particular the eight exclusions must not be implemented by marking those cards
multiplayer-only or removing their declared rarities.

This is a complete inventory of **explicit overrides within these 440 source
classes**, not an exhaustive audit of every generator's candidate rarity,
unlock/epoch rules, multiplayer context, or source-specific generation options.
The machine report includes a `combatGenerationOverrides` section for these
facts. Direct creation of a specifically named card is separate from choosing an
eligible random card.

## Follow-up: upgrade prohibitions

Only three of these 440 source classes explicitly set `MaxUpgradeLevel` to zero:
Slimed, Void and Debris. Their authored `canUpgrade=false` fields already match:
[Slimed.cs:15](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Slimed.cs#L15),
[Void.cs:12](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Void.cs#L12),
[Debris.cs:10](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/Cards/Debris.cs#L10).
The default source maximum is one in
[CardModel.cs:782](../../legacy/recovered-source/MegaCrit/sts2/Core/Models/CardModel.cs#L782).
This follow-up found no concrete upgrade-prohibition mismatch in the JSON set;
Burn, Wound and Dazed are defined in the separate legacy catalogue and remain
outside that count. Target type semantics were not broadened into an unsupported
whole-catalogue equivalence claim.
