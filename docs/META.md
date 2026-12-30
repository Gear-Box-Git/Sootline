# Meta: grudges, season, parts, words, saves

Everything outside the race itself. Code: `src/Sootline.Core/Meta`. No engine types, no clock, no threads.
Numbers live in `MetaRules.cs`. `Balance.All()` returns design problems in plain words and must stay empty.

## Which class does what

| Class | Use it for |
|---|---|
| `Campaign` | The solo season. Wraps a `ProfileSave`. The only thing that changes one. |
| `RaceWatch` | One season race or duel. Holds `Grudges` (`GrudgeTracker`) and `Tally` (`RaceTally`). |
| `GrudgeTracker` | Live scores, change feed, `AttitudeOf(craft)` for the drivers. |
| `GrudgeState` | Saved scores, reasons, scars. `Rows()` is the grudge list, worst first. |
| `PartySession` | One evening: grids, table, debts, duels, bets, borrowed parts. |
| `PartyGrudges` | Live party debts: `Tags`, `Warnings`, `BonusPoints`, change feed. `PartySession.Live`. |
| `SeasonPlan`, `Encounter`, `Endings` | The 16 events, lessons, the finale meeting, the three endings. |
| `PartList`, `Garage`, `Paints`, `RivalLoadouts` | Parts, bars, shop, earned paints. |
| `Lines`, `LinePicker`, `Radio` | Every spoken line, dealing them without repeats, choosing one during a race. |
| `Modes` | Mode list and ready `RaceConfig`s for quick race, duel, trial, practice. |
| `Ghost`, `GhostRecorder` | 20 Hz recording and playback. |
| `SaveStore`, `DiskFiles` | Profiles 1 to 4, crews, ghosts. |

## A season race

```csharp
var store = new SaveStore(new DiskFiles(saveFolder));
var loaded = store.LoadProfile(1);
// Restored and Lost: show loaded.Message. TooNew: show it and do not play this slot.
if (loaded.Status == LoadStatus.TooNew) return;
var career = new Campaign(loaded.Value ?? new ProfileSave { Name = "Seven" });

var ev = career.Event(career.Current);            // name, goal, bonus, lessons
var course = CourseLibrary.Get(ev.CourseId);
var cfg = career.Build(ev, course, career.NextSeed());
var watch = career.Watch(cfg);
var radio = new Radio(watch.Grudges, cfg, picker); // keep one LinePicker for the whole session
var sim = new RaceSim(cfg);

// every tick
sim.Tick(inputs);
watch.Consume(sim);
while (watch.Grudges.TryNext(out var c)) hud.Feed(c.Text);   // "Vex +1: you hit her with a Hound"
if (radio.TryNext(sim, out var line)) hud.Radio(line.Speaker, line.Text);

// when sim.Over
var report = career.Complete(ev, sim.Results(), watch, cfg);
store.SaveProfile(1, career.Data);
```

Drive the rivals with `Rivals.Field(sim, ev.RivalSkill, difficulty, i => career.Data.Grudges.Score(cfg.Entrants[i].PilotId))`, or the season's difficulty curve is lost.

`Complete` also settles rivals Seven did not provoke, and adds a line for each to `report.Grudges` (`Clock` is -1): `LetGo`, `Square` and `Cooled`. Show them on the result page.

Restart or quit before `Complete`: throw the sim and the watch away. Nothing was written.

After `Complete`, look at `career.Data.Duel`. If it is set, the season waits:

```csharp
var d = career.Data.Duel;                          // Rival, RivalStake, SevenStake, Reason
var cfg = career.BuildDuel(CourseLibrary.Get(d.CourseId), career.NextSeed());
var watch = career.Watch(cfg);
// ... race it ...
var result = career.CompleteDuel(sim.Results(), watch);   // null rows = walked away = lost
if (career.Data.Part != null) career.Decide(PartChoice.Return);   // Fit, Sell or Return
store.SaveProfile(1, career.Data);
```

