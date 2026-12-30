# Campaign

## Last run, 2026-12-30, on the rules of 1.0.0

- **Races:** 2,160, the same mix as below: ten courses, four classes, three difficulties, six ways to race. No failures. Never more than two rivals on one craft.
- **Fuzz:** 840 cases at seed 1: none failed. 560 cases at seed 2: one failed, and it was the checker. It added a craft's wait after a wreck to a later wreck, although the craft had gone out of the race in between. That case passes with the checker put right.
- A run just before this one found three rivals on one craft in 2 of 2,160 races, both on The Long Haul. That is fixed and has a test.
- After this run one rule changed: a knockout over a single lap now sends craft out by distance. Before, it sent nobody out. The campaign has no such race.

The seasons below were not run again. Season numbers after the balance pass are in `BALANCE.md`.

## The first run, 2026-12-29

Run on 2026-12-29 with the rules as they stand after the audit. All drivers are autopilots, not people.

## What was run

- **Races:** 2,160 over ten courses, four classes, three difficulties and six ways to race. Party races include the duel they lead to. 1,440 of them are full grids of eight. No failures. Practice has no finish, so only the fuzz run covers it.
- **Fuzz:** 840 cases, each run twice, 14 courses, seed 1: 0 failed. 433 s. 560 cases, each run twice, 14 courses, seed 2: 0 failed. 349 s.
- **Seasons:** 120 whole seasons, about 2,998 more races. Eight for each of five styles on each difficulty.

A failure is a broken number, an exception, a craft that never got home, one that stood still for over 6 s, one rescued more than four times, more than two hunters on one craft, a wrong count of eliminations, or a won duel that moved no part.

Repeat it:

```
sootsim batch --mode all --difficulty all --class all --races 3 --threads 3 --out folder
sootsim fuzz --cases 840 --seed 1
sootsim fuzz --cases 560 --seed 2
sootsim season --seasons 8 --difficulty easy|normal|hard
```

## What it found

- **Fixed.** On `sump3`, craft that fell short between two decks sank through the sea. An earlier run had whole groups rescued there at once. This run has no rescue on that course.
- **Fixed.** The tool gave every course the same three grids, so win rates looked lopsided. Each course and class now draws its own.
- **Left.** Three rescues in 2,160 races. Two are rivals in Unlicensed on `sump2` who press into the same wreck near 2,958 m until the rescue comes. One is a craft whose charge burst just before a gap.
- **Left.** `stacks2` has far more wall hits than any other course, most of all in Unlicensed.
- **To judge by hand.** 319 of 360 party races ended in a duel. That is by the rules, but it may be too often for an evening.
- **To judge by hand.** Three minutes is the Rated class. Unlicensed races last a little over two.
- **To judge by hand.** On Hard, an average driver misses many targets. See the misses below.

## Seasons

Shares are in %. Eight seasons a row, so one season is 12.5%.

| Difficulty | Style | Feuds | Allies | Balanced | Races | Misses | Duels (range) | Duels won % | Mean score |
|---|---|--:|--:|--:|--:|--:|--:|--:|--:|
| Easy | average | 25 | 25 | 50 | 19.5 | 3.5 | 1.2 (0-4) | 90 | 0.6 |
| Easy | rough | 100 | 0 | 0 | 20.2 | 4.2 | 4.2 (4-5) | 85 | 4.4 |
| Easy | clean | 0 | 87 | 12 | 19.2 | 3.2 | 0.1 (0-1) | 100 | -0.9 |
| Easy | reformed | 0 | 50 | 50 | 20.2 | 4.2 | 3.9 (3-5) | 77 | -0.5 |
| Easy | good | 0 | 62 | 37 | 17.2 | 1.2 | 1.2 (0-3) | 80 | -0.1 |
| Normal | average | 37 | 0 | 62 | 27.4 | 12.5 | 4.2 (0-6) | 41 | 1.9 |
| Normal | rough | 100 | 0 | 0 | 24.6 | 9.2 | 5.8 (5-7) | 60 | 4.5 |
| Normal | clean | 0 | 100 | 0 | 24.1 | 8.6 | 0.4 (0-1) | 33 | -0.9 |
| Normal | reformed | 12 | 37 | 50 | 27.2 | 11.9 | 6.4 (5-7) | 54 | 0.8 |
| Normal | good | 62 | 0 | 37 | 21.0 | 5.0 | 2.6 (1-4) | 71 | 1.9 |
| Hard | average | 50 | 12 | 37 | 32.4 | 19.1 | 4.0 (2-5) | 18 | 0.9 |
| Hard | rough | 100 | 0 | 0 | 33.8 | 20.4 | 7.8 (6-10) | 33 | 4.9 |
| Hard | clean | 0 | 100 | 0 | 31.2 | 17.8 | 0.6 (0-2) | 40 | -1.6 |
| Hard | reformed | 0 | 75 | 25 | 33.2 | 19.8 | 7.9 (7-10) | 33 | 0.2 |
| Hard | good | 62 | 12 | 25 | 23.2 | 7.4 | 3.1 (1-5) | 48 | 1.2 |

