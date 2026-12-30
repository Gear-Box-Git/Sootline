using System.Text.Json;
using Sootline.Core;
namespace Sootline.Net;

public enum RoomPhase : byte { Lobby, Race, Results, Backing, Duel, Spoils }

/// <summary>One person in the room. Key names them in the night's books, so someone who drops out and comes back finds their debts again.</summary>
public sealed class Member
{
    public int Id { get; set; } public string Key { get; set; } = ""; public string Name { get; set; } = ""; public string Pilot { get; set; } = ""; public string Paint { get; set; } = "";
    public bool Ready { get; set; } public bool Loaded { get; set; }
    /// <summary>Round trip to the host in milliseconds.</summary>
    public int Ping { get; set; }
}
public sealed class RoomRules
{
    public string Course { get; set; } = "stacks1"; public SpeedClass Class { get; set; } = SpeedClass.Rated; public RaceMode Mode { get; set; } = RaceMode.Race; public int Laps { get; set; } public Difficulty Level { get; set; } = Difficulty.Normal;
    /// <summary>Goes on to the next course after every race.</summary>
    public bool InTurn { get; set; } = true;
    public static readonly RaceMode[] Modes = [RaceMode.Race, RaceMode.Elimination, RaceMode.Teams];
    public RoomRules Checked()
    {
        if (!SeasonPlan.CourseIds.Contains(Course)) Course = SeasonPlan.CourseIds[0]; if (!Enum.IsDefined(Class)) Class = SpeedClass.Rated; if (!Modes.Contains(Mode)) Mode = RaceMode.Race; Laps = Math.Clamp(Laps, 0, 5); if (!Enum.IsDefined(Level)) Level = Difficulty.Normal; return this;
    }
}

/// <summary>Everything a machine needs to put the same race on its own road.</summary>
public sealed class RaceTicket
{
    public sealed class Place { public string Pilot { get; set; } = ""; public int Player { get; set; } = -1; public int Team { get; set; } = -1; public bool Full { get; set; } public bool Mast { get; set; } public float[] Stats { get; set; } = []; }
    public byte Id { get; set; } public string Course { get; set; } = ""; public SpeedClass Class { get; set; } public RaceMode Mode { get; set; } public int Laps { get; set; } public ulong Seed { get; set; } public float Countdown { get; set; } public List<Place> Grid { get; set; } = [];
    public static RaceTicket Of(RaceConfig c, byte id) => new() { Id = id, Course = c.Course.Id, Class = c.Class, Mode = c.Mode, Laps = c.Laps, Seed = c.Seed, Countdown = c.Countdown, Grid = [.. c.Entrants.Select(e => new Place { Pilot = e.PilotId, Player = e.Player, Team = e.Team, Full = e.FullTurboStart, Mast = e.HasMast, Stats = Take(e.Stats) })] };
    static float[] Take(CraftStats s) => [s.Speed, s.Accel, s.Turbo, s.Shield, s.Rockets, s.Grip, s.Hull, s.Slam];
    static CraftStats Give(float[] f) => new() { Speed = f[0], Accel = f[1], Turbo = f[2], Shield = f[3], Rockets = f[4], Grip = f[5], Hull = f[6], Slam = f[7] };
    /// <summary>The race itself. Throws ArgumentException if the ticket makes no sense, because it came from another machine.</summary>
    public RaceConfig Open()
    {
        bool people = Grid.Where(p => p.Player >= 0).Select(p => p.Player).Distinct().Count() == Grid.Count(p => p.Player >= 0);
        if (!SeasonPlan.CourseIds.Contains(Course) || !Enum.IsDefined(Class) || Mode is not (RaceMode.Race or RaceMode.Elimination or RaceMode.Teams or RaceMode.Duel) || Laps is < 0 or > 9 || !(Countdown is >= 1 and <= 10) || Grid.Count is < 2 or > 8 || !people) throw new ArgumentException("This race cannot be run.");
        foreach (var p in Grid) if (Array.TrueForAll(Pilots.All, x => x.Id != p.Pilot) || p.Player is < -1 or > 7 || p.Team is < -1 or > 3 || p.Stats is not { Length: 8 } || p.Stats.Any(s => !(s is >= .25f and <= 4))) throw new ArgumentException("This grid cannot be raced.");
        return new() { Course = CourseLibrary.Get(Course), Class = Class, Mode = Mode, Laps = Laps, Seed = Seed, Countdown = Countdown, Entrants = [.. Grid.Select(p => new Entrant { PilotId = p.Pilot, Player = p.Player, Team = p.Team, FullTurboStart = p.Full, HasMast = p.Mast, Stats = Give(p.Stats) })] };
    }
}
/// <summary>How the last race ended.</summary>
public sealed class RaceReport { public string Course { get; set; } = ""; public RaceMode Mode { get; set; } public ResultRow[] Rows { get; set; } = []; public int[] Bonus { get; set; } = []; public string[] Notes { get; set; } = []; }
/// <summary>How the last duel ended. Winner is null after a dead heat; Part is null until it is chosen.</summary>
public sealed class DuelReport { public string? Winner { get; set; } public string? Loser { get; set; } public bool Settled { get; set; } public string? Part { get; set; } public string[] Right { get; set; } = []; }

