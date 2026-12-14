# Random paths for each act and expedition

Status: ready-for-agent
Progress: completed
Resolution: completed

Replace the fixed map topology with seeded branching paths and variable room
placement. Each act and new random seed should produce a different route;
replaying a seed remains deterministic. All generated rooms must be reachable
and lead to the boss, with shelter and opportunities available. Preserve the
current map in existing saves, RNG and checkpoint continuity. Draw and enforce
the same stored connections. Publish the independent game and preserve saves.

## Answer

Published seeded per-act topology with explicit stored connections, variable room
placement, reachability and boss-path checks, and compatibility with older maps.
New expeditions prepare a fresh random seed while explicit seeds remain repeatable.
Route tests and native entry through a connected node pass in the current character
build. Existing player save and settings remain byte-identical. The earlier route
turn's native attempt was interrupted; current native evidence is scoped in
`evidence/character-expansion-live-acceptance.json`.
