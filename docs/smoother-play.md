# Smoother play: architecture and verification

The user selected presentation, interaction and checkpoints, in that order,
after reviewing the visual architecture report. The checkpoint policy is
responsive play with a visible pending state and completion before quitting.

## Implementation

`BilingualText` owns combat-term recognition, font metrics, fitting and drawing.
It reuses up to 256 prepared layouts and 128 raster surfaces, with an eight
million pixel budget (about 32 MB of pixel data). Language, dimensions, font
metrics, DPI and render scale participate in reuse; surfaces are disposed when
evicted. Native drawing and renderer fixtures use the same interface. Static
modal panels repaint on input, tooltip, feedback or checkpoint transitions;
minimized windows skip timer paints.

`PlayInteraction` owns the active overlay order, targeting, feedback, tooltip
dwell and allowed potion targets. Keyboard and mouse are adapters to the same
transitions. A committed decision clears its targeting prompt. Fire Flask
offers living enemies; healing and other self potions offer self-use when
allowed. Escape returns through Settings → Pause and Glossary → Help. Painted
hit actions are consumed or invalidated synchronously so queued input cannot
reuse a previous hand or click through a newly opened modal.

`ExpeditionCheckpoints` captures an immutable `ExpeditionCheckpoint` before
returning from a decision, then performs ordered atomic writes on one worker.
It retains the newest pending snapshot, never shares live mutable state with
the writer, and exposes pending/error state. Failed replacement preserves the
previous file and retains a snapshot for retry. Save & Quit waits for the final
write while blocking additional decisions; a failed flush keeps the game open.
The policy and forced-termination limit are recorded in
[ADR 0001](adr/0001-responsive-checkpoints.md).

These are deep modules: the interface is the test surface. Layout, transition
and checkpoint knowledge have locality, and each module gives leverage to its
existing callers without speculative graphics or storage adapters.

## Measurements

Both samples use warmed 1280×800 application-owned bitmap rendering, 80 frames
per scene after 15 warmups. They exclude desktop composition and end-to-end
input latency. Managed allocation counts exclude native GDI allocations.

| Sample | Before | After |
| --- | ---: | ---: |
| Chinese combat managed allocation / redraw | 149,309 B | 26,066 B |
| Chinese glossary managed allocation / redraw | 295,856 B | 10,520 B |
| Chinese combat median redraw | 14.77 ms | 15.22 ms |
| Chinese glossary median redraw | 28.41 ms | 25.54 ms |
| Foreground save work, p95 | 16.84 ms synchronous save | 0.17 ms capture/enqueue |

Allocation reductions are approximately 83% and 96% for these two scenes.
Frame timings vary: the final combat sample is similar to, and slightly slower
than, the baseline. This is not a sustained FPS improvement claim. Checkpoint
enqueue timings exclude filesystem completion; the final flush was checked
separately. Complete samples and inspected hashes are in
`evidence/architecture-performance.json`.

Reproduce the current measurements with:

```powershell
.\game\ReaSpire.exe --profile-performance --report F:\rea-sts\.verification\performance.json
```

## Checks and native acceptance

- 23 rules/persistence checks pass against the changed core, including exact
  save/load RNG continuation and the bounded ordinary-policy campaign sweep.
- 12 UI/checkpoint checks pass: bilingual content, bounded reuse, language and
  DPI invalidation, targeting/overlay sequences, queued stale input, valid potion
  targets, immutable capture, overlapping requests, flush, failure and retry.
  Checkpoint tests use the real filesystem, including a locked destination.
- All 30 English/Chinese renderer fixtures pass fitting checks. Representative
  Chinese combat output was visually inspected after the raster-cache change.
- The final copied distribution passes the external-.NET-disabled independence
  check and REA inspection of the new assemblies.
- Windows Computer Use resumed an older independent save in an isolated copy,
  used Fire Flask, checked healing choices and cancellation, resolved a Strike,
  verified the cleared targeting prompt and delayed tooltip, switched to Chinese
  through Settings, saved and quit, then relaunched and resumed the exact state.
  Potions were explicitly added to this controlled test save; it is not an
  earned-inventory or full-campaign playthrough claim. Main saves were untouched.

Exact native scope and hashes are in `evidence/smoother-play-live-acceptance.json`.
The renderer and automated checks are separate from that native session.
