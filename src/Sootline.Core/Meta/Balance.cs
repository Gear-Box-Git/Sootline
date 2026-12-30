namespace Sootline.Core;

/// <summary>Design checks that run in tests. Each returned string is one problem in plain words; an empty list is a pass.</summary>
public static class Balance
{
    // Rough worth of one whole unit of each stat in lap time and safety. Speed counts most by far.
    static readonly float[] Worth = [3f, 1f, 1f, .9f, .9f, 1.1f, .8f, .6f];
    public static float Value(PartMods m) { float v = 0; for (int i = 0; i < PartMods.Count; i++) v += m[i] * Worth[i]; return v; }

    public static List<string> Parts()
    {
        var bad = new List<string>(); var all = PartList.All;
        foreach (var p in all.Where(p => !p.Essential))
        {
            bool up = false, down = false; for (int i = 0; i < PartMods.Count; i++) { up |= p.Mods[i] > 0; down |= p.Mods[i] < 0; if (MathF.Abs(p.Mods[i]) > PartList.MaxSwing) bad.Add($"{p.Id} swings one stat past the limit"); }
            if (!up || !down) bad.Add($"{p.Id} has no trade-off");
            float v = Value(p.Mods); if (v < 0 || v > (p.Signature != null ? .14f : .085f)) bad.Add($"{p.Id} is worth {v:0.000}, outside its band");
        }
        foreach (var a in all) foreach (var b in all)
            {
                if (a == b || a.Slot != b.Slot) continue; bool never = true; for (int i = 0; i < PartMods.Count; i++) never &= a.Mods[i] >= b.Mods[i];
                if (never) bad.Add($"{a.Id} is never worse than {b.Id}");
            }
        foreach (var s in Enum.GetValues<PartSlot>()) if (all.Count(p => p.Slot == s && p.Essential) != 1) bad.Add($"{s} needs exactly one starter");
        foreach (var p in Pilots.All.Skip(1)) if (all.Count(x => x.Signature == p.Id) != 1) bad.Add($"{p.Id} needs exactly one signature part");
        // Even the fastest possible craft must be clearly worse than standard at several things.
        var fast = Enum.GetValues<PartSlot>().Select(s => all.Where(p => p.Slot == s).MaxBy(p => p.Mods.Speed)!).ToArray(); var fs = PartList.Stats(fast);
        int worse = new[] { fs.Accel, fs.Turbo, fs.Shield, fs.Rockets, fs.Grip, fs.Hull, fs.Slam }.Count(v => v <= .97f); if (worse < 3) bad.Add($"the fastest build gives up only {worse} other stats");
        return bad;
    }
    public static List<string> Rivals()
    {
        var bad = new List<string>();
        for (int act = 1; act <= 4; act++)
        {
            var v = Pilots.All.Skip(1).Select(p => (p.Id, v: Value(PartList.Sum(RivalLoadouts.For(p.Id, act))))).ToArray(); float spread = v.Max(x => x.v) - v.Min(x => x.v);
            if (spread > .16f) bad.Add($"act {act}: {v.MaxBy(x => x.v).Id} outclasses {v.MinBy(x => x.v).Id} by {spread:0.000}");
        }
        return bad;
    }
    /// <summary>Scrap from one season when every event is met first time at this place, with or without bonuses.</summary>
    public static int SeasonScrap(int place, bool bonuses) => MetaRules.StartScrap + SeasonPlan.Events.Sum(e => (int)MathF.Round(MetaRules.ActPurse[e.Act - 1] * (e.Solo ? 1 : MetaRules.PlaceShare[place - 1])) + (bonuses ? e.Bonus.Scrap : 0));
    public static List<string> Economy()
    {
        var bad = new List<string>(); var shop = PartList.All.Where(p => !p.Essential && p.Signature == null).ToArray(); float avg = (float)shop.Average(p => p.Price); int total = shop.Sum(p => p.Price);
        float low = SeasonScrap(5, false) / avg, high = SeasonScrap(1, true) / avg;
        if (low < 6) bad.Add($"a middling season buys only {low:0.0} parts"); if (SeasonScrap(1, true) >= total * .8f) bad.Add($"a perfect season buys nearly the whole shop ({high:0.0} parts)");
        for (int act = 1; act <= 4; act++) if (shop.Count(p => p.Tier <= act) < 6 + act * 2) bad.Add($"act {act} has a thin shop");
        if (!shop.Any(p => p.Price <= MetaRules.StartScrap + SeasonPlan.Events.Take(2).Sum(e => (int)(MetaRules.ActPurse[0] * .3f)))) bad.Add("nothing can be bought after two poor nights");
        return bad;
    }
    public static List<string> Season()
    {
        var bad = new List<string>(); var ev = SeasonPlan.Events; var taught = new HashSet<Skill>();
        if (ev.Length != 16) bad.Add("a season has 16 events");
        for (int i = 0; i < ev.Length; i++)
        {
            var e = ev[i]; if (e.Number != i + 1) bad.Add($"event {i + 1} is misnumbered"); if (!SeasonPlan.CourseIds.Contains(e.CourseId)) bad.Add($"event {e.Number} has an unknown course");
            if (i > 0 && (e.Act < ev[i - 1].Act || e.Class < ev[i - 1].Class)) bad.Add($"event {e.Number} steps back in act or class"); if (e.Lessons.Length > (i == 0 ? 3 : 2)) bad.Add($"event {e.Number} teaches too much");
            foreach (var l in e.Lessons) if (!taught.Add(l.Skill)) bad.Add($"{l.Skill} is taught twice");
        }
        foreach (var s in Enum.GetValues<Skill>()) if (s != Skill.Duel && !taught.Contains(s)) bad.Add($"{s} is never taught");
        foreach (var c in SeasonPlan.CourseIds) if (!ev.Any(e => e.CourseId == c)) bad.Add($"{c} is never raced");
        return bad;
    }
    public static List<string> Writing()
    {
        var bad = new List<string>(); var all = Lines.All.ToArray(); var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var l in all) { if (l.Text.Length > Lines.MaxLength) bad.Add($"{l.Speaker}/{l.Moment} is {l.Text.Length} long: {l.Text}"); if (!seen.Add(l.Text)) bad.Add($"said twice: {l.Text}"); if (l.Text.Any(c => c is '—' or '–' or '…' or '’')) bad.Add($"odd punctuation: {l.Text}"); }
        foreach (var p in Pilots.All.Skip(1))
        {
            int n = all.Count(l => l.Speaker == p.Id); if (n < 40) bad.Add($"{p.Id} has only {n} lines");
            for (var m = Moment.PreAlly; m <= Moment.EndBalanced; m++) { int k = Lines.For(p.Id, m).Count(l => !l.OwnPart); if (k < (m >= Moment.FinalEnemy ? 1 : 2)) bad.Add($"{p.Id} is short of {m} lines"); }
        }
        int marl = all.Count(l => l.Speaker == Speech.Marl); if (marl < 60) bad.Add($"Marl has only {marl} lines");
        foreach (var s in Enum.GetValues<Skill>()) if (Lines.For(Speech.Marl, Moment.Lesson, (int)s).Length == 0) bad.Add($"Marl never explains {s}");
        return bad;
    }
    public static List<string> All() => [.. Parts(), .. Rivals(), .. Economy(), .. Season(), .. Writing()];
}
