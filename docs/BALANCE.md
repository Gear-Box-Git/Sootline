# Balance

Handling and quick races were measured 2026-12-29. Rivals, rockets, duels and seasons were measured again 2026-12-30. All drivers are autopilots, not people: "average" is skill .6, "good" is .8, "ace" is 1, "beginner" in seasons is .35. No human has driven these numbers yet.
Every table can be made again with `dotnet run -c Release --project tools/Sim -- <command>`. Small samples move by a few points from seed to seed.

## Targets

| Target | Now |
|---|---|
| Under 20% of rockets arrive in under .8 s | 9 to 15% |
| Whoever a rocket reaches was warned | 98 to 100% of bystanders hit by a slug, was none |
| Missed goals a season, average player | Easy 1.0, Normal 3.8, Hard 8.2. Wanted: 1, 4 to 5, 8 to 10 |
| Missed goals a season, good player | Easy .3, Normal 1.3, Hard 3.0. Wanted: about 1 on Normal, 3 to 4 on Hard |
| Grudge duels a season, average play | 3.4 on Normal and Hard, 2.0 on Easy. Wanted: 3 to 6 |
| An average player takes 1.5 to 3 hits in a 3-minute race on Normal | 2.4 in a season, 2.7 in a quick race, 3.4 with random feuds and friendships dealt out (`--grudges`) |
| An average player wins 55 to 65% of duels | 65% in seasons (53 of 81), 65% against every rival at every event |
| Scrap still matters in act 4 | a clean driver keeps 299 before the last event and 683 after it |
| Lifting pays from Unsafe up | on all six road courses, not on water |
| Seven rivals can be told apart | 81% right after three races, chance is 14% |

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

Wall hits a race over eight craft: 5.5 to 9.6 on road courses at Rated. Hopper Lane at Unlicensed has about 10, was 59 to 68. Dead Fleet at Unlicensed has 3.4 in the new water, was .4. The other Sump races have 0 to 4. `spots` finds such places.

Hits on average Seven a race with `--grudges`: 1.75 slams, .9 rockets, .7 water walls. Without the lower slam rate it was 3.7 in all.

## Personalities (`who --races 16`, 144 races, Rated, Normal, no grudges)

Per three minutes, or the mean of the times it happened. Only things a player can see. Bold is the most, italic the least.

| Seen from outside | vex | doc | hob | silas | latch | quill | nan |
|---|--:|--:|--:|--:|--:|--:|--:|
| rockets fired | 2.00 | 2.18 | 2.44 | 2.35 | **2.73** | 2.22 | _1.98_ |
| rocket carried s | **39.5** | 21.9 | 20.0 | 19.3 | _15.2_ | 21.2 | 18.7 |
| rocket shot from m | **91.8** | 70.2 | 69.0 | 67.8 | _62.3_ | 72.1 | 69.3 |
| slams that hit | 1.02 | _0.36_ | 2.23 | 0.60 | **5.19** | 0.42 | 1.62 |
| slams | 2.34 | _1.34_ | 3.91 | 1.54 | **5.75** | 1.45 | 4.42 |
| shield raised | 1.22 | **5.60** | 3.50 | 1.15 | _0.82_ | 1.32 | 1.18 |
| shield seconds | 0.70 | **3.47** | 2.11 | 0.54 | _0.41_ | 0.76 | 0.66 |
| raised before impact s | 0.33 | **0.48** | 0.43 | _0.19_ | 0.27 | 0.36 | 0.35 |
| thrown back | 0.13 | 0.16 | _0.08_ | **0.43** | 0.13 | 0.15 | 0.17 |
| covered others | 0.02 | 0.09 | **0.10** | 0.01 | 0.01 | _0.00_ | _0.00_ |
| wall hits | 0.57 | 0.47 | _0.39_ | **0.69** | 0.39 | 0.54 | 0.47 |
| turn-offs taken | 1.52 | 1.16 | _1.01_ | **1.92** | 1.74 | 1.40 | 1.38 |
| turbo bursts | 13.4 | 12.6 | 14.1 | 14.4 | **14.8** | _5.1_ | 13.6 |
| turbo burst s | 0.73 | 0.78 | _0.70_ | 0.70 | 0.70 | **2.11** | 0.75 |
| in someone's way s | 47.6 | 46.1 | 43.0 | **47.8** | 44.2 | 42.2 | _39.2_ |
| beside someone s | 39.2 | 41.0 | **42.0** | 39.6 | _34.3_ | 37.3 | 36.0 |
| charge kept s | 2.57 | 2.34 | _1.61_ | 2.60 | 2.85 | **3.45** | 2.66 |
| charge passed | 2.58 | 2.79 | _0.00_ | **3.02** | 2.63 | 2.57 | 2.61 |
| charge grounded | 0.65 | 0.89 | **3.28** | _0.55_ | 0.78 | 0.72 | 0.88 |
| air s | 8.38 | 8.18 | 8.09 | 8.06 | 7.67 | **8.56** | _6.93_ |
| hits on whoever hit them | 0.83 | _0.19_ | 0.42 | 0.34 | **0.91** | 0.29 | 0.43 |
| eased off with someone behind s | 14.2 | 14.1 | _12.0_ | **14.6** | 13.1 | 12.9 | 12.8 |
| swings of the tail | 2.49 | 2.07 | _2.01_ | **2.70** | 2.28 | 2.15 | 2.10 |
| walls of water raised | 1.12 | _0.42_ | 0.57 | 0.66 | 2.13 | 0.50 | **2.60** |