## Race tables

590.9 s wall time. Failures: 0. Pilots cost 1.08 us per craft per tick and allocate 0.0 bytes per tick. Most hunters on one craft: 2.

### Modes and difficulty

| Mode | Difficulty | Races | Failures | Crossed the line % | Winner s | First to last s | Hits | Wrecks | Rescues | Longest at a standstill s | Seven's mean place |
|---|---|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|
| Race | Easy | 120 | 0 | 100.0 | 175.1 | 10.5 | 28.6 | 2.36 | 0.00 | 0.8 | 2.43 |
| Race | Normal | 120 | 0 | 100.0 | 173.4 | 8.4 | 34.1 | 2.65 | 0.00 | 0.4 | 4.16 |
| Race | Hard | 120 | 0 | 100.0 | 173.0 | 7.1 | 36.3 | 2.81 | 0.00 | 0.5 | 5.31 |
| Teams | Easy | 120 | 0 | 100.0 | 174.9 | 10.5 | 25.5 | 1.89 | 0.00 | 1.4 | 2.42 |
| Teams | Normal | 120 | 0 | 100.0 | 173.7 | 8.2 | 30.5 | 2.29 | 0.00 | 1.8 | 4.00 |
| Teams | Hard | 120 | 0 | 100.0 | 172.5 | 7.3 | 31.2 | 2.23 | 0.01 | 1.7 | 5.12 |
| Elimination | Easy | 120 | 0 | 52.5 | 263.5 | 9.9 | 30.3 | 3.18 | 0.00 | 0.5 | 2.39 |
| Elimination | Normal | 120 | 0 | 52.5 | 261.2 | 8.5 | 35.3 | 3.58 | 0.00 | 0.5 | 3.92 |
| Elimination | Hard | 120 | 0 | 52.5 | 260.4 | 7.2 | 36.8 | 3.55 | 0.00 | 0.6 | 5.09 |
| Party | Easy | 120 | 0 | 90.8 | 174.9 | 8.9 | 28.4 | 2.36 | 0.01 | 0.5 | 2.49 |
| Party | Normal | 120 | 0 | 93.5 | 173.0 | 7.9 | 33.4 | 2.88 | 0.00 | 0.5 | 4.33 |
| Party | Hard | 120 | 0 | 92.7 | 171.7 | 7.1 | 33.0 | 2.67 | 0.01 | 1.7 | 5.57 |
| Duel | Easy | 120 | 0 | 50.0 | 85.5 | 0.0 | 2.0 | 0.12 | 0.00 | 0.0 | 1.19 |
| Duel | Normal | 120 | 0 | 50.4 | 84.1 | 0.0 | 2.1 | 0.08 | 0.00 | 0.0 | 1.42 |
| Duel | Hard | 120 | 0 | 50.4 | 83.4 | 0.0 | 2.0 | 0.09 | 0.00 | 0.0 | 1.62 |
| TimeTrial | Easy | 120 | 0 | 100.0 | 179.1 | 0.0 | 0.0 | 0.00 | 0.00 | 0.0 | - |
| TimeTrial | Normal | 120 | 0 | 100.0 | 176.3 | 0.0 | 0.0 | 0.00 | 0.00 | 0.1 | - |
| TimeTrial | Hard | 120 | 0 | 100.0 | 174.8 | 0.0 | 0.0 | 0.00 | 0.00 | 0.0 | - |

