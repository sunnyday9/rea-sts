# Write the independent interface and procedural art

Status: ready-for-agent
Progress: verified
Resolution: completed

Own native Windows interface, drawn from code, consuming the independent core.
Include playable menus, campaign screens, combat targets, card/pile/deck views,
intents, rewards, shop and upgrade choices, local persistence and clear feedback.

## Acceptance

A real desktop session completes an encounter, claims rewards and resumes a save.

## Verification

The isolated published game completed its first encounter through Windows
Computer Use, claimed gold and a card, saved and quit, then restored the same
state after relaunch. See `evidence/standalone-live-acceptance.json` for the exact
scope. Four offscreen drawing fixtures were inspected separately.
