namespace Sootline.Core;

/// <summary>From owes To this many payback hits.</summary>
public sealed class Debt
{
    public string From { get; set; } = ""; public string To { get; set; } = ""; public int Marks { get; set; }
    public string Reason { get; set; } = ""; public int Stamp { get; set; }
}
/// <summary>Debts by id. A saved crew keeps one between nights. Racers who are away keep theirs until they return.</summary>
public sealed class DebtBook
{
    public List<Debt> Debts { get; set; } = []; public int Stamp { get; set; }
    public int Owes(string from, string to) => Find(from, to)?.Marks ?? 0;
    public Debt? Find(string from, string to) => Debts.Find(d => d.From == from && d.To == to);
    public void Set(string from, string to, int marks, string? reason = null)
    {
        marks = Math.Clamp(marks, 0, MetaRules.MaxMarks); var d = Find(from, to);
        if (marks == 0) { if (d != null) Debts.Remove(d); return; }
        // Debts cancel head to head, so a pair only ever owes in one direction.
        Debts.RemoveAll(x => x.From == to && x.To == from);
        if (d == null) Debts.Add(d = new() { From = from, To = to });
        d.Marks = marks; d.Stamp = ++Stamp; if (reason != null) d.Reason = reason;
    }
    public void Wipe() => Debts.Clear();
}

/// <summary>Id is stable across nights (crew member id or pilot id). Name is what the screen says: "Player 2", "Vex".</summary>
public sealed record PartyRacer(string Id, string Name, bool Human, int Team = -1);

public enum PartyEvent : byte { NewMark, AtCap, Payback, Reflected, Covered, CoveredOnly }
/// <summary>By did it to On. Marks is what is still owed between them afterwards.</summary>
public readonly record struct PartyChange(PartyEvent What, int By, int On, MarkKind Kind, int Points, float Turbo, int Marks, string Text, float Clock);
public readonly record struct PartyTag(int Craft, int Marks, string Text);
public sealed record PartyDuel(int Owed, int Debtor, int Marks, string Reason);

/// <summary>Live party grudges for one race. Every racer, human or not, lives by the same rules.</summary>
public sealed class PartyGrudges
{
    readonly DebtBook _book; readonly PartyRacer[] _r; readonly int[,] _owes, _stamp; readonly string[,] _why; readonly int[] _points; readonly bool _on; readonly bool[] _out;
    readonly HitReader _hits = new(); readonly PartyTag[]?[] _tags, _warn; readonly List<(int craft, float turbo)> _gifts = []; int _stampNow, _drained; bool _done;
    public List<PartyChange> Changes { get; } = [];

    public PartyGrudges(DebtBook book, IReadOnlyList<PartyRacer> racers, RaceMode mode = RaceMode.Race)
    {
        _book = book; _r = [.. racers]; int n = _r.Length; _owes = new int[n, n]; _stamp = new int[n, n]; _why = new string[n, n]; _points = new int[n]; _out = new bool[n]; _tags = new PartyTag[n][]; _warn = new PartyTag[n][];
        _on = mode is not (RaceMode.Duel or RaceMode.Practice);
        for (int a = 0; a < n; a++) for (int b = 0; b < n; b++) if (a != b && book.Find(_r[a].Id, _r[b].Id) is { } d) { _owes[a, b] = d.Marks; _stamp[a, b] = d.Stamp; _why[a, b] = d.Reason; _stampNow = Math.Max(_stampNow, d.Stamp); }
    }
    public int Owes(int from, int to) => _owes[from, to];
    /// <summary>Bonus points this race, by craft. Add them to the place points.</summary>
    public int BonusPoints(int craft) => _points[craft];
    public int[] AllBonusPoints() => [.. _points];

    /// <summary>Call after every RaceSim.Tick. Applies payback turbo too.</summary>
    public void Consume(RaceSim sim)
    {
        Consume(sim.Events, sim.Clock);
        foreach (var (c, t) in _gifts) sim.GiftTurbo(c, t);
        _gifts.Clear();
    }
    /// <summary>Rules only, no turbo applied. Payback turbo is in the change list.</summary>
    public void Consume(List<RaceEvent> events, float clock)
    {
        if (!_on || _done) return;
        for (int i = 0; i < events.Count; i++)
        {
            var e = events[i];
            if (e.Kind == Ev.Eliminated) { _out[e.A] = true; continue; }
            if (e.Kind == Ev.RocketCovered) { if (e.A >= 0 && e.B >= 0 && e.A != e.B) Cover(e.A, e.B, clock); continue; }
            if (_hits.TryRead(e, out var kind, out bool reflected) && !(_r[e.A].Team >= 0 && _r[e.A].Team == _r[e.B].Team)) Hit(e.A, e.B, kind, reflected, clock);
        }
    }
    public bool TryNext(out PartyChange change)
    {
        if (_drained < Changes.Count) { change = Changes[_drained++]; return true; }
        change = default; return false;
    }

