# Deepen presentation, interaction and checkpoints

Status: ready-for-agent
Progress: verified
Resolution: completed

The user selected all three architecture candidates, in order: bilingual
presentation, gameplay interaction, then checkpoint ownership. They selected
responsive play with ordered background checkpoint writes, visible pending
status, and completion before Save & Quit.

## Acceptance

Measure warmed rendering and managed allocations before/after. Keep English
and Chinese layouts correct with bounded reuse. Exercise targeting, cancellation,
overlay return, valid potion choices and transient feedback through the same
interaction interface used by native input. Capture immutable save snapshots,
serialize writes, preserve newest-state ordering, surface write failures and
retry, and wait on close without discarding failed pending saves.

Preserve independent deployment, existing saves and run/RNG behavior. Validate
real native input in addition to automated rules and persistence checks.

## Verification

Published build passes 23 core checks, 12 UI/checkpoint checks and 30 bilingual
renderer fixtures. Native acceptance verified valid potion choices, targeting
feedback, hover dwell, menu return, Chinese switching and exact checkpoint
resume after Save & Quit. The final package passed independence and REA checks.

The measured Chinese combat redraw allocation fell from 149,309 B to 26,066 B;
frame timings varied and do not establish a sustained FPS improvement. Capture
and enqueue p95 was 0.17 ms, with final filesystem completion checked separately.

See `docs/smoother-play.md`, `evidence/architecture-performance.json`,
`evidence/architecture-ui-checks.json` and
`evidence/smoother-play-live-acceptance.json`.
