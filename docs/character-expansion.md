# Researched character expansion

The independent game now lets you choose Ironclad, Silent, Regent, Necrobinder or
Defect. All gameplay, interface, descriptions and procedural illustrations are
authored under `standalone/`. Nothing in the running game loads the Steam library,
the retained original assembly, recovered source, Godot, original assets or REA.
REA and the retained snapshot are research and verification tools only.

## Content boundary

Research is pinned to v0.111.0, commit `41cef1ea`, and the original assembly SHA256
`0861bfa1df347538d932f22d580e75420f08082792eb914e53b4882764acdbe9`.
The original REA member inventory hit its metadata representation limit; its
partial output does not prove original method behavior. Individual source
observations, hashes and authored paraphrases are documented in
`research/characters-silent.md`, `research/characters-defect.md`,
`research/characters-regent-necrobinder.md`, and
`research/characters-colorless-dependencies.md`.

Each additional character has all 91 declared pool entries: four Basic,
20 Common, 38 Uncommon, 27 Rare and two Ancient. Five entries per character need
multiplayer allies. Each solo reward pool therefore has 80 ordinary eligible
cards; Ancient cards come from an authored cache event, and Basics start in the
deck. Generated cards and shared Colorless dependencies are included separately.
The catalogue contains 484 entries in total, including the existing 44-card
Ironclad set, generated cards, statuses and 65 Colorless cards.

There are 51 relics and 18 potions, including all 32 declared character relics,
the upgraded Defect starter Infused Core, and 12 character potions. Rewards and
shops respect character ownership. Infused Core is obtained by exchanging
Cracked Core in the cache event. The cache, rarity distribution, route layout,
encounters, global shared items and existing Ironclad content belong to this
independent campaign. They do not reproduce every original event or unlock rule.

Multiplayer is not implemented. Its entries are visible for reference and
explicitly rejected if placed in a solo hand. Cross-pool generation uses the
content available in this independent game: for example Colorless Splash can
reach its existing Ironclad set, not all 91 original Ironclad entries, and
Alchemize uses the available potion collection. Exact global pool parity remains
outside the completed content inventory.

## Playing

New Expedition opens character selection without replacing the current save.
Confirming starts the selected character. Profiles show starting HP, deck and
relic, with a shortcut to the character's cards. Existing saves continue as
Ironclad when they have no character field.

Combat displays Stars, Orb order and Focus, Osty's HP, and Doom. The engine owns
card availability and dynamic targeting. Both Energy and Stars must be available
before a card spends anything. Active discard choices, pile selections and
generated-card offers use a paged selection panel. Click or use `1`–`8`, arrow
keys and Enter. Escape pauses a pending choice; Save & Quit waits for its
checkpoint. The pending choice reopens on Continue.

Long card faces show a concise excerpt. Right-click for the full rules, including
current instance bonuses and keywords; the library has a Read Full Rules button.
The library filters by character and type. Camp comparisons use the same upgrade
eligibility as the engine. Eternal cards cannot be removed. Grimoire removal
rewards and The Hunt's additional card offers are explicit post-combat choices.
English and Simplified Chinese cover the new profiles, rules, items and controls.

## Continuation architecture

The engine stores the initial state of a decision and the card selections already
made. When a nested choice occurs, it checkpoints the visible choice and this
decision journal. Selection deterministically resumes the action from that
starting state using the recorded choices, so draws, active discards and automatic
plays follow their original call order. It publishes only the resulting state;
the input and background checkpoint writer never observe intermediate replay
states. No delegates, call stacks or UI object references are saved.

## Verification and remaining work

`evidence/character-content-metadata.json` checks all 364 declared pool entries
against reviewed specifications and verifies the retained source hashes. It
covers costs, upgrades, types, rarities, target hints and keywords; it does not
prove behavioral equivalence.

`evidence/fidelity-core-checks.json` records 73 passing checks,
including every implemented solo card/base-upgrade dispatch, real selectors,
invalid-action preservation, signed Focus and per-orb state, active discard/Sly,
Poison, duplicate plays, Forge history, Osty, Doom and Grimoire rewards. Twelve
seeded character policy runs reach defeat without stalls, with repeated exact
save/load checks. These are basic automated policies, not balance approval or
human-played campaign victories. Their outcomes are in
`evidence/character-campaign-policy.json`.

The updated five-suite behavior audit runs 962 source-derived scenarios: 596 fully asserted, 366 partially asserted, with zero assertion failures. Regent, Necrobinder and Colorless now have source-derived behavioral suites. Remaining phase, lifetime, ownership and native campaign work is detailed in [the remediation checklist](fidelity-remediation.md).

Published UI checks, renderer fixtures, native acceptance, REA artifacts and
independence evidence are linked by `evidence/standalone-build-manifest.json`.
Renderer and form-input checks are distinct from native interaction. The real
player save was backed up and hash-compared; its preservation evidence is
`evidence/character-expansion-player-preservation.json`.
