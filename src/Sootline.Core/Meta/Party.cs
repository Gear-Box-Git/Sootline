namespace Sootline.Core;

public sealed class CrewMember { public string Id { get; set; } = ""; public string Name { get; set; } = ""; public string Pilot { get; set; } = MetaRules.Seven; public int Wins { get; set; } }
/// <summary>A saved group of players. Their debts, and the rivals' debts with them, wait for the next night.</summary>
public sealed class Crew { public string Id { get; set; } = ""; public string Name { get; set; } = ""; public List<CrewMember> Members { get; set; } = []; public DebtBook Book { get; set; } = new(); public int Nights { get; set; } }
public sealed class CrewsSave
{
    public List<Crew> Crews { get; set; } = []; public int NextId { get; set; } = 1;
    public Crew Add(string name, IEnumerable<(string name, string pilot)> members)
    {
        var c = new Crew { Id = "crew" + NextId++, Name = name }; int i = 1;
        foreach (var (n, p) in members) c.Members.Add(new() { Id = $"{c.Id}.{i++}", Name = n, Pilot = p });
        Crews.Add(c); return c;
    }
    public bool Remove(string id) => Crews.RemoveAll(c => c.Id == id) > 0;
}

public sealed record Seat(string Id, string Name, string Pilot);
public sealed record PendingPartyDuel(string Owed, string Debtor, int Marks, string Reason);

/// <summary>One evening together: races, table, debts, duels, bets and borrowed parts. Never touches a solo save.</summary>
public sealed partial class PartySession
{
    /// <summary>Four people fit one screen. Over a network everybody has a screen of their own, so the grid is the limit.</summary>
    public const int OnOneScreen = 4, OverNetwork = 8;
    sealed class Lent { public required string Part; public required string Owner; public required string Holder; public int Stamp; }
    readonly Seat[] _seats; readonly DebtBook _book; readonly List<Lent> _parts = []; readonly HashSet<string> _fullTurbo = []; readonly Dictionary<string, string> _bets = [];
    readonly Crew? _crew; readonly string[] _all; int _stamp, _rest; ulong _seed; RaceConfig? _cfg; string[] _order = [];
    public Championship Table { get; } = new();
    public PartyGrudges? Live { get; private set; }
    public PendingPartyDuel? Duel { get; private set; }
    public DebtBook Book => _book; public IReadOnlyList<Seat> Seats => _seats;

    /// <summary>Two seats or more, each with their own craft. Pass a crew to load and keep its debts.</summary>
    public PartySession(IReadOnlyList<Seat> seats, ulong seed, Crew? crew = null, int most = OnOneScreen)
    {
        if (seats.Count < 2 || seats.Count > most || seats.Select(s => s.Pilot).Distinct().Count() != seats.Count || seats.Select(s => s.Id).Distinct().Count() != seats.Count) throw new ArgumentException($"Two to {most} players, each with their own craft.");
        _seats = [.. seats]; _seed = seed; _crew = crew; _book = crew?.Book ?? new(); if (crew != null) crew.Nights++;
        _all = [.. seats.Select(s => s.Id), .. Pilots.All.Select(p => p.Id).Where(p => seats.All(s => s.Pilot != p))];
        foreach (var id in _all) _parts.Add(new() { Part = Modes.HousePart(PilotOf(id)).Id, Owner = id, Holder = id });
    }
    /// <summary>present lists the members who came tonight, in seat order. Without it everyone is here. Whoever stays away keeps their debts.</summary>
    public static PartySession ForCrew(Crew crew, ulong seed, IReadOnlyList<string>? present = null) => new([.. (present == null ? crew.Members : present.Select(id => crew.Members.First(m => m.Id == id))).Select(m => new Seat(m.Id, m.Name, m.Pilot))], seed, crew);
    /// <summary>Guests: "Player 1" and so on, debts forgotten at the end of the night.</summary>
    public static PartySession Guests(IReadOnlyList<string> pilots, ulong seed) => new([.. pilots.Select((p, i) => new Seat("p" + (i + 1), "Player " + (i + 1), p))], seed);

    int SeatOf(string id) => Array.FindIndex(_seats, s => s.Id == id);
    public string PilotOf(string id) => SeatOf(id) is >= 0 and var i ? _seats[i].Pilot : id;
    public string NameOf(string id) => SeatOf(id) is >= 0 and var i ? _seats[i].Name : _crew?.Members.Find(m => m.Id == id)?.Name ?? Speech.Short(id);
    /// <summary>Racer id behind a craft index in the race being run.</summary>
    public string IdOf(int craft) => _order[craft];

    /// <summary>Starters plus whatever they hold tonight. The newest arrival wins a contested slot.</summary>
    public Part[] Loadout(string id)
    {
        var fit = PartList.Starters.ToArray();
        foreach (var l in _parts.Where(l => l.Holder == id).OrderBy(l => l.Stamp)) { var p = PartList.Get(l.Part); fit[(int)p.Slot] = p; }
        return fit;
    }
    Entrant Enter(string id, bool turbo) => new() { PilotId = PilotOf(id), Player = SeatOf(id), Stats = PartList.Stats(Loadout(id)), FullTurboStart = turbo };

