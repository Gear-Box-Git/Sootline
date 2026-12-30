namespace Sootline.Core;

public sealed class EventRow { public string Id { get; set; } = ""; public int Craft { get; set; } public int Place { get; set; } public int Points { get; set; } }
public sealed class EventRecord
{
    public int Misses { get; set; } public bool Done { get; set; } public bool Vouched { get; set; } public bool Bonus { get; set; }
    public int BestPlace { get; set; } public float BestTime { get; set; }
    /// <summary>Table rows of Seven's best run here.</summary>
    public List<EventRow> Rows { get; set; } = [];
}
public sealed class PendingDuel { public string Rival { get; set; } = ""; public string CourseId { get; set; } = ""; public int Event { get; set; } public string? RivalStake { get; set; } public string? SevenStake { get; set; } public string Reason { get; set; } = ""; }
public sealed class PendingPart { public string Rival { get; set; } = ""; public string PartId { get; set; } = ""; public bool WasMine { get; set; } }

/// <summary>One solo save. Plain data; Campaign holds the rules.</summary>
public sealed class ProfileSave
{
    public string Name { get; set; } = "Seven"; public int Season { get; set; } = 1; public bool SeasonWon { get; set; }
    public Dictionary<string, EventRecord> Events { get; set; } = [];
    public GrudgeState Grudges { get; set; } = GrudgeState.New();
    public Garage Garage { get; set; } = new();
    public PendingDuel? Duel { get; set; } public PendingPart? Part { get; set; }
    public Dictionary<string, int> Totals { get; set; } = [];
    public List<string> Courses { get; set; } = ["stacks1"]; public int TopClass { get; set; }
    /// <summary>Best race time by "course/class". Written by time trials.</summary>
    public Dictionary<string, float> BestTimes { get; set; } = [];
    public List<string> LessonsSeen { get; set; } = []; public Ending Ending { get; set; } public int RacesStarted { get; set; } public int DuelRest { get; set; }
}

public enum EventState : byte { Locked, Open, Done, Vouched }
public enum PartChoice : byte { Fit, Sell, Return }
public enum DuelOutcome : byte { Won, Lost, Tied }
public sealed record ScrapLine(string Text, int Amount);
public sealed class RaceReport
{
    public required SeasonEvent Event { get; init; } public int Place { get; init; } public bool Met { get; init; } public string Target { get; init; } = "";
    public bool Vouched { get; init; } public bool Bonus { get; init; } public List<ScrapLine> Scrap { get; } = []; public List<string> Unlocked { get; } = [];
    public List<Paint> Paints { get; } = []; public List<GrudgeChange> Grudges { get; init; } = []; public PendingDuel? Duel { get; init; } public Ending Ending { get; init; }
}
public sealed class DuelReport { public required string Rival { get; init; } public DuelOutcome Outcome { get; init; } public string? PartWon { get; init; } public string? PartLost { get; init; } public int Scrap { get; init; } public required string Text { get; init; } public List<Paint> Paints { get; } = []; }

/// <summary>Watches one season race or duel: grudges and counts together.</summary>
public sealed class RaceWatch
{
    readonly Func<(GrudgeTracker, RaceTally)> _make; GrudgeTracker grudges; RaceTally tally;
    internal RaceWatch(Func<(GrudgeTracker, RaceTally)> make) { _make = make; (grudges, tally) = make(); }
    /// <summary>For Restart: forgets this run. The tracker and tally are new objects, so read them again.</summary>
    public void Restart() { if (Closed) throw new InvalidOperationException("This race is already recorded."); (grudges, tally) = _make(); }
    public GrudgeTracker Grudges => grudges; public RaceTally Tally => tally; internal bool Closed;
    /// <summary>Call after every RaceSim.Tick.</summary>
    public void Consume(RaceSim sim) => Consume(sim.Events, sim.Clock);
    public void Consume(List<RaceEvent> events, float clock) { grudges.Consume(events, clock); tally.Consume(events); }
}

