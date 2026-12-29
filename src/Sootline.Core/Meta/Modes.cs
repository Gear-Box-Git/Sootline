namespace Sootline.Core;

public enum GameMode : byte { Season, QuickRace, Party, TimeTrial, Duel, Practice }
public sealed record ModeInfo(GameMode Mode, string Name, string Blurb, int MinPlayers, int MaxPlayers, bool Weapons, bool UsesGrudges, bool UsesGhosts, bool SavesProgress);

public static class Modes
{
    public static readonly ModeInfo[] All =
    [
        new(GameMode.Season, "Season", "Sixteen nights, seven rivals, one road out.", 1, 1, true, true, false, true),
        new(GameMode.QuickRace, "Quick race", "Any open course, any open class. Nobody remembers it tomorrow.", 1, 4, true, false, false, false),
        new(GameMode.Party, "Party", "Two to four on one screen. Hits are owed, and owed hits are collected.", 2, 4, true, true, false, true),
        new(GameMode.TimeTrial, "Time trial", "You, the road, and your own best run just ahead.", 1, 1, false, false, true, true),
        new(GameMode.Duel, "Duel", "One lap, two craft.", 1, 2, true, false, false, false),
        new(GameMode.Practice, "Practice", "No clock and nobody to beat. Try every move.", 1, 1, false, false, false, false),
    ];
    public static ModeInfo Get(GameMode m) => All[(int)m];
    public static string ClassNote(SpeedClass c) => $"About {MathF.Round(Tuning.ClassSpeed[(int)c] * Tuning.DialKmh / 10) * 10:0} km/h. " + c switch { SpeedClass.Rated => "What the plate says.", SpeedClass.Overdue => "What it does with the inspection missed.", SpeedClass.Unsafe => "What it does with the plate removed.", _ => "What it does when nobody is counting." };

    /// <summary>Standard craft for everyone: a rival carries their signature part, Seven the Tarrow kettle.</summary>
    public static Part HousePart(string pilot) => pilot == MetaRules.Seven ? PartList.Get("main.kettle") : PartList.Signature(pilot) ?? PartList.Get("main.kettle");
    static CraftStats House(string pilot) => PartList.Stats([HousePart(pilot)]);

    /// <summary>Players first in the list keep player numbers 0-3; open places go to rivals nobody picked. Players start at the back.</summary>
    public static RaceConfig Quick(Course course, SpeedClass cls, RaceMode mode, IReadOnlyList<string> playerPilots, ulong seed, int size = 8, int laps = 0)
    {
        if (playerPilots.Count is < 1 or > 4 || playerPilots.Distinct().Count() != playerPilots.Count) throw new ArgumentException("One to four players, each with their own craft.");
        var rng = new Rng(seed); var free = Pilots.All.Skip(1).Select(p => p.Id).Where(id => !playerPilots.Contains(id)).ToList(); if (!playerPilots.Contains(MetaRules.Seven)) free.Add(MetaRules.Seven);
        var grid = new List<Entrant>();
        while (grid.Count + playerPilots.Count < size && free.Count > 0) { int i = rng.Int(free.Count); grid.Add(new() { PilotId = free[i], Stats = House(free[i]), Team = mode == RaceMode.Teams ? grid.Count % 4 : -1 }); free.RemoveAt(i); }
        for (int i = 0; i < playerPilots.Count; i++) grid.Add(new() { PilotId = playerPilots[i], Stats = House(playerPilots[i]), Player = i, Team = mode == RaceMode.Teams ? grid.Count % 4 : -1 });
        return new() { Course = course, Class = cls, Mode = mode, Laps = laps > 0 ? laps : mode == RaceMode.Elimination ? 5 : 0, Entrants = [.. grid], Seed = seed };
    }
    /// <summary>Two craft, one lap. The second pilot may be a player or a rival.</summary>
    public static RaceConfig Duel(Course course, SpeedClass cls, string pilot, string other, bool otherIsPlayer, ulong seed) => new()
    { Course = course, Class = cls, Mode = RaceMode.Duel, Laps = 1, Seed = seed, Entrants = [new() { PilotId = pilot, Stats = House(pilot), Player = 0 }, new() { PilotId = other, Stats = House(other), Player = otherIsPlayer ? 1 : -1 }] };
    /// <summary>Everyone runs trials in a standard craft, so times mean the same thing in every save.</summary>
    public static RaceConfig TimeTrial(Course course, SpeedClass cls) => new() { Course = course, Class = cls, Mode = RaceMode.TimeAttack, Weapons = false, Entrants = [new() { PilotId = MetaRules.Seven, Player = 0 }] };
    public static RaceConfig Practice(Course course, SpeedClass cls, CraftStats stats) => new() { Course = course, Class = cls, Mode = RaceMode.Practice, Weapons = false, Entrants = [new() { PilotId = MetaRules.Seven, Player = 0, Stats = stats }] };

    /// <summary>Slowest class, from the asked one up, in which one lap fits in a party duel.</summary>
    public static SpeedClass DuelClass(Course course, SpeedClass asked)
    {
        for (var c = asked; c < SpeedClass.Unlicensed; c++) if ((course.LapLength + 30) / (Tuning.ClassSpeed[(int)c] * .92f) + 2 <= MetaRules.PartyDuelLimit - 4) return c;
        return SpeedClass.Unlicensed;
    }
    /// <summary>The Long Haul has no laps, so its quarrels are settled at Flare Row.</summary>
    public static string DuelCourse(string courseId) => courseId == "haul" ? "stacks1" : courseId;
}