Party: 22.3 new debts and 7.1 paybacks a race. 319 of 360 races led to a duel. Duels took 48.8 s, longest 54.2 s.

Everything below counts the 360 plain races only, all difficulties together.

### Races

| Course | Class | Races | Winner s | First to last s (p10-p90) | 1-2 s | Mean gap s | Lead changes | Overtakes | Hits | Slam hits | Wrecks | Resets | Wall hits | Stuck s |
|---|---|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|
| stacks1 | Rated | 9 | 175.4 | 10.5 (5.9-17.0) | 3.59 | 1.50 | 2.9 | 45 | 25.2 | 14.7 | 1.9 | 0.00 | 7.9 | 0.0 |
| stacks1 | Overdue | 9 | 155.5 | 9.4 (4.7-14.0) | 3.38 | 1.34 | 4.3 | 64 | 24.0 | 14.0 | 1.9 | 0.00 | 7.9 | 0.0 |
| stacks1 | Unsafe | 9 | 139.4 | 8.0 (5.6-9.8) | 1.55 | 1.15 | 4.7 | 61 | 21.0 | 10.1 | 1.1 | 0.00 | 7.0 | 0.0 |
| stacks1 | Unlicensed | 9 | 128.8 | 5.2 (2.6-7.5) | 1.00 | 0.75 | 7.1 | 85 | 17.6 | 8.7 | 0.8 | 0.00 | 7.4 | 0.0 |
| stacks2 | Rated | 9 | 179.0 | 14.7 (11.5-18.8) | 3.49 | 2.10 | 2.9 | 29 | 26.2 | 11.6 | 2.2 | 0.00 | 16.6 | 0.0 |
| stacks2 | Overdue | 9 | 157.3 | 9.4 (4.6-13.4) | 3.93 | 1.35 | 1.9 | 44 | 24.1 | 13.8 | 1.7 | 0.00 | 32.1 | 0.0 |
| stacks2 | Unsafe | 9 | 146.2 | 6.1 (3.7-7.7) | 1.58 | 0.88 | 2.9 | 53 | 20.6 | 11.6 | 0.9 | 0.00 | 46.2 | 0.1 |
| stacks2 | Unlicensed | 9 | 142.5 | 6.2 (3.7-8.9) | 1.24 | 0.89 | 5.2 | 57 | 16.3 | 9.4 | 0.4 | 0.00 | 68.1 | 0.2 |
| stacks3 | Rated | 9 | 177.2 | 8.0 (5.9-8.7) | 2.04 | 1.15 | 4.3 | 60 | 32.4 | 16.3 | 3.2 | 0.00 | 6.0 | 0.0 |
| stacks3 | Overdue | 9 | 151.6 | 9.0 (7.5-11.2) | 2.35 | 1.28 | 4.8 | 52 | 24.4 | 12.0 | 1.8 | 0.00 | 8.7 | 0.0 |
| stacks3 | Unsafe | 9 | 135.8 | 9.0 (6.3-10.7) | 2.55 | 1.28 | 2.0 | 61 | 19.2 | 10.2 | 1.0 | 0.00 | 12.8 | 0.0 |
| stacks3 | Unlicensed | 9 | 128.4 | 4.9 (3.2-7.1) | 1.84 | 0.70 | 5.8 | 93 | 18.8 | 8.1 | 1.0 | 0.00 | 32.0 | 0.0 |
| works1 | Rated | 9 | 183.5 | 7.4 (4.5-10.1) | 1.78 | 1.05 | 6.7 | 77 | 44.1 | 30.4 | 4.2 | 0.00 | 12.2 | 0.0 |
| works1 | Overdue | 9 | 160.3 | 5.9 (4.2-7.5) | 1.47 | 0.84 | 5.1 | 71 | 30.9 | 22.4 | 1.9 | 0.00 | 14.3 | 0.1 |
| works1 | Unsafe | 9 | 144.5 | 5.4 (4.1-7.3) | 1.08 | 0.77 | 3.7 | 68 | 29.0 | 18.3 | 1.2 | 0.00 | 9.6 | 0.0 |
| works1 | Unlicensed | 9 | 132.2 | 4.7 (3.5-6.7) | 1.00 | 0.67 | 5.0 | 59 | 23.7 | 14.8 | 0.8 | 0.00 | 12.7 | 0.1 |
| works2 | Rated | 9 | 171.0 | 13.1 (10.0-16.8) | 3.73 | 1.87 | 1.3 | 47 | 28.9 | 17.8 | 1.9 | 0.00 | 7.8 | 0.0 |
| works2 | Overdue | 9 | 153.4 | 8.6 (5.9-12.8) | 2.19 | 1.23 | 5.1 | 54 | 31.7 | 18.4 | 2.7 | 0.00 | 8.8 | 0.1 |
| works2 | Unsafe | 9 | 137.7 | 9.2 (6.0-13.4) | 2.66 | 1.31 | 3.4 | 58 | 24.7 | 14.0 | 1.8 | 0.00 | 8.8 | 0.0 |
| works2 | Unlicensed | 9 | 129.4 | 6.6 (3.3-9.0) | 1.50 | 0.95 | 5.2 | 61 | 23.3 | 12.8 | 1.2 | 0.00 | 18.9 | 0.0 |
| works3 | Rated | 9 | 178.8 | 5.8 (4.6-7.1) | 1.83 | 0.83 | 11.2 | 102 | 44.6 | 27.1 | 4.7 | 0.00 | 8.9 | 0.0 |
| works3 | Overdue | 9 | 155.2 | 7.9 (4.1-10.4) | 2.51 | 1.13 | 5.1 | 73 | 38.3 | 22.0 | 3.4 | 0.00 | 9.0 | 0.0 |
| works3 | Unsafe | 9 | 139.5 | 6.8 (4.3-9.0) | 2.88 | 0.97 | 6.6 | 84 | 34.3 | 18.3 | 3.3 | 0.00 | 13.0 | 0.0 |
| works3 | Unlicensed | 9 | 129.2 | 5.6 (3.5-8.7) | 2.56 | 0.80 | 8.6 | 106 | 30.3 | 13.6 | 3.0 | 0.00 | 22.3 | 0.1 |
| sump1 | Rated | 9 | 175.1 | 10.9 (9.1-13.4) | 3.44 | 1.56 | 1.0 | 57 | 31.4 | 8.7 | 1.3 | 0.00 | 0.0 | 0.0 |
| sump1 | Overdue | 9 | 155.8 | 9.4 (6.4-12.7) | 1.77 | 1.34 | 3.8 | 64 | 27.7 | 7.2 | 0.8 | 0.00 | 0.0 | 0.0 |
| sump1 | Unsafe | 9 | 142.1 | 7.6 (6.1-9.1) | 2.22 | 1.09 | 3.7 | 72 | 26.7 | 7.0 | 0.4 | 0.00 | 0.0 | 0.0 |
| sump1 | Unlicensed | 9 | 130.3 | 7.1 (6.7-7.7) | 1.94 | 1.02 | 2.2 | 51 | 24.6 | 4.3 | 0.4 | 0.00 | 0.0 | 0.0 |
| sump2 | Rated | 9 | 174.1 | 11.4 (8.0-15.7) | 3.41 | 1.63 | 5.2 | 59 | 42.9 | 7.9 | 3.6 | 0.00 | 0.0 | 0.0 |
| sump2 | Overdue | 9 | 157.0 | 8.7 (7.1-10.1) | 2.20 | 1.25 | 4.2 | 79 | 37.7 | 6.2 | 2.9 | 0.00 | 0.3 | 0.0 |
| sump2 | Unsafe | 9 | 147.4 | 7.5 (4.5-10.7) | 2.63 | 1.08 | 6.3 | 102 | 39.1 | 6.3 | 2.9 | 0.00 | 0.2 | 0.0 |
| sump2 | Unlicensed | 9 | 135.6 | 10.8 (7.6-13.2) | 2.73 | 1.55 | 2.6 | 51 | 27.2 | 5.2 | 1.4 | 0.00 | 0.6 | 0.0 |
| sump3 | Rated | 9 | 169.0 | 8.6 (7.6-10.9) | 2.13 | 1.23 | 3.9 | 49 | 33.8 | 6.0 | 1.6 | 0.00 | 0.0 | 0.0 |
| sump3 | Overdue | 9 | 148.5 | 9.7 (6.9-11.7) | 1.72 | 1.39 | 1.9 | 48 | 29.7 | 5.1 | 1.4 | 0.00 | 5.2 | 0.0 |
| sump3 | Unsafe | 9 | 132.5 | 9.2 (7.5-11.5) | 3.62 | 1.31 | 3.4 | 79 | 28.4 | 3.7 | 1.0 | 0.00 | 16.6 | 0.1 |
| sump3 | Unlicensed | 9 | 123.9 | 6.5 (4.9-8.5) | 1.59 | 0.94 | 5.6 | 89 | 26.3 | 4.4 | 1.0 | 0.00 | 27.3 | 0.1 |
| haul | Rated | 9 | 455.2 | 11.2 (7.0-15.7) | 4.04 | 1.60 | 8.4 | 197 | 94.4 | 54.0 | 11.9 | 0.00 | 15.1 | 0.0 |
| haul | Overdue | 9 | 397.0 | 14.7 (10.9-19.6) | 5.77 | 2.10 | 4.2 | 94 | 68.8 | 30.4 | 9.1 | 0.00 | 10.6 | 0.0 |
| haul | Unsafe | 9 | 355.8 | 13.4 (9.7-18.9) | 5.72 | 1.91 | 6.0 | 134 | 65.6 | 29.9 | 8.3 | 0.00 | 9.2 | 0.0 |
| haul | Unlicensed | 9 | 323.0 | 12.4 (8.9-16.8) | 4.56 | 1.77 | 5.7 | 147 | 62.3 | 24.7 | 8.1 | 0.00 | 10.3 | 0.0 |