/// <summary>The solo season. The front end calls these methods and saves Data afterwards; it never edits Data itself.</summary>
public sealed class Campaign(ProfileSave data)
{
    public ProfileSave Data => data;
    public Garage Garage => data.Garage;
    EventRecord Rec(int n) { var k = n.ToString(); if (!data.Events.TryGetValue(k, out var r)) data.Events[k] = r = new(); return r; }
    public EventRecord? Record(int number) => data.Events.GetValueOrDefault(number.ToString());
    bool Passed(int n) => Record(n) is { } r && (r.Done || r.Vouched);
    public SeasonEvent Event(int number) => SeasonPlan.ForSeason(SeasonPlan.Get(number), data.Season);
    /// <summary>A lesson carried out once is not shown again, also after a restart.</summary>
    public bool Knows(Skill s) => data.LessonsSeen.Contains(s.ToString());
    public void Learn(Skill s) { if (!Knows(s)) data.LessonsSeen.Add(s.ToString()); }
    /// <summary>First event not passed, or 16 once everything is.</summary>
    public int Current { get { for (int i = 1; i <= SeasonPlan.Events.Length; i++) if (!Passed(i)) return i; return SeasonPlan.Events.Length; } }
    public int Act => SeasonPlan.Get(Current).Act;
    public EventState State(int n) => Record(n) is { Done: true } ? EventState.Done : Record(n) is { Vouched: true } ? EventState.Vouched : n <= Current ? EventState.Open : EventState.Locked;
    public bool CanEnter(int n) => data.Duel == null && data.Part == null && State(n) != EventState.Locked;
    /// <summary>Season table from Seven's best run of each event.</summary>
    public TableRow[] Table()
    {
        var t = new Championship();
        foreach (var e in SeasonPlan.Events)
            if (!e.Solo && Record(e.Number)?.Rows is { Count: > 0 } rows) t.Add([.. rows.Select(r => new ResultRow(r.Craft, r.Id, -1, r.Place, 0, 0, r.Points, false, true, 0, 0))], c => rows.First(r => r.Craft == c).Id);
        return t.Table();
    }

    // ---------------------------------------------------------------- setting up
    static Entrant Carry(string id, Part[] fit, int team, int player = -1) => new() { PilotId = id, Stats = PartList.Stats(fit), Parts = [.. fit.Select(p => p.Id)], Team = team, Player = player };
    Entrant Rival(string id, int act, int team = -1) => Carry(id, Garage.RivalLoadout(id, act), team);
    Entrant SevenEntrant(int team = -1) => Carry(MetaRules.Seven, Garage.Loadout(), team, 0);
    /// <summary>Who shares Seven's wire in team events: the friendliest rival.</summary>
    public string Partner => data.Grudges.Rows()[^1].Rival;
    public ulong NextSeed() => (ulong)data.RacesStarted++ * 7919 + (ulong)data.Season * 104729 + 11;
    /// <summary>The Long Haul encounter, or null for other events.</summary>
    public Encounter? EncounterFor(SeasonEvent e) => e.CourseId == "haul" ? Encounter.Pick(data.Grudges) : null;

    public RaceConfig Build(SeasonEvent e, Course course, ulong seed)
    {
        Entrant[] grid; HoldBack? wait = null;
        if (e.Solo) grid = [SevenEntrant()];
        else
        {
            var rng = new Rng(seed); var ids = Pilots.All.Skip(1).Select(p => p.Id).ToArray();
            for (int i = ids.Length - 1; i > 0; i--) { int j = rng.Int(i + 1); (ids[i], ids[j]) = (ids[j], ids[i]); }
            bool teams = e.Mode == RaceMode.Teams; string partner = Partner; int next = 0;
            var l = ids.Select(id => Rival(id, e.Act, !teams ? -1 : id == partner ? 0 : 1 + next++ / 2)).ToList();
            l.Insert(MetaRules.GridSlotSeven, SevenEntrant(teams ? 0 : -1));
            if (EncounterFor(e) is { } meet)
            {
                // The one who waits leaves the back slot of the grid empty.
                var late = l.Find(x => x.PilotId == meet.Rival)!; l.Remove(late); l.Add(late);
                wait = new(l.Count - 1, l.FindIndex(x => x.PilotId == MetaRules.Seven), meet.AppearAt, meet.Lead, meet.Shots, meet.Kind == EncounterKind.BestAlly ? MetaRules.MinScore : MetaRules.MaxScore);
            }
            grid = [.. l];
        }
        return new() { Course = course, Class = e.Class, Mode = e.Mode, Laps = e.Laps, Entrants = grid, Weapons = e.Weapons, Seed = seed, Wait = wait,
            Drill = e.Lessons.Any(l => l.Skill is Skill.Shield or Skill.Reflect && !Knows(l.Skill)) ? Array.FindIndex(grid, x => x.PilotId == MetaRules.Seven) : -1 };
    }
    public RaceConfig BuildDuel(Course course, ulong seed)
    {
        var d = data.Duel ?? throw new InvalidOperationException("No duel is waiting."); var e = Event(d.Event);
        return new() { Course = course, Class = e.Class, Mode = RaceMode.Duel, Laps = 1, Entrants = [Rival(d.Rival, e.Act), SevenEntrant()], Seed = seed };
    }
    /// <summary>What to give Rivals.Field: the event's own skill, or the duel's while one is waiting.</summary>
    public float RivalSkill(SeasonEvent e) => data.Duel is not { } d ? e.RivalSkill : MetaRules.DuelSkill[Event(d.Event).Act - 1] + (data.Season > 1 ? MetaRules.DuelSkillLater : 0);
    public RaceWatch Watch(RaceConfig cfg) => new(() => (new GrudgeTracker(data.Grudges, cfg.Entrants, cfg.Mode), new RaceTally(Array.FindIndex(cfg.Entrants, x => x.PilotId == MetaRules.Seven))));

