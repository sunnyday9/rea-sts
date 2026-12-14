# Playable, editable Slay the Spire 2 reconstruction

Target: the user's installed Slay the Spire 2 v0.111.0, Steam build 24724944.
Workspace: `F:\rea-sts`.

## Outcome

Recover editable managed game logic, build it locally, and run the rebuilt
assembly with a separate copy of the installed game's engine and resources.
Keep the installed game and its saves intact.

## Approach

1. Use REA to establish artifact identity, metadata, and analysis limitations.
2. Use ILSpy to recover a C# project from the original managed assembly.
3. Repair decompiler artifacts while retaining the game's generated Godot bindings.
4. Build against the original bundled dependencies using a local .NET SDK.
5. Stage and launch the rebuilt assembly in an isolated local runtime.
6. Verify startup and representative gameplay; record untested coverage explicitly.

Packed resources and native engine libraries initially remain supplied by the
local installation. Fully editable Godot scenes and assets are a separate scope.

## Acceptance

- The recovered C# project compiles from source.
- A repeatable build/run workflow uses local tools and separate runtime files.
- The rebuilt assembly reaches the game's interactive interface.
- Save isolation is established before gameplay validation.
- Documentation distinguishes REA facts, decompiler recovery, build checks,
  runtime observations, and remaining fidelity gaps.
