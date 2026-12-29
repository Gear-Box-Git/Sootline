# Balance

Measured 2026-12-29 after the balance pass on `work/rivals`. All drivers are autopilots, not people: "average" is skill .6, "good" is .8, "ace" is 1. No human has driven these numbers yet.
Every table can be made again with `dotnet run -c Release --project tools/Sim -- <command>`. Small samples move by a few points from seed to seed.

## Targets

| Target | Now |
|---|---|
| Under 20% of rockets arrive in under .8 s | 10 to 16% |
| An average player takes 1.5 to 3 hits in a 3-minute race on Normal | 2.4 in a season, 2.7 in a quick race, 3.4 with random feuds and friendships dealt out (`--grudges`) |
| An average player wins 55 to 65% of duels | 60% in seasons (29 of 48), 65% against every rival at every event |
| Scrap still matters in act 4 | a clean driver keeps 317 before the last event and 656 after it, was 1,752 |
| Lifting pays from Unsafe up | on all six road courses, not on water |
| Seven rivals can be told apart | 72% right after three races, chance is 14% |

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
| ace, no air brakes | +.5% (.1) | +.9% (.4) | +2.8% (1.9) | +4.0% (5.1) |
| ace, never lifts | -.3% (.1) | -.5% (1.7) | +.2% (4.6) | +2.6% (6.4) |
| ace, neither | +.3% (3.2) | +1.5% (6.2) | +5.4% (12.1) | +11.7% (14.8) |
| beginner, stick only | +.7% (1.9) | +2.3% (5.6) | +6.5% (10.1) | +11.8% (13.4) |

What never lifting costs, by course:

| Class | Flare Row | Hopper Lane | High Main | Long Acre | The Coil | Spillway | three Sump courses |
|---|--:|--:|--:|--:|--:|--:|--:|
| Unsafe | .8% | 1.6% | .9% | .1% | .3% | .4% | -1.2 to -.1% |
| Unlicensed | 3.4% | 11.1% | 3.5% | 2.0% | 4.1% | .2% | -1.4 to +.2% |

- Before the tighter bends, never lifting was about 1% faster on nearly every course.
- Long Acre and Spillway still pay little. On water lifting does not pay at all.
- Rated stays friendly: a beginner with the stick alone has two wall hits a race and loses under 1%.
- Winners take 168 to 184 s at Rated.

## Rivals (`batch --races 16 --grudges --difficulty all`, Rated, nine loops, 144 races a cell)

| Seven's mean place | Easy | Normal | Hard |
|---|--:|--:|--:|
| average | 2.2 | 4.3 | 5.3 |
| good | 1.4 | 2.2 | 3.3 |

Wins on Normal, 216 races, %: seven 16, nan 15, silas 13, latch 13, doc 12, quill 12, hob 10, vex 9. Quill wins 21 to 29% in the Works, Nan 21 to 33% in the Sump.
In all four classes without grudges (288 races) average Seven comes 4.1 on average. No failures, no rescues.

Wall hits a race over eight craft: 5.5 to 9.6 on road courses at Rated. Hopper Lane at Unlicensed has about 10, was 59 to 68. Dead Fleet at Unlicensed has 1.3. A swell threw craft wide there, and they pressed into the wrecks near 2,370 and 2,960 m. `spots` finds such places.

Hits on average Seven a race with `--grudges`: 1.75 slams, .9 rockets, .7 water walls. Without the lower slam rate it was 3.7 in all.

## Personalities (`who --races 16`, 144 races, Rated, Normal, no grudges)

Per three minutes, or the mean of the times it happened. Only things a player can see. Bold is the most, italic the least.