    // ---------------------------------------------------------------- finishing
    /// <summary>
    /// Records a race run to its end. Quitting or restarting earlier needs no call: nothing has been written yet.
    /// </summary>
    public RaceReport Complete(SeasonEvent e, IReadOnlyList<ResultRow> rows, RaceWatch watch, RaceConfig cfg)
    {
        if (watch.Closed) throw new InvalidOperationException("This race is already recorded."); watch.Closed = true;
        if (State(e.Number) == EventState.Locked) throw new InvalidOperationException("That event is locked.");
        var me = rows.First(r => r.PilotId == MetaRules.Seven); var rec = Rec(e.Number); int misses = rec.Misses; bool passedBefore = Passed(e.Number); int act = Act;
        watch.Grudges.Commit(); watch.Tally.Close(me, e.Solo);

        int place = e.Mode == RaceMode.Teams ? Championship.Teams(rows, i => cfg.Entrants[i].Team).First(t => t.team == cfg.Entrants[me.Craft].Team).place : me.Place;
        float needTime = SeasonPlan.NeededTime(e, cfg.Course.LapLength, cfg.Laps > 0 ? cfg.Laps : cfg.Course.Laps, misses);
        bool met = e.Goal.Kind == GoalKind.Time ? me.Finished && me.Time <= needTime : place <= SeasonPlan.NeededPlace(e, misses);
        bool bonus = (me.Finished || e.Mode == RaceMode.Elimination) && e.Bonus.Met(watch.Tally);

        if (e.Mode == RaceMode.Teams && place == 1 && !rec.Done) watch.Grudges.WonTogether();

        var lines = new List<ScrapLine>();
        float share = e.Solo ? 1 : MetaRules.PlaceShare[Math.Clamp(place, 1, 8) - 1]; if (!met) share *= MetaRules.MissShare; if (rec.Done) share *= MetaRules.ReplayShare;
        lines.Add(new(e.Solo ? met ? "Beat the bell" : "Missed the bell" : e.Mode == RaceMode.Teams ? $"Your pair came {Nth(place)}" : $"You came {Nth(place)}", (int)MathF.Round(MetaRules.ActPurse[e.Act - 1] * share)));
        if (bonus && !rec.Bonus) { rec.Bonus = true; lines.Add(new(e.Bonus.Text, e.Bonus.Scrap)); }
        Garage.Scrap += lines.Sum(l => l.Amount);

        bool better = rec.Rows.Count == 0 || me.Points > (rec.Rows.Find(r => r.Id == MetaRules.Seven)?.Points ?? 0);
        if (better) rec.Rows = [.. rows.Select(r => new EventRow { Id = r.PilotId, Craft = r.Craft, Place = r.Place, Points = r.Points })];
        if (rec.BestPlace == 0 || place < rec.BestPlace) rec.BestPlace = place;
        if (me.Finished && (rec.BestTime <= 0 || me.Time < rec.BestTime)) rec.BestTime = me.Time;

        bool vouched = false;
        if (met) rec.Done = true;
        else if (!rec.Done) { rec.Misses++; if (e.CourseId != "haul" && rec.Misses >= MetaRules.VouchAfter && !rec.Vouched) rec.Vouched = vouched = true; }

        watch.Tally.AddTo(data.Totals); Gauges();
        var ending = Ending.None;
        if (e.CourseId == "haul" && met && !data.SeasonWon) { data.SeasonWon = true; data.Ending = ending = Endings.Pick(data.Grudges); Totals.Add(data.Totals, Stat.SeasonsWon); }
        // The last race ends the season, so nobody interrupts the finale.
        // After a duel there is always at least one race before the next, however many rivals are queueing.
        else if (data.DuelRest > 0) data.DuelRest--;
        else if (e.CourseId != "haul" && data.Duel == null && data.Part == null && data.Grudges.Challenger() is { } who) data.Duel = Offer(who, e);

        var rep = new RaceReport
        {
            Event = e, Place = place, Met = met, Vouched = vouched, Bonus = bonus, Grudges = watch.Grudges.Changes, Duel = data.Duel, Ending = ending,
            Target = e.Goal.Kind == GoalKind.Time ? $"Beat {Clock(needTime)}" : Goal(e, misses)
        };
        rep.Scrap.AddRange(lines);
        if (!passedBefore && Passed(e.Number)) Unlock(e, act, rep.Unlocked);
        rep.Paints.AddRange(NewPaints());
        return rep;
    }
    /// <summary>The target as shown before the start, with any easing already in it.</summary>
    public string TargetText(SeasonEvent e, Course course)
    {
        int m = Record(e.Number)?.Misses ?? 0;
        return e.Goal.Kind == GoalKind.Time ? $"Beat {Clock(SeasonPlan.NeededTime(e, course.LapLength, e.Laps > 0 ? e.Laps : course.Laps, m))}" : Goal(e, m);
    }
    /// <summary>Under the goal: the goal gives way a little after each miss, and nobody is stuck. Null when there is nothing to say yet.</summary>
    public string? EaseNote(SeasonEvent e)
    {
        int m = Record(e.Number)?.Misses ?? 0; if (Passed(e.Number)) return null; bool haul = e.CourseId == "haul";
        if (m == 0) return haul ? "If it slips away, the next try asks for less." : null;
        return haul || m > MetaRules.EaseAfter ? $"Eased after {(m == 1 ? "one try" : m == 2 ? "two tries" : "a few tries")}. Nobody gets this road in one go." : null;
    }
    /// <summary>After a miss: what the next try asks, if it asks for less than this one did.</summary>
    public string? NextTry(SeasonEvent e, Course course)
    {
        int m = Record(e.Number)?.Misses ?? 0; if (m == 0 || Passed(e.Number)) return null;
        string s = e.CourseId == "haul" || m > MetaRules.EaseAfter ? SeasonPlan.JustArrive(e, m) ? "Next try: reach the sea and it is yours." : $"Next try asks for less: {char.ToLowerInvariant(TargetText(e, course)[0])}{TargetText(e, course)[1..]}." : "";
        return e.CourseId != "haul" && m == MetaRules.VouchAfter - 1 ? (s + " One more miss and Marl signs you through.").Trim() : s == "" ? null : s;
    }
    static string Nth(int n) => n switch { 1 => "1st", 2 => "2nd", 3 => "3rd", _ => n + "th" };
    static string Goal(SeasonEvent e, int misses) { int n = SeasonPlan.NeededPlace(e, misses); return SeasonPlan.JustArrive(e, misses) ? "Reach the sea" : e.Goal.Kind == GoalKind.TeamPlace ? $"Your pair {Nth(n)} or better" : n == 1 ? "Win" : $"{Nth(n)} or better"; }
    static string Clock(float t) { int tenths = (int)MathF.Round(t * 10); return $"{tenths / 600}:{tenths / 10 % 60:00}.{tenths % 10}"; }

