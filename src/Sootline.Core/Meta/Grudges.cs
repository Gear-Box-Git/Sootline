namespace Sootline.Core;

public enum GrudgeBand : byte { Ally, Warm, Even, Sore, Feud }

public sealed class RivalGrudge
{
    public int Score { get; set; }
    /// <summary>Why the score is what it is, in the player's words: "You hit her with a Hound."</summary>
    public string Reason { get; set; } = "";
    public MarkKind LastKind { get; set; } = MarkKind.Opening;
    /// <summary>Order of the latest change. Breaks ties between rivals who both want a duel.</summary>
    public int Stamp { get; set; }
    public int Cooldown { get; set; }
    public int HitsBySeven { get; set; }
    public int HitsOnSeven { get; set; }
    public int Favours { get; set; }
}

/// <summary>Lasting damage. By gives the paint colour, Spot (0-23) and Size (0-1) give the place and length of the scrape.</summary>
public sealed record Scar(string On, string By, MarkKind Kind, int Spot, float Size, int Race);

public sealed class GrudgeState
{
    public Dictionary<string, RivalGrudge> Rivals { get; set; } = [];
    public List<Scar> Scars { get; set; } = [];
    public int Races { get; set; }
    public int Stamp { get; set; }
    /// <summary>Scars ever made. Feeds their placement, so two in a row never land on the same spot by default.</summary>
    public int ScarCount { get; set; }

    public static GrudgeState New()
    {
        var s = new GrudgeState();
        foreach (var p in Pilots.All) if (p.Id != MetaRules.Seven) s.Rivals[p.Id] = new() { Reason = "No history. Yet." };
        s.Rivals["vex"].Score = 2; s.Rivals["vex"].Reason = "You drew the grid slot she wanted.";
        s.Rivals["doc"].Score = 1; s.Rivals["doc"].Reason = "You still owe him for a coil.";
        s.Rivals["hob"].Score = -1; s.Rivals["hob"].Reason = "You lent him a fuse once.";
        return s;
    }
    public RivalGrudge Get(string rival) { if (!Rivals.TryGetValue(rival, out var g)) Rivals[rival] = g = new(); return g; }
    public int Score(string rival) => Rivals.TryGetValue(rival, out var g) ? g.Score : 0;
    public void Set(string rival, int score, MarkKind why, string reason)
    {
        var g = Get(rival); g.Score = Math.Clamp(score, MetaRules.MinScore, MetaRules.MaxScore); g.LastKind = why; g.Reason = reason; g.Stamp = ++Stamp;
    }
    public static GrudgeBand Band(int score) => score switch { <= -2 => GrudgeBand.Ally, -1 => GrudgeBand.Warm, 0 => GrudgeBand.Even, < MetaRules.DuelAt => GrudgeBand.Sore, _ => GrudgeBand.Feud };

    /// <summary>The rival who demands a duel now, or null. Highest score first, then the freshest wound.</summary>
    public string? Challenger() => Rivals.Where(r => r.Value.Score >= MetaRules.DuelAt && r.Value.Cooldown <= 0)
        .OrderByDescending(r => r.Value.Score).ThenByDescending(r => r.Value.Stamp).ThenBy(r => r.Key, StringComparer.Ordinal).Select(r => r.Key).FirstOrDefault();

    /// <summary>Rows for the grudge list, worst first.</summary>
    public GrudgeRow[] Rows() => [.. Rivals.OrderByDescending(r => r.Value.Score).ThenByDescending(r => r.Value.Stamp).ThenBy(r => r.Key, StringComparer.Ordinal).Select(r =>
    {
        bool duel = r.Value.Score >= MetaRules.DuelAt && r.Value.Cooldown <= 0;
        string tail = duel ? " Wants a duel." : r.Value.LastKind == MarkKind.Favour && r.Value.Score < 0 ? $" {Speech.Cap(Speech.Subject(r.Key))}'ll cover you." : "";
        return new GrudgeRow(r.Key, r.Value.Score, Band(r.Value.Score), r.Value.Reason + tail, duel);
    })];

