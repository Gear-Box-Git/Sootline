namespace Sootline.Core;

/// <summary>A whole evening as plain data. The host of a network game sends it, so nobody else has to work out who owes whom.</summary>
public sealed class NightState
{
    public sealed class Loan { public string Part { get; set; } = ""; public string Owner { get; set; } = ""; public string Holder { get; set; } = ""; public int Stamp { get; set; } }
    public List<Seat> Seats { get; set; } = []; public DebtBook Book { get; set; } = new(); public Dictionary<string, Championship.Entry> Table { get; set; } = []; public List<Loan> Parts { get; set; } = [];
    public List<string> FullTurbo { get; set; } = []; public Dictionary<string, string> Bets { get; set; } = []; public PendingPartyDuel? Duel { get; set; } public string[] Order { get; set; } = []; public int Stamp { get; set; } public int Rest { get; set; } public ulong Seed { get; set; }
}

public sealed partial class PartySession
{
    public NightState Save() => new()
    {
        Seats = [.. _seats], Book = new() { Stamp = _book.Stamp, Debts = [.. _book.Debts.Select(d => new Debt { From = d.From, To = d.To, Marks = d.Marks, Reason = d.Reason, Stamp = d.Stamp })] },
        Table = Table.Entries.ToDictionary(e => e.Key, e => new Championship.Entry { Points = e.Value.Points, Races = e.Value.Races, LastPlace = e.Value.LastPlace, Places = [.. e.Value.Places] }),
        Parts = [.. _parts.Select(l => new NightState.Loan { Part = l.Part, Owner = l.Owner, Holder = l.Holder, Stamp = l.Stamp })], FullTurbo = [.. _fullTurbo], Bets = new(_bets), Duel = Duel, Order = [.. _order], Stamp = _stamp, Rest = _rest, Seed = _seed,
    };

    /// <summary>
    /// An evening from plain data. seats changes who is here: whoever came or left since. Points and debts stay with the name, for those who come back.
    /// A lent part goes home when its owner or its holder is no longer on the grid. A duel stays only if both are.
    /// Throws ArgumentException when the data makes no sense, because it may come from another machine.
    /// </summary>
    public static PartySession Load(NightState n, IReadOnlyList<Seat>? seats = null)
    {
        if (n.Seats == null || n.Book?.Debts == null || n.Table == null || n.Parts == null || n.FullTurbo == null || n.Bets == null || n.Order == null) throw new ArgumentException("The night is incomplete.");
        seats ??= n.Seats; foreach (var s in seats) if (s is null || Array.TrueForAll(Pilots.All, p => p.Id != s.Pilot)) throw new ArgumentException("Unknown craft.");
        var o = new PartySession(seats, n.Seed, null, OverNetwork) { _stamp = n.Stamp, _rest = Math.Clamp(n.Rest, 0, 99) }; var here = o._all;
        foreach (var d in n.Book.Debts) if (d is { Marks: > 0 } && d.From != d.To) o._book.Debts.Add(new() { From = d.From, To = d.To, Marks = Math.Min(d.Marks, MetaRules.MaxMarks), Reason = d.Reason ?? "", Stamp = d.Stamp });
        o._book.Stamp = n.Book.Stamp; foreach (var (id, e) in n.Table) if (e?.Places is { Length: 8 }) o.Table.Entries[id] = new() { Points = e.Points, Races = e.Races, LastPlace = e.LastPlace, Places = [.. e.Places] };
        foreach (var l in n.Parts) if (l != null && l.Owner != l.Holder && here.Contains(l.Holder) && o._parts.Find(x => x.Owner == l.Owner && x.Part == l.Part) is { } mine) { mine.Holder = l.Holder; mine.Stamp = l.Stamp; }
        foreach (var id in n.FullTurbo) if (here.Contains(id)) o._fullTurbo.Add(id);
        if (n.Duel is { } q && here.Contains(q.Owed) && here.Contains(q.Debtor) && q.Owed != q.Debtor) { o.Duel = q; foreach (var (who, side) in n.Bets) if (o.CanBet(who)) o.Bet(who, side); }
        if (n.Order.Length == here.Length && n.Order.All(here.Contains) && n.Order.Distinct().Count() == n.Order.Length) o._order = [.. n.Order];
        return o;
    }
    /// <summary>For a machine that did not draw the grid itself: gets the live grudges ready for a race the host has built.</summary>
    public void OpenRace(RaceConfig cfg) { if (_order.Length != cfg.Entrants.Length) throw new ArgumentException("The grid does not fit this night."); _cfg = cfg; Live = NewLive(cfg); }
}