| Seen from outside | vex | doc | hob | silas | latch | quill | nan |
|---|--:|--:|--:|--:|--:|--:|--:|
| rockets fired | _1.84_ | 1.97 | 2.48 | 2.14 | **2.76** | 2.09 | 2.14 |
| rocket carried s | **39.2** | 24.1 | 19.2 | 24.1 | _16.1_ | 21.3 | 20.2 |
| rocket shot from m | **91.9** | 68.4 | 69.2 | 65.9 | _62.2_ | 70.4 | 69.0 |
| slams that hit | 1.13 | 0.33 | 2.08 | 0.43 | **4.75** | _0.33_ | 1.51 |
| slams | 2.46 | _1.24_ | 3.65 | 1.49 | **5.61** | 1.29 | 4.37 |
| shield raised | 1.17 | **6.13** | 3.52 | 1.19 | _0.87_ | 1.24 | 1.09 |
| shield seconds | 0.67 | **3.87** | 2.16 | 0.56 | _0.45_ | 0.73 | 0.61 |
| raised before impact s | 0.33 | **0.52** | 0.46 | _0.21_ | 0.27 | 0.37 | 0.36 |
| thrown back | 0.09 | 0.19 | 0.07 | **0.39** | 0.15 | _0.06_ | 0.11 |
| covered others | 0.01 | **0.16** | 0.07 | _0.00_ | _0.00_ | 0.01 | 0.01 |
| wall hits | 0.44 | _0.40_ | 0.44 | 0.55 | 0.45 | **0.58** | 0.45 |
| turn-offs taken | 1.48 | 1.16 | _1.00_ | **1.91** | 1.75 | 1.44 | 1.34 |
| turbo bursts | 13.3 | _12.8_ | 14.3 | 13.9 | **15.1** | 13.5 | 13.2 |
| turbo burst s | 0.73 | **0.78** | _0.69_ | 0.73 | 0.70 | 0.73 | 0.74 |
| in someone's way s | 45.5 | 44.5 | 44.1 | **48.5** | 43.8 | _41.2_ | 42.1 |
| beside someone s | 37.4 | 42.1 | **43.2** | 39.0 | _32.9_ | 38.5 | 37.7 |
| charge kept s | 2.47 | 2.48 | _1.52_ | 2.65 | 3.25 | **3.89** | 2.60 |
| charge passed | 2.68 | 2.63 | _0.00_ | **3.22** | 2.34 | 2.47 | 3.01 |
| charge grounded | 0.74 | 0.85 | **3.14** | _0.55_ | 0.78 | 0.70 | 0.84 |
| air s | 8.44 | 8.27 | 8.62 | 7.70 | 7.64 | **8.63** | _7.06_ |
| hits on whoever hit them | **0.79** | _0.23_ | 0.43 | 0.28 | 0.74 | 0.23 | 0.41 |
| eased off with someone behind s | 13.3 | 14.3 | _11.8_ | **14.6** | 12.6 | 13.1 | 13.4 |
| swings of the tail | 2.33 | 2.09 | _1.87_ | **2.54** | 2.23 | 2.28 | 1.93 |
| walls of water raised | 1.07 | _0.38_ | 0.47 | 0.71 | 2.09 | 0.46 | **2.63** |

Blind test: hide the names and guess each rival back from this table.

| Races watched | All | vex | doc | hob | silas | latch | quill | nan |
|--:|--:|--:|--:|--:|--:|--:|--:|--:|
| 1 | 49% | 56% | 74% | 31% | 54% | 65% | 44% | 24% |
| 3 | 72% | 87% | 90% | 73% | 71% | 83% | 44% | 58% |
| 6 | 85% | 98% | 97% | 90% | 84% | 93% | 57% | 79% |

Before the change Vex was named 36% of the time after three races and Silas 55%. Now 87% and 71%.
Quill is the weakest here, at 44%. The table does not know which course it looks at, and Quill shows himself in the Works, by winning and by holding charges longest.

How to know them:
- **Vex** carries a rocket for 40 s and fires from 90 m. She spends it on a feud or the leader.
- **Doc** has the shield up most and covers others.
- **Hob** never passes a charge. He grounds it at once.
- **Silas** throws rockets back at the last moment, takes every turn-off and swings his tail after a pass.
- **Latch** lands more than twice the slams of anyone else.
- **Quill** keeps a charge longest, then hands it on. Hardly ever slams.
- **Nan** throws up walls of water at sea. Only Latch comes close.