    void Unlock(SeasonEvent e, int actBefore, List<string> news)
    {
        for (int i = 1; i <= Current; i++) { var id = SeasonPlan.Get(i).CourseId; if (!data.Courses.Contains(id)) { data.Courses.Add(id); news.Add("Course: " + CourseLibrary.Get(id).Name); } }
        if (Act > actBefore) { news.Add(SeasonPlan.ActNames[Act - 1]); news.Add("Marl has new parts in"); }
        int cls = e.Number >= 16 ? 3 : Current >= 14 ? 2 : Current >= 4 ? 1 : 0;
        if (cls > data.TopClass) { data.TopClass = cls; news.Add("Class: " + (SpeedClass)cls); }
    }
    void Gauges()
    {
        Totals.Max(data.Totals, Stat.MostAllies, data.Grudges.Rivals.Values.Count(r => r.Score <= -2)); Totals.Max(data.Totals, Stat.MostFeuds, data.Grudges.Rivals.Values.Count(r => r.Score >= MetaRules.DuelAt));
    }
    IEnumerable<Paint> NewPaints() { var l = Paints.All.Where(p => !Garage.Paints.Contains(p.Id) && Paints.Earned(p, data.Totals)).ToList(); Garage.Paints.AddRange(l.Select(p => p.Id)); return l; }

