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
- Rules audit done: every rule, its proof and its verdict are in `docs/RULES_AUDIT.md`. The campaign is in `docs/reports/campaign.md`.
- Open: 13 of the 30 parts you can buy or win change nothing on the craft (main and second engines, coils, racks). `ReferenceTests` lists them. They need models and a mapping in `Outfit.cs`.
- Open: the race and season tables in `BALANCE.md` are older than the audit fixes. `reports/campaign.md` has the current numbers.
- Open: rivals in Unlicensed sometimes press into the wreck near 2,958 m on `sump2` until the rescue comes.
- Open: the lost-controller pause was only read in code. Nobody has pulled out a real pad.
- `tools/walk.sh` plays the game through its own menus and the real races: 18 walks side by side, each with a user folder of its own. They cover all three endings, season two, duels won, lost, tied and walked away from, all part choices, shop, paint, restart, quit and return, three misses, damaged and newer saves, ghosts, practice, every kind of race in every class, and settings after a restart. A walk fails on a page that will not open, a page showing through another, a stray node, or any error, warning or leak at exit. Name one walk to run only that: `tools/walk.sh duels`.
- The solo pages were looked at in 1280x720, most of them also at 150% text, and the main ones at 21:9 and 16:10. `--screen hub,map,board --shot out.png` takes several pages in one go.
- The first race teaches the throttle during the countdown. Steering and air brake prompts end once the player does it. A prompt comes up three times in a race at most.
- Grudges and the season map show what decides the ending and how it stands.
- Open: during the countdown the radio card covers part of the goal card. Pads have still only been tried in code.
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
- `RaceHost.OpenPause` uses `PauseMenu.Open`. `PauseFallback.cs` is unused and can go.
- Open: the season balance tables were not run again after The Long Haul's rival began to wait on the road, nor after the finale began to ease faster.
- Open: point `RaceHost.OpenPause` at `PauseMenu.Open` once the front end is merged, then delete `PauseFallback.cs`.
- Open: the season balance tables were not run again after The Long Haul's rival began to wait on the road.
- Front end in (`game/src/Ui`, `game/src/App`): boot, first run, main menu, season, parts, paint, grudges, map, results, duels, act breaks, endings, quick race, duel, time trial, practice, party, settings, pause menu. It uses the race host only through `RaceRequest` and `Done`.
- Look at any page: `tools/shot.sh out.png --screen hub`. Options: `--textscale 1.5`, `--night 7`, `--at 4`, and `RES=1720x720`. An unknown name prints the list.
- Test the menus: run the game with `--walk --quality 0 --events 3`. It presses real keys from a new save through season, free play and party. It ends with "walk passed" or an error.
- Foundation in: core sim (handling, rockets, shield, slam, storm, water), first course Flare Row, Godot shell with split screen, Windows export.
- All first versions merged: craft art, world, water, effects, HUD, audio, rivals, meta rules, ten courses. A full race runs in the engine.
- Look pass done on all ten courses: dark wet road, engine light on road and sea, shaped flames, storm sky, one Sump sky with a low sun. Every look string in COURSES.md has a model. Not yet seen on a real graphics card.
- In progress: front end, race glue, look pass, handling and balance pass, Windows smoke test.
