# REA STS2 reconstruction

Editable C# recovered from the locally installed Slay the Spire 2 v0.111.0.
The project rebuilds the managed game logic and stages it with a separate copy
of the original native engine and packed resources.

The recovered project compiles. Interactive validation covered an Ironclad
combat victory, rewards, and resume after restarting the application.
Full campaign and content fidelity remain unverified.
The tested OpenGL path has particle-effect and shutdown diagnostics recorded
in the evidence report and local issue 04.

## Build and run on Windows

From PowerShell in this directory:

```powershell
.\scripts\bootstrap-tools.ps1
.\scripts\stage-runtime.ps1
.\scripts\run.ps1
```

The game is ready to play: double-click `Play Slay the Spire 2.lnk` or
`Play.cmd` in this folder to launch the installed build immediately.
After editing source, close the game and run `scripts/run.ps1` to rebuild
and launch.

The default installation path is
`D:\SteamLibrary\steamapps\common\Slay the Spire 2`. For another location,
pass `-InstallationPath` to `stage-runtime.ps1`. Staging verifies the source
assembly against the recovered version before copying it.

REA, Node, and the isolated .NET SDK are installed under this workspace's
`.tools/` directory. The SDK is at `.tools/dotnet-9.0.320`; project scripts
select it explicitly. See `INSTALLATION_PATHS.md` for the current paths.

`run.ps1` builds the C# project, copies the output into the staged runtime,
and launches with Steam disabled and separate saves. Use `-SkipBuild` to
launch the current staged build. The custom save directory on Windows is
`%APPDATA%\REA-STS2-v0.111.0`.

To compile without launching:

```powershell
.\scripts\build.ps1
```

Use the build script when editing: it restores six original initialization
metadata flags that C# decompilation does not preserve automatically.

Validation commands (run the startup check while the game is closed):

```powershell
.\scripts\check-serializers.ps1
.\scripts\check-startup.ps1
```

## Editing

The project is `src/sts2/sts2.csproj`. Game systems are under
`src/sts2/MegaCrit/sts2/Core/`; for example:

- `Models/Cards/StrikeIronclad.cs`: attack cost, damage, and upgrade behavior.
- `Models/Characters/Ironclad.cs`: starting HP, gold, deck, and relics.
- `Combat/CombatManager.cs`: combat and turn orchestration.
- `Commands/CreatureCmd.cs`: damage and block operations.

Edit a source file, close the staged game, and run `scripts/run.ps1` again.
The packed scenes, textures, audio, and native libraries are initially retained
from the local installation; they are not recovered as an editable Godot asset
project by this workflow.

## Evidence and work tracking

Read `docs/reconstruction-evidence.md` for target identity, REA results,
recovery boundaries, and validation status. Local tickets live under
`.scratch/reconstruction/`. Agent skill configuration lives in
`docs/agents/` and can be edited directly.

REA is available through `scripts/rea.ps1`; this project uses its CLI without
modifying Codex's global MCP configuration. Tools, runtime copies, raw evidence,
and build output stay out of Git.

The setup uses `AGENTS.md`, local Markdown tickets, the default triage roles,
and a single-context documentation layout. Skills such as triage, to-tickets,
and to-spec read this configuration when invoked.
