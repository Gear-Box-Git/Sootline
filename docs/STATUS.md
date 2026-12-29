# Status

Read this first when resuming. Newest at the top.

## 2026-12-29
- Motion pass: the game was judged as film strips and camera numbers. Make them with `tools/clip.sh` and `tools/clip_read.py`. `--tour` photographs every alternate route.
- The chase camera has weight. The craft slides on screen when it steers, runs ahead under turbo, and is thrown by hits. Its spring gives the same view at 30, 60 and 144 Hz.
- Rockets leave slowly from the side rail and burn up to speed, so there is time to answer. See BALANCE.md.
- No unseen wall over a jump any more. Wreck hulls collide where they are drawn.
- Open: four in ten rockets still arrive in under .8 s, most from rivals close by.
- Open: the result card covers part of the craft in the finish shot, and something yellow crosses the lens there for a moment.
- Open: shimmer and popping were only looked for in strips at 4 to 10 pictures a second, not at full rate on a real graphics card.
- `RaceHost` runs every mode from curtain to flag: fly-by, countdown, grudges and radio on the HUD, lessons, goals, ghosts, pause, party duel, finish. It owns the running race. The front end only builds a `RaceRequest` and waits for `Done`.
- Stage a hosted race with `--mode race|duel|elimination|teams|timeattack|practice|party|partyduel|season N|seasonduel N`. Add `--shot`, `--soak N` or `--poke`. The full list is at the top of `RaceStage.cs`.
- Measured headless: a restart takes 11 to 22 ms. Eight season races in a row end at the same memory and node counts, with no orphans and nothing in use at exit.
- Measured with software rendering: a race at Flare Row compiles no shader pipeline after the start. A race at `sump1` still compiles one, not traced yet. Frame times on a real graphics card are not measured yet.
- Open: point `RaceHost.OpenPause` at `PauseMenu.Open` once the front end is merged, then delete `PauseFallback.cs`.
- Open: the season balance tables were not run again after The Long Haul's rival began to wait on the road.
- Front end in (`game/src/Ui`, `game/src/App`): boot, first run, main menu, season, parts, paint, grudges, map, results, duels, act breaks, endings, quick race, duel, time trial, practice, party, settings, pause menu. It uses the race host only through `RaceRequest` and `Done`.
- Look at any page: `tools/shot.sh out.png --screen hub`. Options: `--textscale 1.5`, `--night 7`, `--at 4`, and `RES=1720x720`. An unknown name prints the list.
- Test the menus: run the game with `--walk --quality 0 --events 3`. It presses real keys from a new save through season, free play and party. It ends with "walk passed" or an error.
- Open: with the stub race host, time trials save no ghost and grudges do not move. Both come with the race glue. The menus have not been run together with it. Pads have only been tried in code, not in the hand.
- Foundation in: core sim (handling, rockets, shield, slam, storm, water), first course Flare Row, Godot shell with split screen, Windows export.
- All first versions merged: craft art, world, water, effects, HUD, audio, rivals, meta rules, ten courses. A full race runs in the engine.
- Look pass done on all ten courses: dark wet road, engine light on road and sea, shaped flames, storm sky, one Sump sky with a low sun. Every look string in COURSES.md has a model. Not yet seen on a real graphics card.
- In progress: front end, race glue, look pass, handling and balance pass, Windows smoke test.