Blind test: hide the names and guess each rival back from this table.

| Races watched | All | vex | doc | hob | silas | latch | quill | nan |
|--:|--:|--:|--:|--:|--:|--:|--:|--:|
| 1 | 62% | 51% | 75% | 37% | 69% | 77% | 89% | 38% |
| 3 | 81% | 67% | 89% | 70% | 85% | 93% | 99% | 63% |
| 6 | 92% | 84% | 98% | 86% | 96% | 98% | 100% | 86% |

Quill was the weakest, named 44% of the time after three races. Now 99%.
He saves his whole tank and burns it in one go on the straightest road of the lap: 5 bursts of 2.1 s, where the others make 13 to 15 of about .7 s. His mean place did not move.
Vex (67%), Nan (63%) and Hob (70%) are now the hardest to name. Vex is taken for Silas, Nan for Silas or Latch, Hob for Doc.

How to know them:
- **Vex** carries a rocket for 40 s and fires from 90 m. She spends it on a feud or the leader.
- **Doc** has the shield up most and covers others.
- **Hob** never passes a charge. He grounds it at once.
- **Silas** throws rockets back at the last moment, takes every turn-off and swings his tail after a pass.
- **Latch** lands more than twice the slams of anyone else.
- **Quill** makes one long burn a lap, with a flame you can see from far off. Keeps a charge longest, then hands it on. Hardly ever slams.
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

## Rockets (`threat --races 8`, ten courses)

Time from launch to arrival, and who was warned. "Bystander" is anyone the rocket reached who was not its target.

