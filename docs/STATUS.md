# Status

Read this first when resuming. Newest at the top.

## 2026-12-29
- Sound pass on real races. `tools/audio/cases.sh folder [case ...]` records whole races, duels, parties and pages in real time, one file per bus. `tools/audio/listen.py folder/works2.wav --pic out` reads them: balance over time, warnings against everything else in their own band, radio, hum, leaps, harshness, limiter. `tools/audio/repeat.py` shows how much each loop repeats itself. Run the Python with NumPy and SciPy (`/opt/tools/bvenv/bin/python` here).
- Seven's four notes (five, one, two, three) are the main theme. They open the title, call the last lap, ride over every last lap, and come back in the duel and all three endings.
- Over the Sump everything falls to near silence in the air and slams back on landing. Warnings have a bus of their own and do not fall with it.
- Open: the sound was judged by numbers and spectrograms. Nobody has listened to it on real speakers yet.
- Party review. `tools/walk.sh party2 party3 party4 controls` plays whole nights with made-up pads, keys and the mouse. They pull cables out, play the duel and compare the solo save files byte for byte. `controls` covers rebinding, one hand, full driving help and a mouse tour. Without names `tools/walk.sh` runs all 22.
- Party duels: `sootsim nights --cases 12 --races 8` plays 36 whole evenings. A duel follows 49 to 50% of races. The old number, 319 of 360, came from first races only.
- Count flashes with `--mode race --flash 3`. `--storm` adds a hit, burst or strike four times a second, `--calm` reduces flashes. Large flashes in the worst second, limit 3: one player 2, reduced 1. Four players: storm 0.
- Comfort switches for any staged race: `--textscale 1.5 --safe --calm --nosubs --assist steer+brake+auto`. Before this `--mode` ignored `--textscale`.
- Driving help was measured alone on `stacks2`, 60 s: steering help took a throttle-only drive from 54 to 76 m/s, braking help took a driver who never lifts from 2 wall hits to 0, automatic throttle drives with nothing pressed. Steering help alone still touches the walls.
- The finish card stands clear of the craft and the radio card stands under the goal card. The yellow lines across the finish shot were most likely sparks from craft ahead. They now fade before they reach the lens.
- HUD logic costs about 0.01 ms and no garbage per frame. A whole race makes 3.5 to 4.3 KB of garbage per frame, or one collection in three minutes. Measured headless, so drawing is not in it.
- The fourth quarter with three players shows the road, the order and the biggest debt.
- Open: pads were only injected as events. No real pad, no real vibration and no real shared keyboard has been tried.
- Open: `tools/shot.sh` only checks that the import folder exists. After a broken import run `godot --headless --path game --import`.
- Rules audit done: every rule, its proof and its verdict are in `docs/RULES_AUDIT.md`. The campaign is in `docs/reports/campaign.md`.
- Open: 13 of the 30 parts you can buy or win change nothing on the craft (main and second engines, coils, racks). `ReferenceTests` lists them. They need models and a mapping in `Outfit.cs`.
- Open: the race and season tables in `BALANCE.md` are older than the audit fixes. `reports/campaign.md` has the current numbers.
- Open: rivals in Unlicensed sometimes press into the wreck near 2,958 m on `sump2` until the rescue comes.
- `tools/walk.sh` plays the game through its own menus and the real races: 18 walks side by side, each with a user folder of its own. They cover all three endings, season two, duels won, lost, tied and walked away from, all part choices, shop, paint, restart, quit and return, three misses, damaged and newer saves, ghosts, practice, every kind of race in every class, and settings after a restart. A walk fails on a page that will not open, a page showing through another, a stray node, or any error, warning or leak at exit. Name one walk to run only that: `tools/walk.sh duels`.
- The solo pages were looked at in 1280x720, most of them also at 150% text, and the main ones at 21:9 and 16:10. `--screen hub,map,board --shot out.png` takes several pages in one go.
- The first race teaches the throttle during the countdown. Steering and air brake prompts end once the player does it. A prompt comes up three times in a race at most.
- Grudges and the season map show what decides the ending and how it stands.
- Motion pass: the game was judged as film strips and camera numbers. Make them with `tools/clip.sh` and `tools/clip_read.py`. `--tour` photographs every alternate route.
- The chase camera has weight. The craft slides on screen when it steers, runs ahead under turbo, and is thrown by hits. Its spring gives the same view at 30, 60 and 144 Hz.
- Rockets leave slowly from the side rail and burn up to speed, so there is time to answer. See BALANCE.md.
- No unseen wall over a jump any more. Wreck hulls collide where they are drawn.
- Open: four in ten rockets still arrive in under .8 s, most from rivals close by.
- Open: shimmer and popping were only looked for in strips at 4 to 10 pictures a second, not at full rate on a real graphics card.
- `RaceHost` runs every mode from curtain to flag: fly-by, countdown, grudges and radio on the HUD, lessons, goals, ghosts, pause, party duel, finish. It owns the running race. The front end only builds a `RaceRequest` and waits for `Done`.
- Stage a hosted race with `--mode race|duel|elimination|teams|timeattack|practice|party|partyduel|season N|seasonduel N`. Add `--shot`, `--soak N` or `--poke`. The full list is at the top of `RaceStage.cs`.
- Measured headless: a restart takes 11 to 22 ms. Eight season races in a row end at the same memory and node counts, with no orphans and nothing in use at exit.
- Measured with software rendering: a race at Flare Row compiles no shader pipeline after the start. A race at `sump1` still compiles one, not traced yet. Frame times on a real graphics card are not measured yet.
- `RaceHost.OpenPause` uses `PauseMenu.Open`. `PauseFallback.cs` is unused and can go.
- Open: the season balance tables were not run again after The Long Haul's rival began to wait on the road, nor after the finale began to ease faster.
- Open: the season balance tables were not run again after The Long Haul's rival began to wait on the road.
- Front end in (`game/src/Ui`, `game/src/App`): boot, first run, main menu, season, parts, paint, grudges, map, results, duels, act breaks, endings, quick race, duel, time trial, practice, party, settings, pause menu. It uses the race host only through `RaceRequest` and `Done`.
- Look at any page: `tools/shot.sh out.png --screen hub`. Options: `--textscale 1.5`, `--night 7`, `--at 4`, and `RES=1720x720`. An unknown name prints the list.
- Test the menus: run the game with `--walk --quality 0 --events 3`. It presses real keys from a new save through season, free play and party. It ends with "walk passed" or an error.
- Foundation in: core sim (handling, rockets, shield, slam, storm, water), first course Flare Row, Godot shell with split screen, Windows export.
- All first versions merged: craft art, world, water, effects, HUD, audio, rivals, meta rules, ten courses. A full race runs in the engine.
- Look pass done on all ten courses: dark wet road, engine light on road and sea, shaped flames, storm sky, one Sump sky with a low sun. Every look string in COURSES.md has a model. Not yet seen on a real graphics card.
- In progress: front end, race glue, look pass, handling and balance pass, Windows smoke test.