    /// <summary>Adds a scar. Old ones fade first, and scars that tell Seven's story outlast the rest.</summary>
    public void AddScar(string on, string by, MarkKind kind, float size)
    {
        // Spot depends only on saved state, so the same history always gives the same craft.
        ulong seed = 17; foreach (char c in on + by) seed = seed * 31 + c;
        var rng = new Rng(seed + (ulong)(++ScarCount * 977));
        Scars.Add(new(on, by, kind, rng.Int(MetaRules.ScarSpots), size, Races));
        if (Scars.Count(s => s.On == on) <= MetaRules.MaxScars) return;
        int drop = on == MetaRules.Seven ? -1 : Scars.FindIndex(s => s.On == on && s.By != MetaRules.Seven);
        Scars.RemoveAt(drop >= 0 ? drop : Scars.FindIndex(s => s.On == on));
    }
    public IEnumerable<Scar> ScarsOn(string pilot) => Scars.Where(s => s.On == pilot);
}
public readonly record struct GrudgeRow(string Rival, int Score, GrudgeBand Band, string Text, bool WantsDuel);

/// <summary>One thing the player should hear about. Delta is 0 when it was noted but moved nothing.</summary>
public readonly record struct GrudgeChange(string Rival, MarkKind Kind, int Delta, int Score, string Text, bool ByRival, float Clock);

/// <summary>How a rival treats Seven, for the driver code. 0 to 1 unless noted.</summary>
public readonly record struct Attitude(float AimAtSeven, float SlamSeven, float CoverSeven, float HoldFire, float PassChargeToSeven, float GiveRoom)
{
    /// <summary>Allies hold fire and cover; feuds pick Seven over a better target. Nobody gets extra speed from it.</summary>
    public static Attitude For(int score) => Math.Clamp(score, MetaRules.MinScore, MetaRules.MaxScore) switch
    {
        -3 => new(0, 0, 1, 1, 0, 1), -2 => new(0, 0, .8f, .9f, 0, .8f), -1 => new(.1f, .05f, .45f, .5f, .1f, .5f), 0 => new(.25f, .2f, .1f, .1f, .25f, .3f),
        1 => new(.38f, .32f, 0, 0, .4f, .2f), 2 => new(.5f, .45f, 0, 0, .55f, .1f), 3 => new(.65f, .6f, 0, 0, .7f, 0), 4 => new(.82f, .8f, 0, 0, .85f, 0), _ => new(1, 1, 0, 0, 1, 0)
    };
}

/// <summary>
/// Watches one solo race. Nothing touches the saved state until Commit, so quitting or restarting mid-race leaves no trace.
/// </summary>
public sealed class GrudgeTracker
{
    readonly GrudgeState _state; readonly string[] _id; readonly int[] _team; readonly bool _scores, _on; readonly int _seven;
    readonly int[] _start, _live, _by, _on7, _fav, _held; readonly MarkKind[] _why; readonly string[] _reason; readonly bool[] _moved;
    readonly List<(int on, int by, MarkKind kind, float size)> _scars = [];
    readonly HitReader _hits = new(); bool _done;
    /// <summary>Everything so far this race, oldest first.</summary>
    public List<GrudgeChange> Changes { get; } = [];
    int _drained;

    /// <summary>Scores do not move in a duel (it is the settling), nor in practice.</summary>
    public GrudgeTracker(GrudgeState state, IReadOnlyList<Entrant> entrants, RaceMode mode)
    {
        _state = state; int n = entrants.Count; _id = [.. entrants.Select(e => e.PilotId)]; _team = [.. entrants.Select(e => e.Team)];
        _seven = Array.IndexOf(_id, MetaRules.Seven); _on = mode != RaceMode.Practice; _scores = _on && mode != RaceMode.Duel;
        _start = [.. _id.Select(state.Score)]; _live = [.. _start]; _by = new int[n]; _on7 = new int[n]; _fav = new int[n]; _held = new int[n];
        _why = new MarkKind[n]; _reason = new string[n]; _moved = new bool[n];
    }
    public int Score(int craft) => craft == _seven ? 0 : _live[craft];
    public int StartScore(int craft) => craft == _seven ? 0 : _start[craft];
    public Attitude AttitudeOf(int craft) => Attitude.For(Score(craft));
    /// <summary>Times Seven has hit this craft this race. The radio uses it for "first" and "again".</summary>
    public int HitsBySeven(int craft) => _by[craft];