| Class | Rocket | Fired | Arrivals | Under .4 s % | Under .6 s % | Under .8 s % | Median s | 10th percentile s | Hit % of arrivals | Hit % of fired | Not the target % | Shot from m (p10, median) | Warnings a rocket | Bystanders: no warning % | warned under .4 s % | median warning s |
|---|---|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|
| Rated | Slug | 999 | 455 | 2 | 4 | 14 | 1.03 | 0.75 | 61 | 27 | 17 | 43, 62 | 1.24 | 1 | 17 | 0.78 |
| Rated | Hound | 698 | 585 | 0 | 0 | 9 | 1.22 | 0.80 | 54 | 45 | 0 | 32, 52 | 1.31 | 0 | 0 | 0.85 |
| Overdue | Slug | 999 | 453 | 2 | 4 | 11 | 1.07 | 0.77 | 57 | 26 | 16 | 44, 66 | 1.20 | 0 | 20 | 0.85 |
| Overdue | Hound | 636 | 515 | 0 | 0 | 11 | 1.20 | 0.78 | 58 | 47 | 1 | 32, 50 | 1.34 | 16 | 66 | 0.32 |
| Unsafe | Slug | 976 | 427 | 2 | 6 | 14 | 1.05 | 0.72 | 59 | 26 | 20 | 43, 64 | 1.15 | 0 | 20 | 0.77 |
| Unsafe | Hound | 701 | 555 | 0 | 0 | 10 | 1.28 | 0.80 | 60 | 47 | 0 | 33, 57 | 1.26 | 0 | 50 | 0.42 |
| Unlicensed | Slug | 948 | 372 | 1 | 3 | 15 | 1.10 | 0.73 | 52 | 20 | 22 | 45, 67 | 1.03 | 2 | 15 | 0.78 |
| Unlicensed | Hound | 675 | 530 | 0 | 0 | 10 | 1.15 | 0.80 | 63 | 50 | 1 | 34, 53 | 1.26 | 0 | 22 | 0.67 |

- Every tick a rocket works out who is in its path: each craft is carried on along its own road to the moment the rocket draws level. Whoever is close enough gets the ring and the sound, person or rival. One warning a rocket for each craft.
- About one slug in five still meets someone it was not aimed at. Before, none of them were warned. Now 0 to 2% are not.
- 15 to 20% of those bystanders have under .4 s, because they steer into the path late. The median has .8 s.
- A slug gives 1.0 to 1.2 warnings, so false alarms are few.
- A rocket now slides past whoever is beside the launch rail for its first .35 s (`Tuning.RocketArm`). Nobody can be warned of that.
- Hounds reach a bystander in under 1 in 100 arrivals. The three bystander columns for Hounds rest on a handful of cases.
- Rivals use the same warning, so they block more: 20 to 27% of slugs fired hit, was 24 to 30%. Hounds 45 to 50%.

## Parts

Speed is still the stat that counts most in lap time. Grip, Pick-up and Turbo are worth little. A quarter of Speed reaches top speed (`Tuning.EngineShare`).
Good parts of acts 2 to 4 now cost 300 to 460. Act 1 prices did not change.

## Duels (`duels --races 30`, Normal, average hands, % won)

Seven has the parts that fourth place on every night would have paid for.

| Event | vex | doc | hob | silas | latch | quill | nan | All |
|---|--:|--:|--:|--:|--:|--:|--:|--:|
| 3 Loose cargo | 53 | 86 | 70 | 56 | 73 | 73 | 76 | 70 |
| 4 Return to sender | 66 | 73 | 73 | 56 | 40 | 83 | 86 | 68 |
| 5 Last one pays | 40 | 86 | 83 | 53 | 33 | 80 | 70 | 63 |
| 6 Live wires | 30 | 73 | 70 | 43 | 80 | 43 | 80 | 60 |
| 7 Two to a wire | 50 | 70 | 86 | 60 | 73 | 46 | 80 | 66 |
| 8 Hold your nerve | 63 | 76 | 76 | 63 | 76 | 33 | 76 | 66 |
| 9 Lights out | 50 | 63 | 86 | 26 | 50 | 20 | 63 | 51 |
| 10 Bad water | 60 | 76 | 86 | 73 | 70 | 86 | 30 | 69 |
| 12 Wall to wall | 56 | 76 | 83 | 83 | 90 | 96 | 13 | 71 |
| 13 Flat calm, they said | 60 | 76 | 86 | 43 | 80 | 86 | 20 | 64 |
| 14 Old scores | 53 | 93 | 90 | 46 | 56 | 76 | 80 | 70 |
| 15 Permit night | 40 | 60 | 83 | 43 | 53 | 46 | 90 | 59 |
| All | 51 | 76 | 81 | 54 | 64 | 64 | 63 | 65 |

In seasons an average player wins 91% on Easy and 45% on Hard.
Hob is the easy one, Vex and Silas the hard ones. Quill is hard in Lights Out and Nan at sea.
With the race skill it was 83% at event 3 and 42 to 50% from event 12.

