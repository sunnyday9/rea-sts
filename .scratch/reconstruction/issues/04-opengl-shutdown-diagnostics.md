# Classify OpenGL effect and shutdown diagnostics

Status: needs-triage
Progress: observed during interactive validation; original-build comparison pending

The reconstructed game completed an Ironclad encounter, rewards, and fresh-process
resume using the OpenGL compatibility renderer. The heal effect logged that
particle sub-emitters are unsupported. Application shutdown then emitted native
renderer RID/shader/texture allocation leak diagnostics.

## Evidence

`evidence/raw/runtime-play.log`: the particle warning begins at line 183;
native renderer shutdown errors begin at line 260. No managed gameplay error
was observed after initialization metadata restoration.

## Next investigation

Compare equivalent isolated original-assembly and rebuilt-assembly sessions
under OpenGL and the original renderer configuration. Determine whether the
shutdown diagnostics are inherited engine/game behavior or recovery-specific,
then address the responsible cleanup or renderer configuration.

## Acceptance

Classify the diagnostics with baseline evidence and verify any resulting fix.
