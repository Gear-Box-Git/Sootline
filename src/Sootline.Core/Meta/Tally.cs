namespace Sootline.Core;

/// <summary>Things worth counting about one racer. Bonus goals and paints are thresholds on these.</summary>
public enum Stat : byte
{
    RocketHits, SlamHits, WaterHits, ChargeHits, Reflects, Blocks, Covers, Wrecks, WrecksCaused, GatesPassed, GatesMissed, Strikes, Passes, Bursts,
    Grounded, Overtakes, AirTenths, Pads, WallKnocks, CleanRace,
    Races, Wins, Podiums, ChargedFinishes, DuelsWon, DuelsLost, PartsFitted, PartsSold, PartsReturned, SeasonsWon, MostAllies, MostFeuds
}

/// <summary>Counts one craft's race from events. Also used for bonus goals shown live.</summary>
public sealed class RaceTally(int craft)
{
    readonly int[] _n = new int[Enum.GetValues<Stat>().Length]; readonly HitReader _hits = new();
    public int this[Stat s] => _n[(int)s];
    public void Consume(List<RaceEvent> events)
    {
        for (int i = 0; i < events.Count; i++)
        {
            var e = events[i];
            if (_hits.TryRead(e, out var kind, out _) && e.A == craft) Add(kind switch { MarkKind.Slam => Stat.SlamHits, MarkKind.WaterWall => Stat.WaterHits, MarkKind.Charge => Stat.ChargeHits, _ => Stat.RocketHits });
            bool a = e.A == craft, b = e.B == craft;
            switch (e.Kind)
            {
                case Ev.RocketReflected when a: Add(Stat.Reflects); break;
                case Ev.RocketBlocked when a: Add(Stat.Blocks); break;
                case Ev.RocketCovered when a: Add(Stat.Covers); break;
                case Ev.Wrecked: if (b) Add(Stat.Wrecks); else if (a) Add(Stat.WrecksCaused); break;
                case Ev.GatePassed when a: Add(Stat.GatesPassed); break;
                case Ev.GateMissed when a: Add(Stat.GatesMissed); break;
                case Ev.Strike when b: Add(Stat.Strikes); break;
                case Ev.ChargePassed when a: Add(Stat.Passes); break;
                case Ev.ChargeBurst when b: Add(Stat.Bursts); break;
                case Ev.ChargeGrounded when a && e.Value < .5f: Add(Stat.Grounded); break;
                case Ev.Overtake when a: Add(Stat.Overtakes); break;
                case Ev.Landed when a: Add(Stat.AirTenths, (int)(e.Value * 10)); break;
                case Ev.PadTaken when a: Add(Stat.Pads); break;
                case Ev.WallHit when a && e.Value > .3f: Add(Stat.WallKnocks); break;
            }
        }
    }
    void Add(Stat s, int n = 1) => _n[(int)s] += n;
    /// <summary>Fills in the parts only the result knows. Call once.</summary>
    public void Close(ResultRow row, bool solo = false)
    {
        Add(Stat.Races);
        // Alone against the clock, first place means nothing.
        if (!solo && row.Finished && row.Place == 1) Add(Stat.Wins); if (!solo && row.Finished && row.Place <= 3) Add(Stat.Podiums);
        if (row.DoubledByCharge) Add(Stat.ChargedFinishes); if (row.Finished && this[Stat.Wrecks] == 0) Add(Stat.CleanRace);
    }
    public void AddTo(Dictionary<string, int> totals) { foreach (var s in Enum.GetValues<Stat>()) if (_n[(int)s] != 0) Totals.Add(totals, s, _n[(int)s]); }
}
/// <summary>Lifetime counts, stored by name so new stats never break an old save.</summary>
public static class Totals
{
    public static int Get(Dictionary<string, int> t, Stat s) => t.GetValueOrDefault(s.ToString());
    public static void Add(Dictionary<string, int> t, Stat s, int n = 1) => t[s.ToString()] = Get(t, s) + n;
    public static void Max(Dictionary<string, int> t, Stat s, int n) => t[s.ToString()] = Math.Max(Get(t, s), n);
}

/// <summary>A paint is earned by reaching a count, never bought.</summary>
public sealed record Paint(string Id, string Name, string Body, string Trim, Stat Need, int Count, string How);
public static class Paints
{
    public static readonly Paint[] All =
    [
        new("yard", "Yard red", "#a5311c", "#d9cfbb", Stat.Races, 0, "Yours from the start."),
        new("soot", "Soot black", "#26241f", "#8f3118", Stat.Races, 10, "Run 10 races."),
        new("bone", "Bone and rust", "#d9cfbb", "#8f3118", Stat.Podiums, 5, "Finish in the first three 5 times."),
        new("lamp", "Lamp yellow", "#d99a3a", "#26241f", Stat.Wins, 5, "Win 5 races."),
        new("clinic", "Clinic white", "#c9cdbf", "#3f5d78", Stat.Covers, 8, "Shield others from 8 rockets."),
        new("mirror", "Return to sender", "#7d8a8f", "#d13f24", Stat.Reflects, 10, "Throw back 10 rockets."),
        new("storm", "Storm green", "#6a705f", "#c9d6ff", Stat.ChargedFinishes, 3, "Cross the line 3 times with a live charge."),
        new("hazard", "Hazard stripe", "#c8981e", "#1c1a18", Stat.SlamHits, 25, "Land 25 slams."),
        new("teal", "Oil teal", "#1d4a44", "#ffc68c", Stat.AirTenths, 600, "Spend a full minute in the air."),
        new("tide", "Low tide", "#5d6f5c", "#e7dcc4", Stat.WaterHits, 8, "Catch 8 rivals with a wall of water."),
        new("primer", "Bare primer", "#7c8577", "#57534c", Stat.CleanRace, 12, "Finish 12 races without a wreck."),
        new("magpie", "Magpie", "#2c3036", "#e7e2d6", Stat.PartsFitted, 4, "Fit 4 parts won in duels."),
        new("truce", "White flag", "#e3ded0", "#9fc79a", Stat.PartsReturned, 3, "Give back 3 parts won in duels."),
        new("bench", "The long bench", "#48693f", "#d9cfbb", Stat.MostAllies, 4, "Have 4 allies at once."),
        new("warpaint", "Seven to one", "#6d1a12", "#ff9a2e", Stat.MostFeuds, 4, "Have 4 feuds at once."),
        new("line", "Soot Line", "#3a3d3f", "#ffc68c", Stat.SeasonsWon, 1, "Win The Long Haul."),
        new("unlicensed", "Unlicensed", "#1b1b1f", "#7db8ff", Stat.SeasonsWon, 2, "Win The Long Haul in two seasons."),
    ];
    public static Paint Get(string? id) => Array.Find(All, p => p.Id == id) ?? All[0];
    public static bool Earned(Paint p, Dictionary<string, int> totals) => Totals.Get(totals, p.Need) >= p.Count;
}