/// <summary>The whole room as the host sees it. It is sent whole whenever something in it changes: that is seldom, and nothing can get out of step.</summary>
public sealed class RoomState
{
    public RoomPhase Phase { get; set; } public List<Member> People { get; set; } = []; public RoomRules Rules { get; set; } = new(); public NightState? Night { get; set; } public int Races { get; set; }
    public RaceTicket? Ticket { get; set; } public RaceReport? Last { get; set; } public DuelReport? Duel { get; set; }
    /// <summary>Seconds until the page goes on by itself, or 0.</summary>
    public double Left { get; set; }

    internal static readonly JsonSerializerOptions Json = new() { MaxDepth = 16, DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull, NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals };
    internal byte[] Pack() => JsonSerializer.SerializeToUtf8Bytes(this, Json);
    /// <summary>Reads what a host sent. Null if it makes no sense.</summary>
    internal static RoomState? Unpack(ReadOnlySpan<byte> data, out PartySession? night, out RaceConfig? race)
    {
        night = null; race = null;
        // The other machine may run anything at all, so whatever goes wrong in here means the same: this is not a room.
        try
        {
            var s = JsonSerializer.Deserialize<RoomState>(data, Json); if (s == null || !Enum.IsDefined(s.Phase) || s.People.Count is 0 or > PartySession.OverNetwork || s.People.Select(p => p.Id).Distinct().Count() != s.People.Count) return null;
            foreach (var p in s.People) { p.Name = Names.Clean(p.Name); if (Array.TrueForAll(Pilots.All, x => x.Id != p.Pilot)) return null; } s.Rules.Checked();
            if (s.Night != null) { foreach (var x in s.Night.Seats) if (x.Name != Names.Clean(x.Name)) return null; night = PartySession.Load(s.Night); } if (s.Ticket != null) race = s.Ticket.Open();
            bool racing = s.Phase is RoomPhase.Race or RoomPhase.Duel; if (racing && (race == null || night == null) || s.Phase == RoomPhase.Race && night!.Save().Order.Length != race!.Entrants.Length || s.Phase is RoomPhase.Backing or RoomPhase.Duel && night?.Duel == null) return null;
            if (s.Phase == RoomPhase.Results && (night == null || s.Last == null)) return null;
            if (s.Last is { } l && (!SeasonPlan.CourseIds.Contains(l.Course) || night == null || l.Rows.Length != night.Save().Order.Length || l.Bonus.Length != l.Rows.Length || l.Rows.Any(r => r.Craft < 0 || r.Craft >= l.Rows.Length || Array.TrueForAll(Pilots.All, x => x.Id != r.PilotId)) || l.Notes.Length > 8 || l.Notes.Any(n => n.Length > 200))) s.Last = s.Phase == RoomPhase.Results ? throw new ArgumentException("These results fit no race.") : null;
            if (s.Phase == RoomPhase.Spoils && (night == null || s.Duel == null || s.Duel.Winner != null && (!Known(night, s.Duel.Winner) || !Known(night, s.Duel.Loser)) || s.Duel.Part is { } part && PartList.Find(part) == null)) return null;
            return s;
        }
        catch (Exception e) when (e is JsonException or ArgumentException or NullReferenceException or InvalidOperationException or KeyNotFoundException or IndexOutOfRangeException) { return null; }
    }
    static bool Known(PartySession n, string? id) => id != null && (n.Seats.Any(s => s.Id == id) || Pilots.All.Any(p => p.Id == id));
}

/// <summary>What someone asks of the host.</summary>
public sealed class Wish
{
    /// <summary>The page this was asked on. What comes too late, when everyone has moved on, does not count.</summary>
    public RoomPhase Page { get; set; } public string Do { get; set; } = ""; public string Text { get; set; } = ""; public bool On { get; set; }
    internal byte[] Pack() => JsonSerializer.SerializeToUtf8Bytes(this, RoomState.Json);
    internal static Wish? Unpack(ReadOnlySpan<byte> d) { if (d.Length > 2000) return null; try { var w = JsonSerializer.Deserialize<Wish>(d, RoomState.Json); return w is { Do: not null, Text: not null } ? w : null; } catch (JsonException) { return null; } }
}
