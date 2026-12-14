# Card library and campfire upgrade comparison

Status: ready-for-agent
Progress: verified
Resolution: completed

Expose every catalog card in a browseable library, including base/upgraded
comparisons and card-type filters. At a campfire, selecting an upgrade opens a
before/after comparison; only explicit confirmation spends the rest choice.
Cancellation and browsing preserve the run and random state. Support English
and Simplified Chinese, with meaningful tests and native published-window QA.

## Verification

23 core checks, 16 UI/checkpoint checks and 38 bilingual renderer fixtures pass.
Native acceptance verified the title library without an expedition, selection,
pagination and status filtering, plus Chinese camp comparison, read-only
selection/cancellation and confirmation of exactly one chosen upgrade.

See `docs/card-previews.md`, `evidence/card-previews-checks.json` and
`evidence/card-previews-live-acceptance.json`.