    // ---------------------------------------------------------------- duels
    PendingDuel Offer(string rival, SeasonEvent e) => new() { Rival = rival, CourseId = e.CourseId, Event = e.Number, RivalStake = Garage.RivalStake(rival, e.Act), SevenStake = Garage.SevenStake(rival), Reason = data.Grudges.Get(rival).Reason };
    /// <summary>Scrap paid when a beaten rival has no part left to lose.</summary>
    public const int EmptyHandsPurse = 150;

    /// <summary>
    /// Settles the waiting duel. Pass null rows if Seven walked away, which loses it. After a win with a part, call Decide.
    /// </summary>
    public DuelReport CompleteDuel(IReadOnlyList<ResultRow>? rows, RaceWatch? watch = null)
    {
        var d = data.Duel ?? throw new InvalidOperationException("No duel is waiting."); data.Duel = null; data.DuelRest = MetaRules.DuelRest;
        if (rows != null && watch is { Closed: false }) { watch.Closed = true; watch.Grudges.Commit(); }
        var outcome = Outcome(rows, MetaRules.Seven, d.Rival); string name = Speech.Short(d.Rival), obj = Speech.Object(d.Rival); string? won = null, lost = null; int scrap = 0; string text; int act = SeasonPlan.Get(d.Event).Act;
        // The yard stays open while a duel waits, so a staked part may have been sold or bought since. Pick again rather than let anyone dodge.
        string? theirs = d.RivalStake != null && !Garage.Owns(d.RivalStake) ? d.RivalStake : Garage.RivalStake(d.Rival, act), mine = d.SevenStake != null && Garage.Owned.Contains(d.SevenStake) ? d.SevenStake : Garage.SevenStake(d.Rival);
        var g = data.Grudges.Get(d.Rival); g.Cooldown = MetaRules.DuelCooldown;
        switch (outcome)
        {
            case DuelOutcome.Won:
                Totals.Add(data.Totals, Stat.DuelsWon); won = theirs;
                data.Grudges.Set(d.Rival, MetaRules.SettledScore, MarkKind.Duel, $"You beat {obj} over one lap.");
                if (won != null) { data.Part = new() { Rival = d.Rival, PartId = won, WasMine = Garage.TakeFrom(d.Rival, won) }; text = $"{name} hands over {Speech.Of(d.Rival, PartList.Get(won).Name)}."; }
                else { scrap = EmptyHandsPurse; Garage.Scrap += scrap; data.Grudges.Set(d.Rival, MetaRules.SellScore, MarkKind.PartSold, $"You took {(Speech.Subject(d.Rival) == "she" ? "her" : "his")} last scrap."); text = $"{name} has no part left to give. You get {scrap} scrap."; }
                break;
            case DuelOutcome.Lost:
                Totals.Add(data.Totals, Stat.DuelsLost); lost = mine;
                if (lost != null) Garage.LoseTo(d.Rival, lost);
                data.Grudges.Set(d.Rival, MetaRules.SettledScore, MarkKind.Duel, $"You lost to {obj} over one lap. Settled.");
                text = lost != null ? $"{name} takes {Speech.Of(d.Rival, PartList.Get(lost).Name)}." : $"{name} looks over your craft and finds nothing worth taking.";
                break;
            default:
                data.Grudges.Set(d.Rival, MetaRules.TieScore, MarkKind.Duel, "A dead heat. Nobody is happy."); text = "Nothing changes hands, and the grudge stays."; break;
        }
        var rep = new DuelReport { Rival = d.Rival, Outcome = outcome, PartWon = won, PartLost = lost, Scrap = scrap, Text = text }; rep.Paints.AddRange(NewPaints()); return rep;
    }
    /// <summary>Equal places are a dead heat: RaceSim shares a place only when both cross within a thousandth of a second.</summary>
    public static DuelOutcome Outcome(IReadOnlyList<ResultRow>? rows, string me, string rival)
    {
        if (rows == null) return DuelOutcome.Lost;
        int a = rows.First(r => r.PilotId == me).Place, b = rows.First(r => r.PilotId == rival).Place;
        return a < b ? DuelOutcome.Won : a > b ? DuelOutcome.Lost : DuelOutcome.Tied;
    }
    static string SlotNoun(PartSlot s) => s switch { PartSlot.Main or PartSlot.Second => "an engine", PartSlot.Pod => "a pod", PartSlot.Nose => "a nose", PartSlot.Wing => "a wing", PartSlot.Fin => "a fin", PartSlot.Coil => "a coil", PartSlot.Rack => "a rack", _ => "a mast" };

