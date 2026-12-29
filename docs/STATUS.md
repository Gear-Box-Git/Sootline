# Status

Read this first when resuming. Newest at the top.

## 2026-12-29
- Party review. Test whole nights with `--walk --quality 0 --party 2|3|4|all`. It presses pads, keys and the mouse, pulls cables out, plays the duel, and compares the solo save files byte for byte. `all` adds rebinding, one hand, full driving help and a mouse tour.
- Count flashes with `--mode race --flash 3`, plus `--storm` for a hit, burst or strike four times a second and `--calm` for reduced flashes. Large flashes in the worst second, limit 3. One player: natural lightning 0, storm 3, storm reduced 3 at half the rise in brightness. Four players: storm 1, reduced 0.
- HUD logic costs about 0.01 ms and no garbage per frame. A whole race makes 3.5 to 4.3 KB of garbage per frame, or one collection in three minutes. Measured headless, so drawing is not in it.
- The fourth quarter with three players shows the road, the order and the biggest debt.
- Open: pads were only injected as events. No real pad, no real vibration and no real shared keyboard has been tried.
- Open: a storm of hits on one player sits right at the flash limit.
- Open: `tools/shot.sh` only checks that the import folder exists. After a broken import run `godot --headless --path game --import`.
- `RaceHost` runs every mode from curtain to flag: fly-by, countdown, grudges and radio on the HUD, lessons, goals, ghosts, pause, party duel, finish. It owns the running race. The front end only builds a `RaceRequest` and waits for `Done`.
- Stage a hosted race with `--mode race|duel|elimination|teams|timeattack|practice|party|partyduel|season N|seasonduel N`. Add `--shot`, `--soak N` or `--poke`. The full list is at the top of `RaceStage.cs`.
- Measured headless: a restart takes 11 to 22 ms. Eight season races in a row end at the same memory and node counts, with no orphans and nothing in use at exit.
- Measured with software rendering: a race at Flare Row compiles no shader pipeline after the start. A race at `sump1` still compiles one, not traced yet. Frame times on a real graphics card are not measured yet.
- `RaceHost.OpenPause` uses `PauseMenu.Open`. `PauseFallback.cs` is unused and can go.
- Open: the season balance tables were not run again after The Long Haul's rival began to wait on the road.
- Front end in (`game/src/Ui`, `game/src/App`): boot, first run, main menu, season, parts, paint, grudges, map, results, duels, act breaks, endings, quick race, duel, time trial, practice, party, settings, pause menu. It uses the race host only through `RaceRequest` and `Done`.
- Look at any page: `tools/shot.sh out.png --screen hub`. Options: `--textscale 1.5`, `--night 7`, `--at 4`, and `RES=1720x720`. An unknown name prints the list.
- Test the menus: run the game with `--walk --quality 0 --events 3`. It presses real keys from a new save through season, free play and party. It ends with "walk passed" or an error.
- Open: with the stub race host, time trials save no ghost and grudges do not move. Both come with the race glue. The menus have not been run together with it. Pads have only been tried in code, not in the hand.
- Foundation in: core sim (handling, rockets, shield, slam, storm, water), first course Flare Row, Godot shell with split screen, Windows export.
- All first versions merged: craft art, world, water, effects, HUD, audio, rivals, meta rules, ten courses. A full race runs in the engine.
- Look pass done on all ten courses: dark wet road, engine light on road and sea, shaped flames, storm sky, one Sump sky with a low sun. Every look string in COURSES.md has a model. Not yet seen on a real graphics card.
- In progress: front end, race glue, look pass, handling and balance pass, Windows smoke test.
