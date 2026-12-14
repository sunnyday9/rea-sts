# Reference libraries

Open **Libraries / 图鉴大全** from the title or pause menu, the expedition HUD,
or the **L** key. The four tabs are Cards, Enemies, Potions and Relics. **Escape**
returns to the underlying screen. Browsing never awards items or changes a run.

The card tab retains type filters, pagination and base/upgrade comparisons.
Campfire upgrade selection retains its separate confirmation preview.

## Enemy coverage

The enemy tab covers all 18 species authored for this game. Select Act 1–3 and
Normal, Elite or Boss. Entries come from the same immutable encounter tables
used by the rules engine, including companions in multi-enemy formations.

| Act | Normal species | Elite species | Boss species |
| --- | --- | --- | --- |
| 1 | 6 | 2 | 1 |
| 2 | 8 | 4 | 1 |
| 3 | 9 | 3 | 1 |

Species can occur in more than one act or tier. Each selected entry shows its
act-scaled starting HP, artwork, base move sequence and possible formations.
Repeated species in a formation show a multiplier. Summons are described
separately: Root Heart's Sprout is a summoned companion, not a second boss.

Move previews use the real enemy planner in a separate temporary state. They
show baseline intents before accumulated buffs and combat statuses; current
battle intent can therefore differ. Previewing does not consume expedition RNG.
Encounter pool order, first-encounter handling and RNG calls remain compatible
with existing saves. These are this independent game's enemies and distributions;
they do not claim full original-game content or balance parity.

## Item coverage

The potion tab contains all six potion types and describes effect, target and
combat-use restrictions. The relic tab contains all 18 relics across three
pages, with their effects and a note that owned relics apply automatically.
Both reuse the gameplay catalog and existing procedural artwork. Descriptions,
filters and shared highlighted combat terms support English and Simplified Chinese.

## Validation for the published build

- 23 core rules/campaign checks pass in `evidence/standalone-core-checks.json`.
- 20 UI, localization, interaction and catalog checks pass in
  `evidence/reference-libraries-checks.json`, including all act/tier pools,
  move periods, immutable browsing and native form input dispatch.
- 64 offscreen renderer fixtures cover both languages, all nine enemy filters,
  selected potion/relic details and retained card/campfire previews. These are
  renderer checks, not human-played campaign evidence.
- Windows Computer Use verified the final isolated executable: L from title
  and expedition, enemy act/tier selection, boss/summon details, Fire Flask,
  relic pagination and Golden Idol, Escape and saved-map restoration.
  `evidence/reference-libraries-live-acceptance.json` records the scope and hashes.
- The main save and isolated test copy remain byte-for-byte equal to the
  pre-update backup. No new combat or full-campaign playthrough is claimed.
- The distribution independence audit passes; no original Steam game components
  are deployed. REA inspected the final authored assemblies; exact records and
  hashes are linked from `evidence/standalone-build-manifest.json` and
  `docs/standalone-mechanics-evidence.md`.
