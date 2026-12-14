## Agent skills

### Issue tracker

Track work as local Markdown under `.scratch/`. Before creating, fetching,
or updating tickets, read `docs/agents/issue-tracker.md`.

### Triage labels

Use the five default triage roles. Before triaging tickets, read
`docs/agents/triage-labels.md`.

### Domain docs

Use one root `CONTEXT.md` and `docs/adr/`. Before exploring the project,
read `docs/agents/domain.md`.

## Independent game workflow

The user requires newly written game code with no original Steam game engine,
assemblies, resource packs, or art in its runtime. Implement under `standalone/`.
Build with `scripts/build.ps1`, which publishes only the independent projects
to `game/`. Root launchers open `game/ReaSpire.exe`.

Keep runtime content and saves under `game/`. Historical recovered code,
copied runtime files, and original-analysis evidence are research material;
exclude them from the standalone project references and deployment. Read
`docs/standalone-mechanics-evidence.md` before making fidelity claims.