Traces (`race works3 rated --seed 5 --grudges --log` and the same on `sump2`):

```
silas  30.73 Hob fires a Hound at him    32.08 shield up   32.17 thrown back, .09 s later
hob    81.65 warned   82.77 struck   84.84 grounds it, Doc is caught in it
quill   5.13 struck   10.52 holds it over five seconds, then passes to Doc
latch  69.73 one slam, two hit, and Seven goes into the wall at 69.90
vex    87 to 118 s: four rockets, all at Seven
nan    2.05, 8.40 and 35.30 walls of water. The first two hit Latch and Vex
```

## Rockets (`threat --races 5`, ten courses)

Time from launch to arrival. The warning starts at the launch, so this is all the time there is to answer.

| Class | Rocket | Fired | Arrivals | Under .4 s % | Under .6 s % | Under .8 s % | Median s | 10th percentile s | Hit % of arrivals | Hit % of fired | Not the target % | Shot from m (p10, median) |
|---|---|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|
| Rated | Slug | 655 | 323 | 3 | 4 | 13 | 1.02 | 0.73 | 61 | 30 | 18 | 44, 63 |
| Rated | Hound | 439 | 365 | 1 | 1 | 10 | 1.13 | 0.80 | 63 | 52 | 1 | 32, 52 |
| Overdue | Slug | 604 | 267 | 2 | 6 | 16 | 1.05 | 0.73 | 66 | 29 | 23 | 45, 66 |
| Overdue | Hound | 409 | 326 | 2 | 3 | 10 | 1.17 | 0.80 | 59 | 47 | 3 | 33, 53 |
| Unsafe | Slug | 600 | 265 | 2 | 6 | 13 | 1.07 | 0.77 | 67 | 29 | 20 | 44, 63 |
| Unsafe | Hound | 432 | 358 | 3 | 5 | 13 | 1.17 | 0.75 | 62 | 51 | 4 | 33, 54 |
| Unlicensed | Slug | 589 | 232 | 3 | 6 | 15 | 1.03 | 0.72 | 61 | 24 | 21 | 43, 64 |
| Unlicensed | Hound | 383 | 308 | 3 | 3 | 11 | 1.18 | 0.80 | 59 | 48 | 3 | 34, 54 |

- Under .8 s it was 36 to 47%. A shooter on turbo closes fast, so rivals now judge the seconds a shot leaves, not the metres.
- Fire is not weak: about six in ten arrivals hit, as before. Of the slugs fired at Rated 30% hit, was 36. Hounds 52%, was 49.
- About one slug in five is met by someone it was not aimed at. That craft gets no warning.

## Parts

Speed is still the stat that counts most in lap time. Grip, Pick-up and Turbo are worth little. A quarter of Speed reaches top speed (`Tuning.EngineShare`).
Good parts of acts 2 to 4 now cost 300 to 460. Act 1 prices did not change.

## Duels (`duels --races 30`, Normal, average hands, % won)

Seven has the parts that fourth place on every night would have paid for.

| Event | vex | doc | hob | silas | latch | quill | nan | All |
|---|--:|--:|--:|--:|--:|--:|--:|--:|
| 3 Loose cargo | 53 | 86 | 70 | 56 | 73 | 70 | 76 | 69 |
| 4 Return to sender | 66 | 73 | 73 | 56 | 40 | 73 | 86 | 67 |
| 5 Last one pays | 40 | 86 | 83 | 56 | 33 | 83 | 70 | 64 |
| 6 Live wires | 30 | 73 | 70 | 46 | 80 | 40 | 80 | 60 |
| 7 Two to a wire | 50 | 70 | 86 | 60 | 73 | 43 | 83 | 66 |
| 8 Hold your nerve | 63 | 76 | 80 | 63 | 76 | 36 | 80 | 68 |
| 9 Lights out | 50 | 63 | 86 | 36 | 50 | 50 | 63 | 57 |
| 10 Bad water | 60 | 76 | 86 | 73 | 70 | 80 | 30 | 68 |
| 12 Wall to wall | 56 | 76 | 83 | 83 | 90 | 96 | 26 | 73 |
| 13 Flat calm, they said | 60 | 76 | 86 | 50 | 80 | 80 | 26 | 65 |
| 14 Old scores | 53 | 93 | 90 | 43 | 56 | 76 | 80 | 70 |
| 15 Permit night | 40 | 60 | 83 | 40 | 50 | 43 | 90 | 58 |
| All | 51 | 76 | 81 | 55 | 64 | 64 | 66 | 65 |