## Seasons (`season --seasons 24`)

Whole seasons through real races: event courses, event rival skill, grudges and parts carried on. "Was" is the number of misses before this pass, from 12 seasons a row on Easy and Hard and for beginners.

| Difficulty | Style | Feuds % | Allies % | Balanced % | Races | Misses | was | Signed through | Duels (range) | Duels won % | Hits on Seven a race | Scrap spent + left |
|---|---|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|
| Easy | average, sells parts | 20 | 45 | 33 | 17.0 | 1.0 | 2.2 | 0.0 | 2.0 (0-4) | 91 | 1.8 | 3069 + 820 |
| Easy | good, sells parts | 12 | 29 | 58 | 16.3 | 0.3 | 1.4 | 0.0 | 1.8 (0-3) | 90 | 1.4 | 2957 + 933 |
| Easy | beginner, sells parts | 12 | 12 | 75 | 24.6 | 9.8 | 16.0 | 1.2 | 2.6 (0-5) | 48 | 2.0 | 3298 + 393 |
| Normal | average, sells parts | 41 | 8 | 50 | 19.6 | 3.8 | 10.8 | 0.2 | 3.4 (1-6) | 65 | 2.5 | 3408 + 501 |
| Normal | rough, fits parts | 100 | 0 | 0 | 18.5 | 2.6 | 7.5 | 0.1 | 6.6 (4-9) | 70 | 2.9 | 2614 + 878 |
| Normal | clean, returns parts | 4 | 87 | 8 | 20.5 | 4.7 | 10.7 | 0.2 | 1.0 (0-3) | 54 | 1.6 | 2737 + 683 |
| Normal | rough, then clean from event 10 | 4 | 58 | 37 | 19.5 | 3.7 | 8.0 | 0.2 | 6.2 (4-8) | 69 | 2.5 | 2645 + 829 |
| Normal | good, sells parts | 37 | 8 | 54 | 17.3 | 1.3 | 3.9 | 0.0 | 2.5 (0-6) | 72 | 2.0 | 3208 + 670 |
| Normal | beginner, sells parts | 29 | 12 | 58 | 31.7 | 18.8 | 32.9 | 3.2 | 2.6 (0-6) | 22 | 1.5 | 3126 + 337 |
| Hard | average, sells parts | 16 | 29 | 54 | 23.5 | 8.2 | 21.8 | 0.7 | 3.4 (0-7) | 45 | 2.4 | 3198 + 461 |
| Hard | good, sells parts | 33 | 4 | 62 | 18.8 | 3.0 | 10.1 | 0.1 | 2.8 (1-5) | 63 | 2.3 | 3125 + 660 |
| Hard | beginner, sells parts | 4 | 45 | 50 | 36.0 | 25.8 | 39.3 | 5.8 | 1.9 (0-6) | 4 | 1.2 | 2883 + 214 |

Endings measured again on 2026-12-30 after letting go stopped at 0 (`season --seasons 12`, Normal). The rest of the table above is from before that change.

| Style | Feuds % | Allies % | Balanced % | Misses | Duels |
|---|--:|--:|--:|--:|--:|
| average, sells parts | 41 | 0 | 58 | 3.2 | 4.3 |
| rough | 100 | 0 | 0 | 2.1 | 6.5 |
| clean, returns parts | 0 | 75 | 25 | 5.1 | 1.1 |
| rough, then clean from event 10 | 0 | 91 | 8 | 3.2 | 6.3 |
| good, sells parts | 25 | 25 | 50 | 1.4 | 2.6 |
| beginner | 75 | 0 | 25 | 19.0 | 3.2 |

Share meeting the goal at the first try, %:

| Event | Goal | Easy: beginner | average | Normal: beginner | average | good | Hard: average | good |
|---|---|--:|--:|--:|--:|--:|--:|--:|
| 1 First light | first 6 | 100 | 100 | 91 | 100 | 100 | 95 | 100 |
| 2 Against the bell | time | 95 | 100 | 95 | 100 | 100 | 100 | 100 |
| 3 Loose cargo | first 6 | 95 | 100 | 100 | 100 | 100 | 100 | 100 |
| 4 Return to sender | first 5 | 100 | 100 | 91 | 100 | 100 | 100 | 100 |
| 5 Last one pays | first 5 | 91 | 100 | 54 | 95 | 100 | 91 | 100 |
| 6 Live wires | first 5 | 75 | 100 | 37 | 79 | 100 | 62 | 91 |
| 7 Two to a wire | first 2 | 66 | 91 | 29 | 75 | 87 | 62 | 79 |
| 8 Hold your nerve | first 4 | 45 | 100 | 12 | 83 | 100 | 41 | 100 |
| 9 Lights out | first 5 | 25 | 87 | 20 | 83 | 95 | 50 | 83 |
| 10 Bad water | first 5 | 79 | 100 | 33 | 83 | 100 | 70 | 95 |
| 11 The buoy book | time | 45 | 100 | 58 | 100 | 100 | 100 | 100 |
| 12 Wall to wall | first 4 | 66 | 100 | 16 | 70 | 95 | 58 | 95 |
| 13 Flat calm, they said | first 3 | 70 | 95 | 54 | 83 | 87 | 62 | 70 |
| 14 Old scores | first 4 | 20 | 70 | 8 | 58 | 91 | 33 | 62 |
| 15 Permit night | first 4 | 33 | 95 | 4 | 62 | 66 | 29 | 50 |
| 16 The Long Haul | first 1 | 0 | 70 | 0 | 29 | 54 | 12 | 25 |

- What changed: some goals are one place wider, both bells give a little more time, and the first nights start with much gentler rivals. Difficulty moves the rivals less: -.12 on Easy and +.10 on Hard, was -.16 and +.14. There is no catch-up and no hidden help.
- The Long Haul still asks for a win first, then 3rd, then 5th, then to arrive. Whoever waits near the end now appears 120 m ahead, was 140. An average player on Normal needs 1.9 tries.
- It is one miss in four on Normal, and most of a good player's.
- A beginner still misses a lot on Normal after event 5. Easy is the level for them: 9.8 misses, 7 of the first 8 nights passed more often than not.
- A good driver wins events 1, 3 and 4 on Normal every time. That is the price of a kind start.
- Season two was not measured.

How often each driver takes each place at a given rival level: `goals --levels .1,.2,.3`. Use it to choose goals.

Scrap in hand after shopping on Normal, and how many useful parts are still out of reach:

| After event | 4 | 8 | 12 | 14 | 15 | 16 |
|---|--:|--:|--:|--:|--:|--:|
| clean | 60, 6.0 | 94, 5.8 | 151, 1.5 | 212, 0.8 | 299, 0.2 | 683, 0.0 |
| average | 69, 6.0 | 68, 5.2 | 139, 1.3 | 274, 1.0 | 306, 0.7 | 501, 0.2 |

The shopper buys whatever is worth most in lap time and stops when nothing better is left. It never buys a second part to swap for another zone, as a person would.

### Duels in a season

An average player had 2.0 duels a season. Now 3.4 on Normal.
- One race passes between two duels, was two.
- Grudges of +2 no longer cool on their own, only +1 does.
- Selling a rival's part leaves them at +3, the same as bolting it on. It was +2.
- Vex opens at +2 and Doc at +1.
- All three endings are reached by average play: 41% feuds, 8% allies, 50% balanced. Clean play ends among allies 87% of the time, rough play always in feuds.

## Water (`tools/WaterLab`, eight `CruisePilot`s, 2026-12-30)

Hills are measured from trough to crest halfway round the lap, over the lap ahead of the leader. Median, then the tallest tenth.