    /// <summary>Feed RaceSim.Events after every tick.</summary>
    public void Consume(List<RaceEvent> events, float clock)
    {
        if (!_on || _done) return;
        for (int i = 0; i < events.Count; i++)
        {
            var e = events[i];
            if (e.Kind == Ev.RocketCovered) { Favour(e.A, e.B, e.C, clock); continue; }
            if (e.Kind == Ev.RocketBlocked && e.Value == 0 && e.A == _seven && e.B >= 0 && e.B != _seven) _held[e.B]++;
            if (!_hits.TryRead(e, out var kind, out bool reflected) || reflected) continue;
            if (_team[e.A] >= 0 && _team[e.A] == _team[e.B]) continue;
            Mark(e.A, e.B, kind, clock);
        }
    }
    /// <summary>Changes not handed out before, for the HUD feed.</summary>
    public bool TryNext(out GrudgeChange change)
    {
        if (_drained < Changes.Count) { change = Changes[_drained++]; return true; }
        change = default; return false;
    }

    void Mark(int by, int on, MarkKind kind, float clock)
    {
        int pair = 0; foreach (var s in _scars) if (s.on == on && s.by == by) pair++;
        if (pair < MetaRules.MaxScarsPerRacePair) _scars.Add((on, by, kind, kind == MarkKind.Slam ? .85f : kind == MarkKind.Charge ? .7f : kind == MarkKind.WaterWall ? .35f : .55f));
        if (by == _seven)
        {
            _by[on]++; string id = _id[on], means = Speech.Means(kind), obj = Speech.Object(id);
            int d = Move(on, 1, kind, $"You hit {obj} {means}.");
            Changes.Add(new(id, kind, d, _live[on], d != 0 ? $"{Speech.Short(id)} {Speech.Signed(d)}: you hit {obj} {means}" : $"{Speech.Short(id)}: hit {means}. No change", false, clock));
        }
        else if (on == _seven) { _on7[by]++; Changes.Add(new(_id[by], kind, 0, _live[by], $"{Speech.Short(_id[by])} hit you {Speech.Means(kind)}", true, clock)); }
    }
    void Favour(int shield, int saved, int shooter, float clock)
    {
        if (shield < 0 || saved < 0 || shield == saved) return;
        if (shield == _seven)
        {
            string id = _id[saved]; _fav[saved]++;
            int d = Move(saved, -1, MarkKind.Favour, $"You shielded {Speech.Object(id)}.");
            string from = shooter >= 0 && shooter != _seven ? $" from {Speech.Short(_id[shooter])}" : "";
            Changes.Add(new(id, MarkKind.Favour, d, _live[saved], d != 0 ? $"{Speech.Short(id)} {Speech.Signed(d)}: you shielded {Speech.Object(id)}{from}" : $"{Speech.Short(id)}: shielded{from}. No change", false, clock));
        }
        // A rival covering Seven is their choice and costs Seven nothing, but it deserves a mention.
        else if (saved == _seven) Changes.Add(new(_id[shield], MarkKind.Favour, 0, _live[shield], $"{Speech.Short(_id[shield])} covered you", true, clock));
    }
    int Move(int craft, int d, MarkKind why, string reason)
    {
        if (!_scores) return 0;
        int want = Math.Clamp(_live[craft] + d, Math.Max(MetaRules.MinScore, _start[craft] - MetaRules.RaceSwing), Math.Min(MetaRules.MaxScore, _start[craft] + MetaRules.RaceSwing));
        int moved = want - _live[craft]; _live[craft] = want;
        // The latest act is the reason they remember, even when the score is already at its limit.
        _why[craft] = why; _reason[craft] = reason; _moved[craft] = true;
        return moved;
    }

