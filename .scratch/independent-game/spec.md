# Independently written playable reconstruction

The user's clarification supersedes the earlier recovered-assembly approach.
Build a fresh implementation informed by investigation evidence. Its executable,
rules, presentation, content definitions, and saves must work without an original
Steam game, its engine, resource pack, managed assemblies, or art.

## Architecture

- `standalone/Spire.Core`: newly authored deterministic rules and content.
- `standalone/Spire.App`: newly authored Windows interface and procedural art.
- `standalone/Spire.Checks`: rules and progression regression checks.
- `game/`: self-contained deployment including Microsoft platform runtime.
- `game/userdata/`: saves; paths relative to the executable.

## Acceptance

- Build/publish references only authored projects and the Microsoft framework.
- Direct launcher opens the new executable, with no Steam library reads.
- A detached deployment starts with external .NET paths invalidated.
- A complete three-act run supports combat, map choices, rewards, shops, events,
  rest/upgrade, death/victory, and persistence.
- Tests cover observed starter mechanics, illegal actions, save determinism,
  consumables, content behavior, and campaign transitions.
- Native desktop play verifies a real encounter and save/resume.
- Content scope and differences from the original are stated plainly.
