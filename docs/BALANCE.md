# Balance

Measured 2026-12-29. All drivers are autopilots, not people: "average" is skill .6, "good" is .8, "ace" is 1. No human has driven these numbers yet.
Every table can be made again with `dotnet run -c Release --project tools/Sim -- <command>`.

## Handling (`handling`)

| Class | Stick to 90% nose rate | to 90% path rate | Flat-out radius | Full air-brake radius | 6 m sideways: settled | overshoot | 10 deg wall hit: speed kept |
|---|--:|--:|--:|--:|--:|--:|--:|
| Rated | .30 s | .55 s | 101 m | 68 m | 1.6 s | 1.0 m | 53% |
| Overdue | .30 s | .55 s | 135 m | 86 m | 1.8 s | 1.2 m | 48% |
| Unsafe | .27 s | .52 s | 189 m | 108 m | 2.0 s | 1.5 m | 42% |
| Unlicensed | .28 s | .52 s | 272 m | 141 m | 2.7 s | 1.9 m | 35% |

Race time against a clean ace, all nine loops, two races each. Wall hits per race in brackets.

| Driver | Rated | Overdue | Unsafe | Unlicensed |
|---|--:|--:|--:|--:|
| ace, no air brakes | +.3% (.1) | +1.0% (1.1) | +2.6% (2.6) | +3.7% (5.3) |
| ace, never lifts | -.4% (.4) | -.7% (1.5) | -.8% (3.2) | -.8% (5.7) |
| ace, neither | -.2% (1.3) | +.2% (3.8) | +2.5% (9.0) | +7.3% (16.2) |
| beginner, stick only | +.6% (.7) | +1.4% (3.2) | +2.8% (7.2) | +7.7% (38.2) |

- Rated is forgiving: a beginner with the stick alone finishes with under one wall hit a race.
- Air brakes are worth 4 s a race at Unsafe and 5 s at Unlicensed.
- **Lifting is the weak half.** With air brakes in use, never lifting is still slightly faster on average. It costs time only on Hopper Lane (+8.4% at Unlicensed). Tighter bends would fix this better than less yaw.
- Laps are 55 to 61 s at Rated. Winners take 168 to 183 s.

## Rivals (`batch --races 24 --grudges`, Rated, 216 races a row)

| Seven | Easy | Normal | Hard |
|---|--:|--:|--:|
| average: mean place, wins | 2.4, 43% | 4.6, 10% | 5.8, 3% |
| good: mean place, wins | 1.3, 85% | 2.2, 44% | 3.4, 23% |

A second set of 432 races on Hard gave average Seven 5.6 and 4%.

Wins on Normal %: quill 24, nan 14, vex 12, doc 12, silas 11, seven 10, hob 9, latch 7. Quill wins 38 to 46% in the Works, Nan 25 to 50% in the Sump.
Spread from first to last on Normal: 6.2 s (Spillway) to 11.5 s (The Coil). High Main 7.0 s. No failures and no resets at Rated. At Unsafe and Unlicensed Burnoff still has a reset every few races.
Hopper Lane has 24 to 31 wall hits a race over eight craft, three times any other loop.

Allies, 40 races each on Long Acre, Spillway and Hopper Lane: 0 slams on Seven at -3, against 141, 137 and 94 from strangers. Stray rockets: 4, 14 and 7, against 69, 99 and 73.

## Rockets (`threat --races 4`, ten courses)

Time from launch to arrival. The warning starts at the launch, so this is all the time there is to answer.

| Class | Rocket | Arrivals | Under .4 s % | Under .6 s % | Under .8 s % | Median s | 10th percentile s | Hit % |
|---|---|--:|--:|--:|--:|--:|--:|--:|
| Rated | Slug | 330 | 1 | 8 | 37 | 0.88 | 0.62 | 64 |
| Rated | Hound | 317 | 5 | 13 | 40 | 0.90 | 0.52 | 58 |
| Overdue | Slug | 254 | 3 | 12 | 44 | 0.83 | 0.55 | 70 |
| Overdue | Hound | 269 | 4 | 14 | 38 | 0.95 | 0.48 | 60 |
| Unsafe | Slug | 248 | 5 | 15 | 47 | 0.82 | 0.52 | 60 |
| Unsafe | Hound | 263 | 5 | 11 | 42 | 0.85 | 0.60 | 55 |
| Unlicensed | Slug | 238 | 5 | 15 | 42 | 0.87 | 0.50 | 65 |
| Unlicensed | Hound | 239 | 5 | 15 | 36 | 0.98 | 0.53 | 59 |

Before, rockets left at full speed: medians were .27 to .30 s for slugs and .38 to .55 s for hounds, and 92 to 94% of slugs came in under .8 s.
The price, in `batch --races 10 --grudges` at Rated: about 15% fewer hits, 15% fewer overtakes and 35% fewer wrecks. Race times and average Seven's mean place (3.7) did not move.

## Parts

Race time saved by +6% of one stat, at Rated, before this change: Speed 5.2%, Pick-up .09%, Grip .05%, Turbo .02%. By act 4 Vex had +11% Speed and Hob -7.5%.
A quarter of Speed now reaches top speed (`Tuning.EngineShare`). The card still says "Speed +6%", which now means engine strength.
Grip, Pick-up and Turbo remain worth very little in lap time.

## Seasons (`season --seasons 24`, Normal)

Whole seasons through real races: event courses, event rival skill, grudges and parts carried on. The held-back rival at the end of The Long Haul is not simulated.

| Style | Feuds % | Allies % | Balanced % | Races | Misses | Duels (range) | Duels won % |
|---|--:|--:|--:|--:|--:|--:|--:|
| average, sells parts | 25 | 20 | 54 | 24.6 | 9.4 | 3.6 (1-6) | 48 |
| rough, fits parts | 100 | 0 | 0 | 22.6 | 7.0 | 5.6 (4-8) | 53 |
| clean, returns parts | 0 | 91 | 8 | 23.6 | 8.1 | .8 (0-2) | 33 |
| rough, then clean from event 10 | 8 | 45 | 45 | 23.8 | 8.5 | 6.1 (4-8) | 46 |
| good, sells parts | 20 | 16 | 62 | 19.2 | 3.4 | 2.6 (1-5) | 67 |

Before: average 95% feuds with 10 duels and 35 races, rough 100% with 12.1 duels, clean 65% feuds and no allied ending for anyone (20 seasons each).
A player who stays rough to the end always gets the feud ending. One who changes half way almost never does. Clean players see few duels, by design.

Average Seven, 12 seasons: Easy 17.2 races and 1.2 misses, Hard 30.8 races and 16.8 misses.

First-try success, average hands: 91 to 100% in events 1 to 4, 33 to 79% in 5 to 15 apart from the two bells, 20% on The Long Haul (2.9 tries). The bells were met every time, with 6% to spare.
Scrap: about 3,900 a season for average hands, of which 3,300 was spent.

## Knobs

| To change | Edit |
|---|---|
| How much a bend asks | `Tuning.YawHigh`, `AirBrakeYaw`; cost of a mistake: `WallScrub`, `WallGrind` |
| Quick race level | `RivalProfile.Level(Difficulty)` |
| Season level | `SeasonEvent.RivalSkill`, mapped by `RivalProfile.Level(float, Difficulty)` |
| Endings | `MetaRules.CoolBelow`, `LetGoFloor`, `RaceSwing` |
| Time to answer a rocket | `Tuning.RocketDrop`, `SlugBurn`, `HoundBurn`, `ReflectBurn`; how close rivals fire: `RivalPilot.Fight` |
| Number of duels | `MetaRules.DuelRest`, `DuelAt` |
