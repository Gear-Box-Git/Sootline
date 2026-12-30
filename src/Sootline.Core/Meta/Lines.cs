namespace Sootline.Core;

/// <summary>When a line is said. The speaker is the rival unless noted.</summary>
public enum Moment : byte
{
    // On the grid, by grudge
    PreAlly, PreEven, PreSore, PreFeud,
    /// <summary>They hit Seven.</summary>
    HitYou,
    /// <summary>Seven hit them, first time this race, then again.</summary>
    GotHit, GotHitAgain,
    /// <summary>They pass Seven; Seven passes them.</summary>
    PassesYou, Passed,
    /// <summary>They hit Seven while holding a grudge of 1 or more.</summary>
    Payback,
    /// <summary>They shielded Seven; Seven shielded them.</summary>
    FavourGiven, FavourTaken,
    Storm, Water, Wreck, Win, Loss,
    DuelDemand, DuelWon, DuelLost, PartFitted, PartSold, PartReturned,
    /// <summary>On the grid while Seven still has their signature part.</summary>
    WantsBack,
    FinalEnemy, FinalAlly, EndFeuds, EndAllies, EndBalanced,
    // Marl only
    Lesson, Before, After, Missed, Vouched, Shop, LowScrap, DuelAdvice, SeasonTwo, Idle
}
/// <summary>Key is the Skill for Lesson and the event number for Before and After. Otherwise 0.</summary>
/// <remarks>OwnPart lines name the speaker's signature part, so they only fit when that is the part in question.</remarks>
public sealed record Line(string Speaker, Moment Moment, int Key, string Text, bool OwnPart = false);

public static partial class Lines
{
    public const int MaxLength = 90;
    // Built on first use: the speakers' tables live in other files, whose start-up order is not promised.
    static Dictionary<(string, Moment, int), Line[]>? _index;
    static Dictionary<(string, Moment, int), Line[]> Index => _index ??= Make().GroupBy(l => (l.Speaker, l.Moment, l.Key)).ToDictionary(g => g.Key, g => g.ToArray());
    public static IEnumerable<Line> All => Index.Values.SelectMany(v => v);
    public static Line[] For(string speaker, Moment m, int key = 0) => Index.TryGetValue((speaker, m, key), out var l) ? l : [];
    static IEnumerable<Line> Make()
    {
        foreach (var (who, set) in new[] { ("vex", Vex), ("doc", Doc), ("hob", Hob), ("silas", Silas), ("latch", Latch), ("quill", Quill), ("nan", Nan), (Speech.Marl, Marl) })
            foreach (var (m, texts) in set) foreach (var t in texts) yield return new(who, m, 0, t.TrimStart('#'), t[0] == '#'); // '#' marks an OwnPart line
        foreach (var (s, t) in MarlLessons) yield return new(Speech.Marl, Moment.Lesson, (int)s, t);
        for (int i = 0; i < MarlStory.Length; i++) { yield return new(Speech.Marl, Moment.Before, i + 1, MarlStory[i].before); yield return new(Speech.Marl, Moment.After, i + 1, MarlStory[i].after); }
    }
    /// <summary>Grid line by grudge. Sore covers +1 to +3.</summary>
    public static Moment Greeting(int score) => GrudgeState.Band(score) switch { GrudgeBand.Ally or GrudgeBand.Warm => Moment.PreAlly, GrudgeBand.Even => Moment.PreEven, GrudgeBand.Sore => Moment.PreSore, _ => Moment.PreFeud };
    public static Moment EndingMoment(Ending e) => e switch { Ending.Feuds => Moment.EndFeuds, Ending.Allies => Moment.EndAllies, _ => Moment.EndBalanced };
}

