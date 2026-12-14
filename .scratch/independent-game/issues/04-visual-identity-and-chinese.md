# Distinct visuals, shared terms and Simplified Chinese

Status: ready-for-agent
Progress: verified
Resolution: completed

Give cards, enemy species, relics and potions recognizable visual identities.
Emphasize shared mechanics in descriptions, badges and tooltips. Add Settings
from the title and pause menus with persistent English / Simplified Chinese
selection, applying immediately without changing the current run.

## Acceptance

Both languages cover menus, cards, enemies, items, events and feedback. CJK
text wraps legibly. Settings survive relaunch under game/userdata. Existing
rules and saves remain compatible. Render both languages and exercise the
settings and translated combat through the real published window.

## Verification

Five UI/content checks pass. Thirty renderer fixtures cover both languages,
including the card catalog and enemy gallery. Live desktop checks verified
Settings from both menus, Chinese persistence after relaunch, translated combat
and Vulnerable, switching the same run back to English without changing its
save bytes, and the shared-term glossary. The unchanged core retains its passing
23-check baseline; the new deployment passed the independence audit.

Evidence: `evidence/ui-language-checks.json`,
`evidence/ui-language-live-acceptance.json`, and
`.verification/ui-languages-final/render-manifest.json`.