### Wins by course (%)

| Pilot | All | stacks1 | stacks2 | stacks3 | works1 | works2 | works3 | sump1 | sump2 | sump3 | haul | Podium | Mean place |
|---|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|
| seven | 22 (4.0) | 25 (3.5) | 31 (3.9) | 22 (3.6) | 17 (3.9) | 17 (3.9) | 17 (4.5) | 17 (4.6) | 19 (4.4) | 31 (3.6) | 22 (3.7) | 49 | 3.97 |
| vex | 9 (4.6) | 14 (3.9) | 8 (3.4) | 11 (4.7) | 19 (3.9) | 3 (5.3) | 11 (4.4) | 3 (4.8) | 14 (4.9) | 0 (5.3) | 3 (4.9) | 36 | 4.55 |
| doc | 12 (4.5) | 0 (5.7) | 8 (5.3) | 19 (4.4) | 22 (3.7) | 8 (4.1) | 22 (3.6) | 8 (4.7) | 8 (3.9) | 3 (5.6) | 19 (4.2) | 36 | 4.52 |
| hob | 6 (4.9) | 11 (4.5) | 3 (5.7) | 11 (4.5) | 0 (5.5) | 3 (5.5) | 11 (4.2) | 6 (4.6) | 0 (4.5) | 8 (4.8) | 3 (4.9) | 30 | 4.86 |
| silas | 13 (4.3) | 25 (3.1) | 6 (3.8) | 8 (4.5) | 11 (4.8) | 17 (4.4) | 0 (5.4) | 25 (3.8) | 14 (5.1) | 8 (4.0) | 19 (4.6) | 42 | 4.34 |
| latch | 13 (4.5) | 14 (3.8) | 8 (4.9) | 19 (4.2) | 14 (4.7) | 17 (4.8) | 6 (5.1) | 19 (4.6) | 3 (4.9) | 17 (3.8) | 11 (4.0) | 36 | 4.48 |
| quill | 13 (4.7) | 0 (6.2) | 28 (4.3) | 3 (5.1) | 14 (3.8) | 22 (3.1) | 25 (3.2) | 14 (5.4) | 6 (5.1) | 8 (5.4) | 14 (5.3) | 33 | 4.70 |
| nan | 13 (4.6) | 11 (5.3) | 8 (4.7) | 6 (4.9) | 3 (5.8) | 14 (4.9) | 8 (5.6) | 8 (3.6) | 36 (3.1) | 25 (3.6) | 8 (4.4) | 38 | 4.58 |