    void Hit(int by, int on, MarkKind kind, bool reflected, float clock)
    {
        string A = _r[by].Name, B = _r[on].Name;
        if (_owes[on, by] > 0)
        {
            int left = --_owes[on, by]; Touch(on, by); _points[by] += MetaRules.PaybackPoints; _gifts.Add((by, MetaRules.PaybackTurbo));
            Changes.Add(new(PartyEvent.Payback, by, on, kind, MetaRules.PaybackPoints, MetaRules.PaybackTurbo, left, left > 0 ? $"{A} paid {B} back. {left} to go" : $"{A} and {B} are square", clock));
        }
        else if (_owes[by, on] >= MetaRules.MaxMarks) Changes.Add(new(PartyEvent.AtCap, by, on, kind, 0, 0, _owes[by, on], $"{A} already owes {B} {MetaRules.MaxMarks}. No points", clock));
        else if (reflected) { _points[by] += MetaRules.HitPoints; Changes.Add(new(PartyEvent.Reflected, by, on, kind, MetaRules.HitPoints, 0, _owes[by, on], $"{A} threw {B}'s rocket back", clock)); }
        else
        {
            int m = ++_owes[by, on]; Touch(by, on); _why[by, on] = $"{A} hit {B} {Speech.Means(kind)}."; // Whoever is out of the race can still settle scores for points, but earns none by starting new ones.
            int p = _out[by] ? 0 : MetaRules.HitPoints; _points[by] += p;
            Changes.Add(new(PartyEvent.NewMark, by, on, kind, p, 0, m, $"{A} owes {m} to {B}", clock));
        }
    }
    void Cover(int shield, int saved, float clock)
    {
        // Either direction: covering someone wipes what you owe them, or forgives what they owe you.
        int from = _owes[shield, saved] > 0 ? shield : saved, to = from == shield ? saved : shield;
        bool had = _owes[from, to] > 0; if (had) { _owes[from, to]--; Touch(from, to); }
        string t = $"{_r[shield].Name} shielded {_r[saved].Name}";
        Changes.Add(new(had ? PartyEvent.Covered : PartyEvent.CoveredOnly, shield, saved, MarkKind.Favour, 0, 0, _owes[from, to], had ? t + ". One mark gone" : t, clock));
    }
    void Touch(int from, int to) { _stamp[from, to] = ++_stampNow; Array.Clear(_tags); Array.Clear(_warn); }

    /// <summary>Tags this racer sees over craft that owe them: "Player 2 owes you 2". Cached until something changes.</summary>
    public PartyTag[] Tags(int viewer) => _tags[viewer] ??= Build(viewer, true);
    /// <summary>Who is coming for this racer: "Player 1 is coming for you".</summary>
    public PartyTag[] Warnings(int viewer) => _warn[viewer] ??= Build(viewer, false);
    PartyTag[] Build(int v, bool owed)
    {
        var l = new List<PartyTag>();
        for (int i = 0; i < _r.Length; i++)
        {
            int m = owed ? _owes[i, v] : _owes[v, i];
            if (m > 0) l.Add(new(i, m, owed ? $"{_r[i].Name} owes you {m}" : $"{_r[i].Name} is coming for you"));
        }
        return [.. l.OrderByDescending(t => t.Marks).ThenBy(t => t.Craft)];
    }

    /// <summary>
    /// A debt of 2 or more between two players, however large the debts to computer rivals are, because friends come to settle things with each other.
    /// Without one, the largest that involves a player. Equal debts prefer the freshest wound. Two computer rivals never hold up the evening.
    /// </summary>
    public PartyDuel? FindDuel()
    {
        PartyDuel? best = null; (int, int, int) rank = default;
        for (int a = 0; a < _r.Length; a++) for (int b = 0; b < _r.Length; b++)
            {
                if (_owes[a, b] < MetaRules.PartyDuelAt || !(_r[a].Human || _r[b].Human)) continue;
                var k = (_r[a].Human && _r[b].Human ? 1 : 0, _owes[a, b], _stamp[a, b]);
                if (best == null || k.CompareTo(rank) > 0) { rank = k; best = new(b, a, _owes[a, b], _why[a, b] ?? ""); }
            }
        return best;
    }
    /// <summary>Writes debts back to the book, once, after the race.</summary>
    public void Commit()
    {
        if (_done) return; _done = true; if (!_on) return;
        var l = new List<(int a, int b)>();
        for (int a = 0; a < _r.Length; a++) for (int b = 0; b < _r.Length; b++) if (a != b && _owes[a, b] != _book.Owes(_r[a].Id, _r[b].Id)) l.Add((a, b));
        // Clear first: a pair may have been paid off and then flipped within one race.
        foreach (var (a, b) in l) if (_owes[a, b] == 0) _book.Set(_r[a].Id, _r[b].Id, 0);
        foreach (var (a, b) in l.OrderBy(p => _stamp[p.a, p.b])) if (_owes[a, b] > 0) _book.Set(_r[a].Id, _r[b].Id, _owes[a, b], _why[a, b]);
    }
}