- Part card: `Garage.Preview(part)` gives bars now and then. `PartList.Effects(part)` lists every effect. Show both, because bars round small effects away.
- Duel part lines: `picker.Pick(rival, Moment.PartSold, ownPart: Campaign.IsOwnPart(rival, partId))`.
- Marl: `Lines.For("marl", Moment.Before, ev.Number)`, `Moment.After`, and `Moment.Lesson` with `(int)skill`.
- Lesson prompts hold tokens such as `{shield}`. Replace them with the player's own button. Tokens: steer, airleft, airright, turbo, fire, shield, slam.
- `career.EncounterFor(ev)` is set for The Long Haul only. Race code holds that rival back until Seven reaches `AppearAt`, then lets them race under normal rules.
- Parts on rivals: `Build` and `BuildDuel` set `Entrant.Stats` and `Entrant.Parts` from one list. The game reads `Parts` in `RaceLooks.cs`.
- Scars: `GrudgeState.ScarsOn(pilot)`. Colour is `Pilots.Get(scar.By).Paint`. `Spot` is one of 24 places.
- Goals ease after misses. `EaseNote(ev)` explains it before the race, `NextTry(ev, course)` after a miss. Both are null when there is nothing to say.
- Friends: a rival Seven leaves alone settles at 0. Below 0 takes a stopped rocket (-1 at most), a shielded craft, a returned part or a pair's win (`WonTogether`).
- Lessons: `Lesson.Shows(event, me)` says what counts as done. `Build` sets `RaceConfig.Drill` on the night that teaches the shield.
- Ending: `report.Ending`, `Endings.Card(ending)`, `Lines.EndingMoment(ending)`. Then `StartNextSeason()`.

## A party night

```csharp
var night = PartySession.ForCrew(crew, seed);      // or PartySession.Guests(["seven", "vex"], seed)
var sim = new RaceSim(night.BuildRace(course, SpeedClass.Overdue));
var debts = night.Live!;
// every tick
sim.Tick(inputs);
debts.Consume(sim);                                // also hands out payback turbo
var tags = debts.Tags(craft);                      // "Player 2 owes you 2", over that craft
var warn = debts.Warnings(craft);                  // "Player 1 is coming for you"
// after the race
if (night.FinishRace(sim.Results()) is { } duel)
{
    night.Bet(spectatorId, duel.Owed);
    var final = new RaceSim(night.BuildDuel(duelCourse, SpeedClass.Overdue));
    while (!PartySession.DuelOver(final)) final.Tick(inputs);
    int w = PartySession.DuelWinner(final);        // 0 owed, 1 debtor, -1 dead heat
    night.FinishDuel(w < 0 ? null : w == 0 ? duel.Owed : duel.Debtor);
}
store.SaveCrews(crews);
```

`FindDuel` picks the largest debt of 2 or more between two players, and only then one with a computer driver. In a knockout a player who is out (`Craft.Salvage`) earns points for payback only.

`Modes.DuelCourse(id)` swaps The Long Haul for a lapped course. `crew.Book.Wipe()` clears a crew's debts. `SkipDuel()` keeps them. After a duel or a skipped one, `FinishRace` returns null once (`MetaRules.PartyDuelRest`).

## Time trials

`Modes.TimeTrial(course, cls)`, a `GhostRecorder(0)`, `Tick` after each sim tick, then `Finish`. `store.OfferGhost(slot, ghost, course, profile)` keeps only a better run and returns true for a new best; save the profile after. Play back with `ghost.Sample(sim.Clock, out var pose)`, which allocates nothing.

## Saves

One JSON file each: `kind`, `version`, `seq`, `sum` (SHA-256 over all the rest), `data`. Saving writes `.tmp`, flushes it, moves old files to `.bak1` to `.bak3`, then renames. Loading takes the newest file that checks out. To change the format, raise the version in `SaveStore.ProfileKind` and add a migration from the old number.

## Adding things

- A part: one line in `PartList.All`. `Balance.Parts` rejects anything without a trade-off or strictly better than another.
- A line: add it to the speaker's file, 90 characters or fewer. Start it with `#` if it names their signature part.
- An event, lesson or paint: one entry in its table.

## In the game: who calls what

`RaceHost` feeds `RaceWatch` and `PartySession.Live` on every tick. Do not feed them as well. When `Done` fires with `Exit == Finished`, the caller passes `Rows` to `Complete`, `CompleteDuel` or `FinishRace`. For a party duel it asks `PartySession.DuelWinner(outcome.Sim)`. On `Quit`, `Rows` is null.

A restart happens inside the host. It calls `RaceSim.Restart()`, `RaceWatch.Restart()` and `PartySession.RestartRace()`. `watch.Grudges`, `watch.Tally` and `night.Live` are new objects afterwards, so read them again instead of keeping them.

`RaceConfig.Wait` (`HoldBack`) keeps one craft out of the race until another has done `AppearAt`. `Campaign.Build` sets it for The Long Haul. `Ev.Arrived` tells when the craft joins.

`GhostPace.ClockAt(progress)` says when a ghost was at that point of the course. The gap on screen is the race clock minus that.