### Behaviour per race

| Pilot | Shot pads | Fired | Hits | Taken | On Seven | On feuds | On allies | Slams | Slam hits | Shields | Blocks | Perfect | Covers | Walls | Bumps | Wrecks | Resets | Branches | Air s | Gates missed | Water walls | Strikes | Passed | Grounded | Burst | Charged finish | Led s |
|---|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|
| seven | 3.65 | 2.20 | 3.59 | 4.14 | 0.00 | 0.00 | 0.00 | 2.73 | 1.40 | 1.06 | 0.44 | 0.32 | 0.00 | 1.61 | 14.91 | 0.30 | 0.00 | 3.44 | 7.51 | 0.54 | 0.88 | 1.27 | 2.67 | 0.95 | 0.02 | 0.08 | 35.19 |
| vex | 3.97 | 2.73 | 3.89 | 4.27 | 0.41 | 0.00 | 0.00 | 2.61 | 1.63 | 0.91 | 0.36 | 0.25 | 0.00 | 1.50 | 16.26 | 0.34 | 0.00 | 3.41 | 8.04 | 0.49 | 0.81 | 1.27 | 2.85 | 0.84 | 0.04 | 0.09 | 15.24 |
| doc | 4.06 | 2.73 | 2.50 | 3.82 | 0.31 | 0.00 | 0.00 | 1.40 | 0.25 | 5.56 | 0.87 | 0.53 | 0.09 | 1.31 | 14.43 | 0.22 | 0.00 | 2.37 | 7.96 | 0.47 | 0.37 | 1.33 | 2.40 | 1.03 | 0.01 | 0.11 | 19.55 |
| hob | 3.89 | 2.75 | 3.71 | 4.46 | 0.48 | 0.00 | 0.00 | 3.61 | 1.98 | 3.11 | 0.41 | 0.12 | 0.02 | 1.16 | 16.70 | 0.39 | 0.00 | 2.38 | 7.89 | 0.46 | 0.44 | 1.47 | 0.00 | 3.15 | 0.00 | 0.05 | 8.79 |
| silas | 3.67 | 2.20 | 2.89 | 4.56 | 0.38 | 0.00 | 0.00 | 1.81 | 0.76 | 1.02 | 0.29 | 0.47 | 0.00 | 2.14 | 16.05 | 0.42 | 0.00 | 4.36 | 7.54 | 0.50 | 0.64 | 1.15 | 2.60 | 0.71 | 0.06 | 0.12 | 30.93 |
| latch | 4.33 | 2.90 | 9.25 | 3.86 | 1.12 | 0.00 | 0.00 | 6.47 | 5.96 | 0.66 | 0.24 | 0.20 | 0.00 | 1.55 | 15.85 | 0.33 | 0.00 | 4.06 | 7.17 | 0.50 | 1.98 | 1.31 | 2.32 | 0.87 | 0.07 | 0.10 | 28.25 |
| quill | 3.59 | 2.31 | 2.27 | 4.33 | 0.32 | 0.00 | 0.00 | 1.44 | 0.44 | 1.18 | 0.46 | 0.34 | 0.02 | 1.52 | 15.76 | 0.35 | 0.00 | 3.26 | 8.13 | 0.47 | 0.50 | 1.15 | 2.43 | 0.69 | 0.01 | 0.11 | 21.08 |
| nan | 3.73 | 2.47 | 4.89 | 3.67 | 0.46 | 0.00 | 0.00 | 3.70 | 2.12 | 1.26 | 0.49 | 0.42 | 0.01 | 1.56 | 14.95 | 0.27 | 0.00 | 3.44 | 7.13 | 0.47 | 1.39 | 1.26 | 2.49 | 0.92 | 0.04 | 0.12 | 20.55 |
