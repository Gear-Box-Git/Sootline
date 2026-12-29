namespace Sootline.Core;

public readonly record struct TableRow(string Id, int Place, int Points, int Wins, int Races);

/// <summary>
/// Points table over several races. ResultRow.Points already holds the doubling for finishing with a live charge;
/// party bonus points are added on top and never doubled.
/// </summary>
public sealed class Championship
{
    public sealed class Entry { public int Points { get; set; } public int Races { get; set; } public int LastPlace { get; set; } = 99; public int[] Places { get; set; } = new int[8]; }
    public Dictionary<string, Entry> Entries { get; set; } = [];

    /// <summary>idOf maps craft index to the id kept in the table. bonus is indexed by craft and may be null.</summary>
    public void Add(IReadOnlyList<ResultRow> rows, Func<int, string> idOf, IReadOnlyList<int>? bonus = null)
    {
        foreach (var r in rows)
        {
            var id = idOf(r.Craft); if (!Entries.TryGetValue(id, out var e)) Entries[id] = e = new();
            e.Points += r.Points + (bonus?[r.Craft] ?? 0); e.Races++; e.LastPlace = r.Place;
            if (r.Place is >= 1 and <= 8) e.Places[r.Place - 1]++;
        }
    }
    /// <summary>Most points; then most wins, seconds and so on; then the better latest race. Still level means a shared place.</summary>
    public TableRow[] Table()
    {
        var l = Entries.ToList();
        l.Sort((a, b) => { int c = Compare(a.Value, b.Value); return c != 0 ? c : string.CompareOrdinal(a.Key, b.Key); });
        var rows = new TableRow[l.Count];
        for (int i = 0; i < rows.Length; i++)
        {
            int place = i > 0 && Compare(l[i - 1].Value, l[i].Value) == 0 ? rows[i - 1].Place : i + 1;
            rows[i] = new(l[i].Key, place, l[i].Value.Points, l[i].Value.Places[0], l[i].Value.Races);
        }
        return rows;
    }
    static int Compare(Entry a, Entry b)
    {
        int c = b.Points.CompareTo(a.Points);
        for (int i = 0; c == 0 && i < a.Places.Length; i++) c = b.Places[i].CompareTo(a.Places[i]);
        return c != 0 ? c : a.LastPlace.CompareTo(b.LastPlace);
    }

    /// <summary>Team table for one race: points summed, level teams split by their best finisher. Dead level shares the place.</summary>
    public static (int team, int place, int points)[] Teams(IReadOnlyList<ResultRow> rows, Func<int, int> teamOf)
    {
        var t = rows.Where(r => teamOf(r.Craft) >= 0).GroupBy(r => teamOf(r.Craft)).Select(g => (team: g.Key, points: g.Sum(r => r.Points), best: g.Min(r => r.Place)))
            .OrderByDescending(x => x.points).ThenBy(x => x.best).ThenBy(x => x.team).ToArray();
        var o = new (int, int, int)[t.Length];
        for (int i = 0; i < t.Length; i++) o[i] = (t[i].team, i > 0 && t[i].points == t[i - 1].points && t[i].best == t[i - 1].best ? o[i - 1].Item2 : i + 1, t[i].points);
        return o;
    }
}