    /// <summary>First race draws lots, later ones start in reverse table order so the leader works for it. All eight places are filled.</summary>
    public RaceConfig BuildRace(Course course, SpeedClass cls, RaceMode mode = RaceMode.Race, int laps = 0)
    {
        if (Duel != null) throw new InvalidOperationException("Settle the duel, or skip it, first.");
        var rng = new Rng(_seed++); _order = [.. _all];
        for (int i = _order.Length - 1; i > 0; i--) { int j = rng.Int(i + 1); (_order[i], _order[j]) = (_order[j], _order[i]); }
        if (Table.Entries.Count > 0) { var pos = Table.Table().ToDictionary(r => r.Id, r => r.Place); _order = [.. _order.OrderByDescending(id => pos.GetValueOrDefault(id, 99))]; }
        var grid = _order.Select((id, i) => { var e = Enter(id, _fullTurbo.Contains(id)); return mode != RaceMode.Teams ? e : new Entrant { PilotId = e.PilotId, Player = e.Player, Stats = e.Stats, FullTurboStart = e.FullTurboStart, Team = i % 4 }; }).ToArray();
        _cfg = new() { Course = course, Class = cls, Mode = mode, Laps = laps > 0 ? laps : mode == RaceMode.Elimination ? 5 : 0, Entrants = grid, Seed = _seed };
        Live = NewLive(_cfg); return _cfg;
    }
    PartyGrudges NewLive(RaceConfig cfg) => new(_book, [.. _order.Select((id, i) => new PartyRacer(id, NameOf(id), SeatOf(id) >= 0, cfg.Entrants[i].Team))], cfg.Mode);
    /// <summary>Same grid again: marks and points of the race given up are forgotten. Live is a new object afterwards.</summary>
    public void RestartRace() { if (Live != null) Live = NewLive(_cfg!); }
    /// <summary>Adds the race to the table and works out who must settle it. A race given up needs no call.</summary>
    public PendingPartyDuel? FinishRace(IReadOnlyList<ResultRow> rows)
    {
        var g = Live ?? throw new InvalidOperationException("No race is running."); Live = null; g.Commit(); Table.Add(rows, IdOf, g.AllBonusPoints()); _fullTurbo.Clear(); _bets.Clear();
        if (_crew != null) foreach (var r in rows) if (r.Finished && r.Place == 1 && _crew.Members.Find(m => m.Id == IdOf(r.Craft)) is { } m) m.Wins++;
        if (_rest > 0) { _rest--; return Duel = null; }
        return Duel = g.FindDuel() is { } d ? new(IdOf(d.Owed), IdOf(d.Debtor), d.Marks, d.Reason) : null;
    }

    public bool CanBet(string id) => Duel != null && SeatOf(id) >= 0 && id != Duel.Owed && id != Duel.Debtor;
    /// <summary>Back a winner. May be changed until the duel ends.</summary>
    public bool Bet(string id, string winner) { if (!CanBet(id) || (winner != Duel!.Owed && winner != Duel.Debtor)) return false; _bets[id] = winner; return true; }
    public string? BetOf(string id) => _bets.GetValueOrDefault(id);
    /// <summary>One lap for two. The class goes up if needed so the lap fits inside a minute. Owed starts first.</summary>
    public RaceConfig BuildDuel(Course course, SpeedClass cls)
    {
        var d = Duel ?? throw new InvalidOperationException("No duel is waiting.");
        return new() { Course = course, Class = Modes.DuelClass(course, cls), Mode = RaceMode.Duel, Laps = 1, Entrants = [Enter(d.Owed, false), Enter(d.Debtor, false)], Seed = _seed++ };
    }
    /// <summary>True when the duel must stop: someone is home, or the minute is up.</summary>
    public static bool DuelOver(RaceSim sim) => sim.Over || sim.Clock >= MetaRules.PartyDuelLimit;
    /// <summary>Winner as craft index 0 or 1, or -1 for a dead heat. At the limit whoever is further along wins.</summary>
    public static int DuelWinner(RaceSim sim)
    {
        Craft a = sim.Craft[0], b = sim.Craft[1];
        if (a.Finished && b.Finished) return MathF.Abs(a.FinishTime - b.FinishTime) < .001f ? -1 : a.FinishTime < b.FinishTime ? 0 : 1;
        if (a.Finished != b.Finished) return a.Finished ? 0 : 1;
        double d = a.Progress - b.Progress; return Math.Abs(d) < .05 ? -1 : d > 0 ? 0 : 1;
    }
    /// <summary>Parts the loser could hand over, their own first.</summary>
    public Part[] Spoils(string loser) => [.. _parts.Where(l => l.Holder == loser).OrderByDescending(l => l.Owner == loser).ThenByDescending(l => l.Stamp).Select(l => PartList.Get(l.Part))];

    /// <summary>
    /// Ends the duel. winner is a racer id, or null for a dead heat, which leaves one mark and moves no part.
    /// part may name any of Spoils(loser). Returns the part that moved. Right guesses start the next race on full turbo.
    /// </summary>
    public Part? FinishDuel(string? winner, string? part = null)
    {
        var d = Duel ?? throw new InvalidOperationException("No duel is waiting.");
        if (winner != null && winner != d.Owed && winner != d.Debtor) throw new ArgumentException("Not in this duel.");
        Duel = null; _rest = MetaRules.PartyDuelRest; _book.Set(d.Debtor, d.Owed, winner == null ? 1 : 0);
        if (winner == null) return null;
        foreach (var (who, pick) in _bets) if (pick == winner) _fullTurbo.Add(who);
        string loser = winner == d.Owed ? d.Debtor : d.Owed; var spoils = Spoils(loser); if (spoils.Length == 0) return null;
        var p = spoils.FirstOrDefault(x => x.Id == part) ?? spoils[0]; var l = _parts.First(x => x.Part == p.Id); l.Holder = winner; l.Stamp = ++_stamp; return p;
    }
    /// <summary>Skip a duel nobody wants. The marks stay.</summary>
    public void SkipDuel() { Duel = null; _rest = MetaRules.PartyDuelRest; _bets.Clear(); }
    public bool StartsFull(string id) => _fullTurbo.Contains(id);
}
