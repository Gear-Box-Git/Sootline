# Status

Read this first when resuming. Newest at the top.

## 2026-12-29
- Front end in (`game/src/Ui`, `game/src/App`): boot, first run, main menu, season, parts, paint, grudges, map, results, duels, act breaks, endings, quick race, duel, time trial, practice, party, settings, pause menu. It uses the race host only through `RaceRequest` and `Done`.
- Look at any page: `tools/shot.sh out.png --screen hub`. Options: `--textscale 1.5`, `--night 7`, `--at 4`, and `RES=1720x720`. An unknown name prints the list.
- Test the menus: run the game with `--walk --quality 0 --events 3`. It presses real keys from a new save through season, free play and party. It ends with "walk passed" or an error.
- Open: with the stub race host, time trials save no ghost and grudges do not move. Both come with the race glue. The menus have not been run together with it. Pads have only been tried in code, not in the hand.
- Foundation in: core sim (handling, rockets, shield, slam, storm, water), first course Flare Row, Godot shell with split screen, Windows export.
- All first versions merged: craft art, world, water, effects, HUD, audio, rivals, meta rules, ten courses. A full race runs in the engine.
- In progress: front end, race glue, look pass, handling and balance pass, Windows smoke test.
