> Historical evidence for the rejected recovered-runtime approach. This does not validate the independently written game under standalone/. See standalone-mechanics-evidence.md for the active implementation.

# Reconstruction evidence

## Selected target

- Installation: `D:\SteamLibrary\steamapps\common\Slay the Spire 2`.
- Steam application: 2868840; installed build: 24724944; branch: public-beta.
- Shipped release metadata: v0.111.0, commit 41cef1ea.
- Assembly: `data_sts2_windows_x86_64/sts2.dll`, 9,757,184 bytes.
- Assembly SHA256: `0861bfa1df347538d932f22d580e75420f08082792eb914e53b4882764acdbe9`.
- Module MVID: `73b63ee0-6c0a-47bb-b0d1-b21f6d94222e`.

## REA observations

REA 6.8.0 runs through the project-local Node 24.22.1 runtime.

| Inspection | Evidence ID | Result |
| --- | --- | --- |
| Managed artifact identity | `ev_e404a49c43c8c6cdade054256faf2976195e0f59e47621114d7012513bf41169` | PE/CLI, x64, CIL, .NET 9; identity coverage complete |
| Selected StrikeIronclad members | `ev_03c117a82828d35a65ca06f604d373a818ab3fea0424e44196fccfce3ba3d2b2` | Partial: 64 MiB metadata representation limit; methods were not fully examined |
| PCK inspection | `ev_3da8c94bbae961f0bf33bff92f0ce5b55ec6468fc15302285922e3bf58fc0b98` | Complete container-entry inventory; no integrity contradictions |

The PCK is format 3, declares Godot 4.5.1 and 15,890 files, and has SHA256
`c60f672ee7804e6aefa1e19a582fa1c80b126a7b0eef4d084d3abf110df2eab7`.
Its inventory contains 15,891 occurrences including the root artifact;
all reported occurrence hash checks are verified. The pack is 1,990,705,700 bytes.

Raw output is retained locally in `evidence/raw/`: `sts2-artifact.json`,
`strike-summary.json`, `strike-evidence.json`, `pck-summary.json`, and
`pck-evidence.json`. Reproduce identity and pack inspection with
`scripts/inspect-target.ps1`; each run uses a fresh evidence directory.

These static observations do not establish execution, gameplay fidelity,
decoded scene behavior, or a buildable recovered project.

## Source recovery

ILSpy 9.1.0.7988 recovered 3,538 C# files under `src/sts2/`, including the
game's generated Godot script bindings and shipped XML documentation comments.
This is decompiler output, not the original development repository.

REA establishes artifact identity and analysis boundaries. ILSpy supplies the
high-level C# recovery. Build and runtime verification are separate evidence.

The build uses the Microsoft .NET SDK and direct references to the installed
application dependencies, avoiding a second pass of Godot source generation.
Compiler helper repairs are described in `compiler-helper-recovery.md`.

## Runtime separation

`runtime/Slay the Spire 2` is a separate file copy of the installed game.
Only its copy of `sts2.dll` is replaced by the build script.
`runtime-config/override.cfg` selects the custom user-data directory
`REA-STS2-v0.111.0`. The launcher passes the existing `--force-steam off`
option; recovered `NGame.InitializePlatform` skips Steam initialization,
and `SaveManager.ConstructDefault` therefore selects local storage.

Godot 4.5.1's [project settings loader](https://github.com/godotengine/godot/blob/4.5.1-stable/core/config/project_settings.cpp#L640-L648)
loads `override.cfg` beside an exported executable after its PCK settings.
Runtime validation confirmed files under the dedicated user-data directory
and logged that Steam initialization was skipped.

## Verified build and runtime results

- Full recovered-project build: 0 errors, 70 warnings. Subsequent incremental
  builds are successful. Warnings include retained asynchronous fire-and-forget
  calls, unused members, and source/module initialization annotations.
- Static-initialization audit: 5,821 stable game types matched the original,
  no unmatched stable types; six `BeforeFieldInit` bits restored. Compiler
  generated types with changed identities are counted separately in the audit.
- Headless startup regression: reproduced Darv's initialization failure before
  metadata restoration, then reached the main-menu marker with no logged errors
  after restoration (`scripts/check-startup.ps1`).
- Serializer compatibility: five fixtures spanning all five regenerated
  contexts have matching typed values and exact serialized JSON versus the
  original assembly (`scripts/check-serializers.ps1`). These are bounded fixtures.
- Interactive desktop validation: main menu, Ironclad selection, new run, map,
  a complete three-turn Nibbit encounter, card draw/discard/reshuffle, energy,
  damage, block, Vulnerable, enemy turns, victory, Burning Blood healing,
  gold reward, and a card reward were exercised through Windows computer use.
  Strike dealt 6 damage normally and 9 after Bash; 5 block reduced an incoming
  12-damage attack to 7 HP loss. Victory healed HP from 67 to 73; collecting
  rewards raised gold from 99 to 113 and deck size from 10 to 11.
- Original save/settings integrity: all 252 snapshotted non-log files match
  their pre-validation SHA256 values, with no added or removed files.
- Fresh-process resume: after saving and exiting, closing the application,
  and launching again, Continue loaded `FinishedCombat` for `NIBBITS_WEAK`.
  The completed-combat checkpoint restored 73 HP and the pending rewards
  (14 gold plus a card choice). The checkpoint is before reward collection.
  A captured resume screen is saved as `evidence/resume-verified.png`.

Runtime logs are retained under `evidence/raw/`. The OpenGL compatibility
renderer reports an unsupported particle sub-emitter warning during the heal
effect; gameplay continued. On closing that interactive session, native OpenGL
renderer RID/shader/texture leak errors were logged. Their origin relative to
the original build is unclassified; local issue 04 tracks baseline comparison.
No managed gameplay exception was observed after initialization restoration.
Full campaigns, all characters/cards/events,
multiplayer, controllers, other renderers, and exact seed parity have not been
validated. Scenes, textures, audio and the native engine remain packed/supplied
by the installed game.

The initial SDK extraction on F: failed with an I/O error; Windows reported
that volume as requiring repair. The verified SDK was initially extracted to
`%LOCALAPPDATA%\rea-sts\dotnet-9.0.320`. At the user's request, a complete
workspace copy is now installed at `F:\rea-sts\.tools\dotnet-9.0.320`, and
project scripts use that copy. No drive repair was attempted.
Git on this volume also required the repository-local
`windows.appendAtomically=false` compatibility setting. A local source backup
containing all 3,538 C# files was created at
`C:\Users\Zixuan Zhou\AppData\Local\rea-sts\source-backup-20261028-005740`.

Authored scripts/docs/tools/tests pass whitespace checks. The recovered source
retains ILSpy's trailing whitespace formatting; a whole-tree whitespace check
reports those generated-code lines.

## Tools and upstream documentation

- [REA managed-code analysis](https://github.com/morluto/rea/blob/main/docs/managed-code-analysis.md).
- [REA Godot PCK inventory](https://github.com/morluto/rea/blob/main/docs/godot-pck.md).
- [ILSpy 9.1 release](https://github.com/icsharpcode/ILSpy/releases/tag/v9.1).
- [.NET 9 release manifest](https://builds.dotnet.microsoft.com/dotnet/release-metadata/9.0/releases.json).
