# How the team works

Each builder owns some paths and changes only those. If you need a change elsewhere, make the smallest additive one and say so in your report.

| Area | Owns |
|---|---|
| Craft art | `tools/art/craft*`, `game/src/Craft`, `game/shaders/craft*`, `game/assets/models/craft`, `game/assets/textures/portraits` |
| World | `game/src/World` (except Water*, Sump*), `game/shaders/world*`, `tools/art/world*` |
| Water and Sump | `src/Sootline.Core/Sim/WaterField.cs`, `game/src/World/Water*`, `Sump*`, `game/shaders/water*`, `tools/art/sump*` |
| Effects and camera | `game/src/Fx`, `game/src/Race/ChaseCamera.cs`, `game/shaders/fx*` |
| HUD and input | `game/src/Hud`, `game/src/Input`, `game/assets/fonts` |
| Audio | `tools/audio`, `game/src/Audio`, `game/assets/audio` |
| Rivals | `src/Sootline.Core/Ai`, `tools/Sim` |
| Meta | `src/Sootline.Core/Meta` (grudges, season, parts, lines, saves) |
| Courses | `src/Sootline.Core/Courses`, `src/Sootline.Core/Track`, `tools/CourseMap` |
| Front end | `game/src/Ui`, `game/src/App` |
| Race glue | `game/src/Race` (except ChaseCamera): `RaceHost` joins a race to grudges, radio, prompts, pause, ghosts |
| Lead | docs, CI, integration |

## Working rules
- Read VISION, ARCHITECTURE, this file. Then look at the reference pictures in `/home/user/ref/*.jpg` (never commit them) if your work is visible or audible.
- Loop: build, run, **look at real frames**, critique against the vision like an art director, fix. Two or three honest rounds beat one. Never claim something you did not see or measure.
- The machine has 4 cores shared by many builders and software rendering. Use small captures (1280x720 or less), one at a time. Kill nothing you did not start. Do not leave processes running.
- C#: compact, typed, no per-frame garbage in race code, no warnings in Core. Comment the why.
- Original work only. No imitation of any existing game, brand or artist. Only permissively licensed fonts; add licence text and a CREDITS line.
- Work in your own worktree and branch. Commit often in plain messages ending with the two trailer lines from the latest commit. Do not push, merge or open PRs: the lead integrates. Rebase nothing.
- Before reporting: build passes, `dotnet test` passes if you touched Core, worktree committed.
- Report in under 250 words: branch name, what works (with evidence), what does not, changes outside your area, and what you would do next.
- Run tests with `dotnet test -c Release` (several times faster); while iterating, run only the affected tests with `--filter`.
- Do not start further agents.