| Course, class | Lap 1 | Lap 2 | Lap 3 | Time in the air, lap 1, 2, 3 | Median leap, lap 3 | Tallest tenth of leaps, lap 3 |
|---|--:|--:|--:|--:|--:|--:|
| Slick Field, Rated | 1.4, 2.5 m | 3.0, 5.6 m | 5.3, 7.1 m | 0, 10 to 16, 50% | .98 s | 1.10 s |
| Slick Field, Unlicensed | 1.1, 2.4 m | 2.9, 4.8 m | 5.1, 7.1 m | 0, 33 to 37, 45 to 48% | .83 s | 1.05 s |
| Dead Fleet, Rated | 1.3, 2.5 m | 2.1, 4.6 m | 3.5, 6.5 m | 0, 3 to 5, 27% | .67 s | 1.05 s |
| Burnoff, Rated | 1.1, 2.0 m | 3.1, 4.9 m | 4.6, 7.4 m | 0, 8 to 13, 40 to 43% | .92 s | 1.12 s |

- Lap 1 numbers include hills that craft behind the leader have already raised. The leader's own water is flat.
- Before, the highest crest on lap 3 was 2.4 to 2.9 m above still water. Now it is 4.5 to 5 m.
- The Long Haul has no laps, so its sea starts with old hills: flat at the slipway, 4.9 m near the finish.
- No landing exceeds about 120 m/s2. No rescues in 192 rival races. 80 fuzz cases passed.
- Winners' times moved by at most 2 s on the loops. Slick Field 178, Dead Fleet 174, Burnoff 168 s at Rated. Seven's mean place there is 4.2, as before.
- Rivals miss about as many gates as before. A plain autopilot that never lifts misses more at Unlicensed.
- Twelve average seasons: 3.0 duels each, Bad Water passed 91% of the time at the first try, The Long Haul in 1.8 tries.
- A slam wall is 7.8 m tall, was 5.2. It sags to a 3.4 m ramp.
- One tick of the race costs .16 to .2 ms at sea with all eight craft, was about .1.

## Knobs

| To change | Edit |
|---|---|
| How much a bend asks | `Tuning.YawHigh`, `AirBrakeYaw`; cost of a mistake: `WallScrub`, `WallGrind` |
| How tall the sea gets each lap | `Tuning.RollerHeight`, `SwellPerLap`; how fast: `RollerTake`, `DeepRise`; spacing: `RollerLength` |
| Where it stays low | `Tuning.BendLee`, `WreckLee`, `LeeFlat`, `LeeFull` |
| Quick race level | `RivalProfile.Level(Difficulty)` |
| Season level | `SeasonEvent.RivalSkill`, mapped by `RivalProfile.Level(float, Difficulty)`. `DuelSkill` goes through the same map |
| Goals | `SeasonPlan.Events`; how they ease: `MetaRules.EaseAfter`, `FinalePlaces` |
| Who is warned of a rocket | `Tuning.SlugLook`, `HoundLook`, `ThreatSpread`, `WarnTime` |
| Quill's long burn | `RivalProfile.Hoards` |
| Endings | `MetaRules.CoolBelow`, `LetGoFloor`, `HeldFloor`, `RaceSwing`, `Endings.Many`, `Endings.Friends` |
| Knockouts among friends | `Tuning.SalvageWait`, `SalvageLead`, `SalvageRange`, `SalvageLost`, `SalvageSlam`, `LastFew` |
| The training Hound | `Tuning.DrillQuiet`, `DrillNear`, `DrillFar`, `DrillShots` |
| Time to answer a rocket | `Tuning.RocketDrop`, `SlugBurn`, `HoundBurn`, `ReflectBurn`; how close rivals fire: `RivalPilot.Fight` |
| Number of duels | `MetaRules.DuelRest`, `DuelAt`, `CoolBelow`, `SellScore`, opening scores in `GrudgeState.New` |
| How close a rival fires | the seconds in `RivalPilot.GoodShot` |
| How often rivals slam | the chance in `RivalPilot.GoodSlam` and `GoodWall` |
| Who does what | `RivalProfile.All`. `Range`, `Waves`, `Vengeance` and `Showman` set the visible habits |
| How hard duels are | `MetaRules.DuelSkill`, one number an act |
| Prices | `PartList.All`. `Balance.Economy` checks them |
