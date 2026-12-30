namespace Sootline.Core.Tests;

/// <summary>How someone plays a season: hands, temper, and what they do with parts won.</summary>
public sealed record SeasonStyle(string Name, RivalProfile Hands, PartChoice Part)
{
    /// <summary>From this event on they play like the clean one instead.</summary>
    public int ReformAt { get; init; } = 99;
}

/// <summary>What one season came to.</summary>
public sealed class SeasonLog
{
    public string Style = ""; public Ending Ending; public int Races, Misses, Vouched, Duels, DuelsWon, HitsBySeven, HitsOnSeven, Covers, Bonuses, Spent; public int ScrapLeft;
    public bool Finished; public Dictionary<string, int> Scores = [];
    /// <summary>By event number: the first try's place, whether it met the goal, and tries needed. Peak feuds and allies after each race.</summary>
    public int[] Place = new int[17], Tries = new int[17]; public bool[] First = new bool[17]; public float[] TimeOverNeed = new float[17]; public int PeakFeuds, PeakAllies; public int[] FeudsAt = new int[17], AlliesAt = new int[17];
    /// <summary>After shopping at each event: scrap in hand, and parts on the shelf that would still help but cost more than that. Duels and wins by act.</summary>
    public int[] ScrapAt = new int[17], Wanted = new int[17], Income = new int[17], DuelsIn = new int[5], WonIn = new int[5];
}

/// <summary>Plays whole seasons through the real race code: real courses, real rivals at each event's skill, grudges carried from race to race. Also linked into tools/Sim.</summary>
public static class SeasonRunner
{
    static RivalProfile Hands(float skill, float aggression, float slam, float loyalty, float caution, float vengeance, float greed) => new()
    { Id = "seven", Fixed = PilotSkill.Flat(skill), Aggression = aggression, Slam = slam, Loyalty = loyalty, Caution = caution, Vengeance = vengeance, Greed = greed };
    /// <summary>The same average hands in three tempers, one that turns over a new leaf half way, and a good and a beginner's pair in the middle one.</summary>
    public static readonly SeasonStyle[] Styles =
    [
        new("average", Hands(.6f, .5f, .35f, .5f, .4f, .4f, .5f), PartChoice.Sell),
        new("rough", Hands(.6f, 1, .9f, .1f, .1f, .4f, .8f), PartChoice.Fit),
        new("clean", Hands(.6f, .1f, 0, 1, .95f, 0, .3f), PartChoice.Return),
        new("reformed", Hands(.6f, 1, .9f, .1f, .1f, .4f, .8f), PartChoice.Fit) { ReformAt = 10 },
        new("good", Hands(.8f, .5f, .35f, .5f, .4f, .4f, .5f), PartChoice.Sell),
        new("beginner", Hands(.35f, .5f, .35f, .5f, .4f, .4f, .5f), PartChoice.Sell),
    ];
    public static SeasonStyle Style(string name) => Styles.First(s => s.Name == name);

    public static RaceSim Race(RaceConfig cfg, RaceWatch w, Campaign c, float skill, Difficulty d, SeasonStyle style)
    {
        var sim = new RaceSim(cfg); int seven = Array.FindIndex(cfg.Entrants, e => e.PilotId == MetaRules.Seven); int Score(int i) => i == seven ? 0 : cfg.Wait is { } late && late.Craft == i ? late.Grudge : c.Data.Grudges.Score(cfg.Entrants[i].PilotId);
        var field = Rivals.Field(sim, skill, d, Score, i => i == seven ? style.Hands : null); var inp = new CraftInput[field.Length];
        // Seven leaves friends alone.
        for (int i = 0; i < field.Length; i++) if (i != seven) field[seven].Mind.Grudge[i] = MathF.Min(0, Score(i));
        while (!sim.Over && sim.Clock < 900) { for (int i = 0; i < inp.Length; i++) inp[i] = field[i].Think(sim, sim.Craft[i]); sim.Tick(inp); w.Consume(sim); }
        return sim;
    }

    static float Gain(Campaign c, Part p) => Balance.Value(p.Mods) - Balance.Value(c.Garage.Fit(p.Slot).Mods);
    /// <summary>Spends on whatever helps most of what is in reach. Returns the scrap spent.</summary>
    public static int Shop(Campaign c)
    {
        int spent = 0;
        while (c.Garage.Shop(c.Act).Where(p => p.Price <= c.Garage.Scrap && Gain(c, p) > .01f).MaxBy(p => Gain(c, p)) is { } buy) { spent += buy.Price; c.Garage.TryBuy(buy.Id, c.Act); c.Garage.TryFit(buy.Id); }
        return spent;
    }

    public static SeasonLog Play(SeasonStyle style, Difficulty d, ulong seed, int maxRaces = 70)
    {
        var c = new Campaign(new ProfileSave { RacesStarted = (int)(seed * 1000) }); var log = new SeasonLog { Style = style.Name };
        while (!c.Data.SeasonWon && log.Races < maxRaces)
        {
            if (c.Current >= style.ReformAt) style = Style("clean");
            if (c.Data.Duel is { } duel)
            {
                var dc = c.BuildDuel(CourseLibrary.Get(Modes.DuelCourse(duel.CourseId)), c.NextSeed()); var dw = c.Watch(dc); var ds = Race(dc, dw, c, c.RivalSkill(c.Event(duel.Event)), d, style);
                var dr = c.CompleteDuel(ds.Results(), dw); int act = SeasonPlan.Get(duel.Event).Act; log.Duels++; log.DuelsIn[act]++; if (dr.Outcome == DuelOutcome.Won) { log.DuelsWon++; log.WonIn[act]++; } if (c.Data.Part != null) c.Decide(style.Part);
                continue;
            }
            var e = c.Event(c.Current); int n = e.Number; var course = CourseLibrary.Get(e.CourseId); var cfg = c.Build(e, course, c.NextSeed()); var w = c.Watch(cfg); int misses = c.Record(n)?.Misses ?? 0;
            var sim = Race(cfg, w, c, e.RivalSkill, d, style); var rows = sim.Results(); var r = c.Complete(e, rows, w, cfg);
            log.Races++; if (log.Tries[n]++ == 0) { log.Place[n] = r.Place; log.First[n] = r.Met; log.TimeOverNeed[n] = rows.First(x => x.PilotId == MetaRules.Seven).Time / SeasonPlan.NeededTime(e, course.LapLength, sim.Laps, misses); }
            if (!r.Met) log.Misses++; if (r.Vouched) log.Vouched++; if (r.Bonus) log.Bonuses++;
            int feuds = Endings.Feuds(c.Data.Grudges), allies = Endings.Allies(c.Data.Grudges); log.FeudsAt[n] = feuds; log.AlliesAt[n] = allies; log.PeakFeuds = Math.Max(log.PeakFeuds, feuds); log.PeakAllies = Math.Max(log.PeakAllies, allies);
            log.Income[n] += r.Scrap.Sum(x => x.Amount); log.Spent += Shop(c); log.ScrapAt[n] = c.Garage.Scrap; log.Wanted[n] = c.Garage.Shop(c.Act).Count(p => Gain(c, p) > .01f);
        }
        log.Finished = c.Data.SeasonWon; log.Ending = c.Data.Ending; log.ScrapLeft = c.Garage.Scrap;
        foreach (var (id, g) in c.Data.Grudges.Rivals) { log.Scores[id] = g.Score; log.HitsBySeven += g.HitsBySeven; log.HitsOnSeven += g.HitsOnSeven; log.Covers += g.Favours; }
        return log;
    }
}
