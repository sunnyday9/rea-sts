# Enemy, potion and relic reference libraries

Status: ready-for-agent
Progress: completed
Resolution: completed

Add library tabs for enemies, potions and relics alongside cards. Enemies are
filtered by act and normal/elite/boss encounter, derived from the same encounter
tables used in play. Show act-scaled health, base move cycles, encounter groups
and summoned companions. Item libraries show every potion/relic, its artwork,
effect and relevant usage/target information. Browsing must not mutate a run or
RNG. Preserve saves and English/Simplified Chinese support; verify native UI.

## Answer

Published four-tab libraries with shared encounter definitions, act/tier enemy
filters, baseline moves and formations, all six potions and all 18 relics.
English and Simplified Chinese are supported. Final checks: 23 core, 20 UI,
64 renderer fixtures, isolated dependency audit and native Windows navigation.
The player's main save and tested copy remain byte-identical to the backup.
See `docs/reference-libraries.md` and
`evidence/reference-libraries-live-acceptance.json` for scope and evidence.