    /// <summary>
    /// After a race in which Seven left this rival alone. A hit taken and not returned settles something, a rocket stopped and not returned earns respect, and small grudges cool.
    /// Anyone angry enough for a duel stays angry, and the grudge a season opens with waits for its first real reason.
    /// </summary>
    void Rest(int i, RivalGrudge g)
    {
        string id = _id[i], name = Speech.Short(id); int s = g.Score;
        if (s >= MetaRules.DuelAt || _team[i] >= 0 && _team[i] == _team[_seven]) return;
        bool held = _held[i] > 0 && s > MetaRules.HeldFloor, letGo = held || _on7[i] > 0 && s > MetaRules.LetGoFloor;
        if (!letGo && (s is <= 0 or >= MetaRules.CoolBelow || g.LastKind == MarkKind.Opening)) return;
        var kind = letGo ? MarkKind.LetGo : MarkKind.Cooled; _state.Set(id, s - 1, kind, held ? $"You stopped {(Speech.Subject(id) == "she" ? "her" : "his")} rocket and left it at that." : letGo ? $"You let {Speech.Object(id)} off." : "It is cooling."); _live[i] = s - 1;
        Changes.Add(new(id, kind, -1, s - 1, held ? $"{name} -1: you blocked and did not hit back" : letGo ? $"{name} -1: you did not hit back" : $"{name} -1: left alone, cooling off", false, -1));
    }

    /// <summary>A team race won with someone makes them a friend. Call after Commit, once for each event.</summary>
    public void WonTogether()
    {
        for (int i = 0; i < _id.Length; i++)
        {
            if (i == _seven || _team[i] < 0 || _team[i] != _team[_seven]) continue;
            int was = _state.Score(_id[i]), now = Math.Max(MetaRules.MinScore, was - 1); _state.Set(_id[i], now, MarkKind.Favour, $"You won with {Speech.Object(_id[i])}."); _live[i] = now;
            Changes.Add(new(_id[i], MarkKind.Favour, now - was, now, now < was ? $"{Speech.Short(_id[i])} -1: you won together" : $"{Speech.Short(_id[i])}: you won together", false, -1));
        }
    }

    /// <summary>Writes the race into the saved state. Call once, when the race has been run to its end.</summary>
    public void Commit()
    {
        if (_done || !_on) { _done = true; return; }
        _done = true; _state.Races++;
        for (int i = 0; i < _id.Length; i++)
        {
            if (i == _seven) continue;
            var g = _state.Get(_id[i]); g.HitsBySeven += _by[i]; g.HitsOnSeven += _on7[i]; g.Favours += _fav[i];
            // Blows returned with interest: the race itself settled part of it.
            if (_scores && _live[i] > _start[i] && _on7[i] > _by[i])
            {
                string name = Speech.Short(_id[i]); _live[i]--; _why[i] = MarkKind.Square; _reason[i] = $"{Speech.Cap(Speech.Subject(_id[i]))} gave more than you did."; Changes.Add(new(_id[i], MarkKind.Square, -1, _live[i], $"{name} -1: {Speech.Subject(_id[i])} hit you more than you hit {Speech.Object(_id[i])}", false, -1));
            }
            if (_moved[i]) _state.Set(_id[i], _live[i], _why[i], _reason[i]); else if (_scores) Rest(i, g);
        }
        // A duel does not use up its own cooldown.
        if (_scores) foreach (var g in _state.Rivals.Values) if (g.Cooldown > 0) g.Cooldown--;
        foreach (var s in _scars) _state.AddScar(_id[s.on], _id[s.by], s.kind, s.size);
    }
}
