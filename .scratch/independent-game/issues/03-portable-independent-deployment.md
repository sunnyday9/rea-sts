# Package and prove a Steam-independent game

Status: ready-for-agent
Progress: verified
Resolution: completed

Publish the authored game and platform runtime under `game/`. Root launchers
must point only to its executable. Exclude the historical engine, assemblies,
PCK and artwork. Saves must stay inside this deployment.

## Acceptance

A copied deployment passes self-check with external .NET paths invalidated;
static reference/file audit finds no original game files; native desktop
validation operates the independent executable.

## Verification

The latest published package passed the managed-reference and original-file
audit, then passed self-check from an isolated copy with external .NET lookup
invalidated. The same copy passed one native encounter and save/resume. See
`evidence/standalone-independence.json` and `evidence/standalone-live-acceptance.json`.