/// <summary>Deals lines like cards: every line of a pile is used before any repeats, and never the same one twice in a row.</summary>
public sealed class LinePicker(ulong seed)
{
    readonly Rng _rng = new(seed); readonly Dictionary<(string, Moment, int), (List<int> left, int last)> _piles = [];
    /// <summary>ownPart: the part being won, lost, fitted, sold or returned is the speaker's signature. Use Campaign.IsOwnPart.</summary>
    public Line? Pick(string speaker, Moment m, int key = 0, bool ownPart = false)
    {
        var all = Lines.For(speaker, m, key); var k = (speaker, m, key); var (left, last) = _piles.TryGetValue(k, out var p) ? p : ([], -1);
        bool Fits(int i) => ownPart || !all[i].OwnPart;
        var open = left.Where(Fits).ToList();
        if (open.Count == 0) { for (int i = 0; i < all.Length; i++) if (Fits(i)) { open.Add(i); left.Add(i); } }
        if (open.Count == 0) return null;
        if (open.Count > 1) open.Remove(last);
        int pick = open[_rng.Int(open.Count)]; left.RemoveAll(i => i == pick); _piles[k] = (left, pick); return all[pick];
    }
}

/// <summary>
/// Chooses at most one radio line at a time during a solo race. Important things interrupt the wait, small talk never does.
/// </summary>
public sealed class Radio
{
    const float Gap = 7f, UrgentGap = 2.5f;
    readonly LinePicker _pick; readonly GrudgeTracker _g; readonly RaceConfig _cfg; readonly int _me; readonly Rng _rng; int _seen; float _last = -99; int _place; int _rank, _craft = -1; Moment _want; readonly HashSet<int> _waterSaid = [];
    public Radio(GrudgeTracker grudges, RaceConfig cfg, LinePicker pick) { _g = grudges; _cfg = cfg; _pick = pick; _me = Array.FindIndex(cfg.Entrants, e => e.PilotId == MetaRules.Seven); _rng = new(cfg.Seed ^ 0x5EED); }

    /// <summary>Call after the tracker has consumed the same tick. Returns true when somebody speaks.</summary>
    public bool TryNext(RaceSim sim, out Line line)
    {
        _rank = 0; _craft = -1;
        for (; _seen < _g.Changes.Count; _seen++)
        {
            var c = _g.Changes[_seen]; int i = Array.FindIndex(_cfg.Entrants, e => e.PilotId == c.Rival);
            if (c.Kind == MarkKind.Favour) Offer(5, i, c.ByRival ? Moment.FavourGiven : Moment.FavourTaken);
            else if (c.ByRival) Offer(4, i, c.Score >= 1 ? Moment.Payback : Moment.HitYou);
            else Offer(4, i, _g.HitsBySeven(i) > 1 ? Moment.GotHitAgain : Moment.GotHit);
        }
        foreach (var e in sim.Events)
        {
            if (e.Kind == Ev.Wrecked && e.B != _me && e.B >= 0 && (e.A == _me || _rng.Chance(.25f))) Offer(3, e.B, Moment.Wreck);
            else if (e.Kind == Ev.Strike && e.B != _me) Offer(2, e.B, Moment.Storm);
            else if (sim.Course.Water != null && e.Kind == Ev.Landed && e.A != _me && e.Value > 1f && _waterSaid.Add(e.A)) Offer(1, e.A, Moment.Water);
            else if (e.Kind == Ev.Overtake && e.A == _me && e.B >= 0 && _rng.Chance(.4f)) Offer(1, e.B, Moment.Passed);
        }
        int place = sim.Craft[_me].Place;
        if (sim.Clock > 4 && _place > 0 && place > _place && sim.Craft[_me].State == CraftState.Racing && _rng.Chance(.4f)) Offer(1, sim.Order[place - 2], Moment.PassesYou);
        _place = place;
        if (_craft >= 0 && sim.Clock - _last >= (_rank >= 4 ? UrgentGap : Gap) && _pick.Pick(_cfg.Entrants[_craft].PilotId, _want) is { } l) { _last = sim.Clock; line = l; return true; }
        line = null!; return false;
    }
    void Offer(int rank, int craft, Moment m) { if (craft >= 0 && craft != _me && rank > _rank) (_rank, _craft, _want) = (rank, craft, m); }

    /// <summary>Who speaks on the grid: the strongest feeling in the field, for or against.</summary>
    public static Line? Grid(GrudgeState g, Campaign c, LinePicker pick)
    {
        var r = g.Rows().OrderByDescending(x => Math.Abs(x.Score)).ThenByDescending(x => g.Get(x.Rival).Stamp).First();
        return pick.Pick(r.Rival, r.Score > 0 && c.HoldsPartOf(r.Rival) ? Moment.WantsBack : Lines.Greeting(r.Score));
    }
}