Easy and Hard were run with nearly the same skill numbers: 89% and 31%.
Hob is the easy one, Vex and Silas the hard ones. Quill is hard in Lights Out and Nan at sea.
With the race skill it was 83% at event 3 and 42 to 50% from event 12.

## Seasons (`season --seasons 24`, Normal)

Whole seasons through real races: event courses, event rival skill, grudges and parts carried on.

| Style | Feuds % | Allies % | Balanced % | Races | Misses | Duels (range) | Duels won % | Hits on Seven a race | Scrap spent + left |
|---|--:|--:|--:|--:|--:|--:|--:|--:|--:|
| average, sells parts | 8 | 37 | 54 | 25.9 | 10.8 | 2.0 (0-6) | 60 | 2.4 | 3,208 + 558 |
| rough, fits parts | 100 | 0 | 0 | 22.9 | 7.5 | 5.6 (3-7) | 71 | 3.3 | 2,578 + 943 |
| clean, returns parts | 0 | 91 | 8 | 25.5 | 10.7 | .4 (0-2) | 55 | 1.5 | 2,782 + 656 |
| rough, then clean from event 10 | 4 | 66 | 29 | 23.3 | 8.0 | 5.4 (3-7) | 72 | 2.9 | 2,849 + 650 |
| good, sells parts | 12 | 16 | 70 | 19.8 | 3.9 | 1.9 (0-5) | 76 | 2.4 | 3,073 + 765 |

Average Seven, 12 seasons: Easy 18.2 races and 2.2 misses, Hard 34.0 races and 21.8 misses. Hard is hard: most of act 4 is passed by Marl signing.
First try, average hands: 91 to 100% in events 1 to 4, 29 to 75% in 5 to 14 apart from the bells, 12% on Permit Night, 0% on The Long Haul (3 tries).

Scrap in hand after shopping, and how many useful parts are still out of reach:

| After event | 4 | 8 | 12 | 14 | 15 | 16 |
|---|--:|--:|--:|--:|--:|--:|
| clean | 30, 6.0 | 85, 5.6 | 171, 1.4 | 241, .5 | 317, .2 | 656, 0 |
| average | 65, 6.2 | 75, 5.7 | 124, 1.4 | 229, 1.0 | 321, .5 | 558, .1 |

The shopper buys whatever is worth most in lap time and stops when nothing better is left. It never buys a second part to swap for another zone, as a person would.

## Knobs

| To change | Edit |
|---|---|
| How much a bend asks | `Tuning.YawHigh`, `AirBrakeYaw`; cost of a mistake: `WallScrub`, `WallGrind` |
| Quick race level | `RivalProfile.Level(Difficulty)` |
| Season level | `SeasonEvent.RivalSkill`, mapped by `RivalProfile.Level(float, Difficulty)` |
| Endings | `MetaRules.CoolBelow`, `LetGoFloor`, `RaceSwing` |
| Time to answer a rocket | `Tuning.RocketDrop`, `SlugBurn`, `HoundBurn`, `ReflectBurn`; how close rivals fire: `RivalPilot.Fight` |
| Number of duels | `MetaRules.DuelRest`, `DuelAt` |
| How close a rival fires | the seconds in `RivalPilot.GoodShot` |
| How often rivals slam | the chance in `RivalPilot.GoodSlam` and `GoodWall` |
| Who does what | `RivalProfile.All`. `Range`, `Waves`, `Vengeance` and `Showman` set the visible habits |
| How hard duels are | `MetaRules.DuelSkill`, one number an act |
| Prices | `PartList.All`. `Balance.Economy` checks them |
