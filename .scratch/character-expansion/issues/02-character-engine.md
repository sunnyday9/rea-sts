# Character identity and complete character mechanics

Status: ready-for-agent
Progress: in progress
Blocked by: 01-complete-source-inventory.md for unverified rules

Add character identity, starter configurations, scoped content pools and saved
combat resources. Implement the researched per-character mechanics and card
effects, including real player choices rather than automatic leftmost choices.
Do not expose unfinished cards as functioning rewards. Verify effects/upgrades,
turn ordering, invalid-action preservation and mid-combat save continuations.

## Comments

2026-10-30: Published all four solo character engines, resource states, scoped
rewards/shops, generated cards, character relic/potion hooks, Ancient cache access,
Grimoire removals and real card choices with deterministic checkpoint continuation.
All eligible base/upgrade handlers dispatch without silent fallbacks; unsupported
multiplayer entries explicitly reject solo play. The core passes 46 checks.
Focused semantics and nested continuation tests pass; exhaustive source-derived
ordering and cross-effect parity still require issue 04. This ticket remains
open until that behavioral validation resolves the remaining fidelity uncertainty.

2026-10-30 continuation: corrected shared debuff notifications, Seeking Edge's
single stack, Oblivion's delayed old-stack trigger/checkpoint/expiry, and
Conqueror's stacked duration. 73 engine checks now pass. Genetic Algorithm's
permanent-deck and save/reload expectations are asserted in the behavioral suite.
The remaining 366 partial scenarios and full native campaigns keep this open.
