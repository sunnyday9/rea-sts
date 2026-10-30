# Independent engine checks

From the `rea-sts` workspace root:

```powershell
$dotnet = '.\.tools\dotnet-9.0.320\dotnet.exe'
& $dotnet build standalone/Spire.Checks -c Release
& $dotnet standalone/Spire.Checks/bin/Release/net9.0/Spire.Checks.dll --report evidence/standalone-core-checks.json
```

The console has no test package dependencies. It exercises the real engine
through its public actions and controlled `GameState` fixtures. Test save files
stay under `.verification/` in the current workspace. It does not load the
recovered original assembly, original assets, native game runtime, or Steam.

Coverage includes observed starter mechanics, status arithmetic, block and
multi-hit/X-cost attacks, invalid target/energy no-spend behavior, exhaust/draw,
seed and save/load determinism including the next shuffle and random attack,
single-claim rewards, shop affordability/removal, rest choices, healing/potions,
path restrictions, three-boss progression, death, and every catalog card.

The twelve-seed policy sweep uses ordinary game actions without HP, damage, gold,
or deck injections. It checks for exceptions, illegal resource bounds, and
stalls. Its victory rate describes that simple policy on those seeds; losses
alone are not treated as engine defects or a complete balance verdict. Separate
controlled fixtures isolate act-transition correctness from combat balance.

The last run passed 23 checks and finished all twelve policy runs, with seven
victories and five defeats. Read the generated report for exact seeds/outcomes.
UI behavior and original-game parity require separate evidence.

The Vulnerable/intent regression first failed with expected HP 67 versus actual
73 in the opening encounter. Moving its expiration to after the enemy phase
made actual incoming damage match the displayed intent; this regression remains
in the suite.

After publishing the standalone application, run the static and isolated-launch
audit from PowerShell 7:

```powershell
.\scripts\check-independence.ps1
```

It requires the actual self-contained `game/` distribution and writes
`evidence/standalone-independence.json`. A missing distribution or failed
self-check is a failure, not a skipped success.