    /// <summary>What to do with a part won in a duel. Returns the new grudge score.</summary>
    public int Decide(PartChoice choice)
    {
        var w = data.Part ?? throw new InvalidOperationException("No part is waiting."); data.Part = null; var p = PartList.Get(w.PartId);
        switch (choice)
        {
            case PartChoice.Fit:
                if (!Garage.Owned.Contains(p.Id)) Garage.Owned.Add(p.Id); Garage.TryFit(p.Id); Totals.Add(data.Totals, Stat.PartsFitted);
                data.Grudges.Set(w.Rival, MetaRules.FitScore, MarkKind.PartFitted, $"You took {SlotNoun(p.Slot)}."); break;
            case PartChoice.Sell:
                Garage.Scrap += p.SellPrice; if (p.Signature != null) Garage.Shelf.Add(p.Id); Totals.Add(data.Totals, Stat.PartsSold);
                data.Grudges.Set(w.Rival, MetaRules.SellScore, MarkKind.PartSold, $"You sold {SlotNoun(p.Slot)} for scrap."); break;
            default:
                Garage.GiveBack(w.Rival, p.Id, w.WasMine); Totals.Add(data.Totals, Stat.PartsReturned);
                data.Grudges.Set(w.Rival, MetaRules.ReturnScore, MarkKind.PartReturned, $"You gave back {SlotNoun(p.Slot)}."); break;
        }
        Gauges(); return data.Grudges.Score(w.Rival);
    }
    /// <summary>Paints earned by the latest choice, if any.</summary>
    public Paint[] CollectPaints() => [.. NewPaints()];

    /// <summary>For LinePicker: true when this part is the rival's signature, so lines that name it make sense.</summary>
    public static bool IsOwnPart(string rival, string? partId) => PartList.Find(partId)?.Signature == rival;
    /// <summary>Drives the "wants it back" lines.</summary>
    public bool HoldsPartOf(string rival) => PartList.Signature(rival) is { } p && Garage.Owned.Contains(p.Id);

    // ---------------------------------------------------------------- season two
    public bool CanStartNextSeason => data.SeasonWon;
    /// <summary>Events start over, harder. Parts, scrap, paints, scars and counts carry on; scores soften by half.</summary>
    public void StartNextSeason()
    {
        if (!data.SeasonWon) throw new InvalidOperationException("Win The Long Haul first.");
        data.Season++; data.SeasonWon = false; data.Events.Clear(); data.Duel = null; data.DuelRest = 0; data.Ending = Ending.None;
        // An unanswered part is kept as a spare, so nothing won is lost.
        if (data.Part is { } w) { if (!Garage.Owned.Contains(w.PartId)) Garage.Owned.Add(w.PartId); data.Part = null; }
        foreach (var g in data.Grudges.Rivals.Values) { g.Score /= 2; g.Cooldown = 0; if (g.Score == 0) g.Reason = "Old business. Mostly forgotten."; }
        // Ordinary parts rivals won can be bought again. Rival signatures they hold stay with them.
        foreach (var l in Garage.RivalWon.Values) l.RemoveAll(id => PartList.Find(id)?.Signature == null);
    }
}
