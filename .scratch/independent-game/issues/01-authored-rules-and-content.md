# Write the independent rules and content

Status: ready-for-agent
Progress: verified
Resolution: completed

Own code under `standalone/Spire.Core`, informed by observed mechanics.
Implement deterministic combat, branching three-act progression, cards/relics,
potions, rewards, shops, rests/upgrades, events, saves, victory and defeat.

## Acceptance

Real rules checks cover the core contracts and progression. The project links
only platform libraries and includes no recovered game code.

## Verification

23 real-core checks pass. Twelve ordinary-policy campaigns completed without
stalls (seven victories, five defeats). See `evidence/standalone-core-checks.json`.
