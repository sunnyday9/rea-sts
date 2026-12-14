# Visual identities and languages

The title and pause menus both offer Settings. Language choices are English
and 简体中文 (Simplified Chinese). Switching updates the visible interface
immediately, including an expedition in progress. Language is saved separately
from the run in `game/userdata/settings.json`. Existing run files keep their
stable card IDs, rules, random state and format.

## Reading the interface

- Each card has its own code-drawn illustration. Effect-family accent colors
  complement the Attack / Skill / Power label; the target is shown explicitly.
  Rarity appears as both a label and a border color. Status cards are labeled.
- Enemy species use distinct silhouettes and equipment. Intent symbols identify
  attacks, defense and other effects; the text retains the numeric details.
- Relics and potions have individual emblems. Potion shape, symbol and color
  distinguish their effects; hover for the name and description.
- Shared terms use bold text, color and an underline. Status badges use matching
  colors with abbreviated English or full Chinese labels. Hover cards or badges
  for explanations. Help → Combat terms provides the same glossary without
  needing an active status effect.

Simplified Chinese covers the menus, HUD, card names and both upgrade states,
enemy names and intents, relics, potions, events, choices and action feedback.
Microsoft YaHei UI supplies Chinese glyphs on Windows. Artwork remains generated
by the independent application, without original game assets.

## Verification

The subsequent smoother-play refactor deepened prepared text reuse, interaction
and checkpoints. Its current checks and native acceptance are documented in
`smoother-play.md`; the records below describe the earlier language-support build.

The published application passed five UI/content checks, including all 44 card
entries and upgrades, all 18 relics and six potions, enemy/intent translations,
dynamic messages, settings persistence and run invariance. Results are in
`evidence/ui-language-checks.json`.

Thirty offscreen fixtures cover both languages: menu, map, combat, rewards,
shop, rest, event, settings, glossary, five catalog pages and an enemy gallery.
The actual drawing routine rejects rich-text overflow in these fixtures. Images
and hashes are under `.verification/ui-languages-final/`. These are renderer
fixtures, separate from native desktop interaction.

Windows Computer Use also opened Settings in the published isolated package,
selected Chinese, closed and relaunched it, entered combat in Chinese and used
Bash to apply the highlighted 易伤 status. The pause menu switched that same
combat back to English. Its saved run bytes remained unchanged. Help opened the
colored glossary. Exact package hashes and scope are recorded in
`evidence/ui-language-live-acceptance.json`.

The core assembly is unchanged from the 23-check rules regression. The updated
package also passed `scripts/check-independence.ps1`; the UI changes introduce
no Steam or original-game dependency. This work does not claim a newly
human-played full campaign in both languages.
