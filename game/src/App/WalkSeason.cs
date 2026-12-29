using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>
/// Whole seasons through the real pages and the real races, with a line for every night. --walk season --events 16 --style rough|clean|average|reformed|good|poor,
/// --level 0 to 2, --seasons 2 to go on into the next one, --slot for a save folder of its own.
/// </summary>
public partial class Walk
{
    /// <summary>The same tempers as the season tests, so the numbers can be laid side by side. part: what becomes of a part won.</summary>
    static (RivalProfile hands, PartChoice part) Temper(string s)
    {
        static RivalProfile H(float skill, float aggression, float slam, float loyalty, float caution, float vengeance, float greed) => new() { Id = "seven", Fixed = PilotSkill.Flat(skill), Aggression = aggression, Slam = slam, Loyalty = loyalty, Caution = caution, Vengeance = vengeance, Greed = greed };
        return s switch
        {
            "rough" or "reformed" => (H(.6f, 1, .9f, .1f, .1f, .4f, .8f), PartChoice.Fit), "clean" => (H(.6f, .1f, 0, 1, .95f, 0, .3f), PartChoice.Return), "good" => (H(.8f, .5f, .35f, .5f, .4f, .4f, .5f), PartChoice.Sell), "ace" => (H(1, .5f, .35f, .5f, .4f, .4f, .5f), PartChoice.Sell), "poor" => (H(.05f, .1f, 0, .5f, .1f, 0, 0), PartChoice.Sell), _ => (H(.6f, .5f, .35f, .5f, .4f, .4f, .5f), PartChoice.Sell)
        };
    }
    int _spent, _duels, _won;
    async Task Season()
    {
        string style = args.Get("style", "average"); int nights = (int)args.Num("events", 16), seasons = (int)args.Num("seasons", 1), races = 0, stuck = 0; (_hands, var part) = Temper(style); string before = ""; bool ended = false;
        LessonDesk.Told = (t, at) => Say($"lesson at {at:0} s: {Words.Buttons(t)}"); if (f.Career == null && !await To("Season")) return;
        while (_fail == "" && races < 100)
        {
            await Settle(); if (_fail != "") break; var c = f.Career; string now = $"{At} {c?.Current} {c?.Data.Duel?.Rival} {c?.Data.Part?.PartId} {races} {c?.Data.Season}"; stuck = now == before ? stuck + 1 : 0; before = now; if (stuck > 30) { _fail = "stuck on " + now; break; }
            if (style == "reformed" && c?.Current >= 10) (_hands, part) = Temper("clean");
            switch (f.Host.Top)
            {
                case TitleScreen: if (await To("Season")) await Tap(Act.Accept); break;
                case HubScreen when c!.Data.SeasonWon: if (c.Data.Season >= seasons) { Say($"season {c.Data.Season} over"); goto done; } await Tap(Act.Accept); await Settle(); await Tap(Act.MenuRight); await Tap(Act.Accept); await Settle(); if (c.Data.SeasonWon || f.Host.Top is not ActScreen) _fail = $"the next season did not start, at {At}"; else Say($"season {c.Data.Season}: scores {Scores(c)}, {c.Garage.Scrap} scrap, {c.Garage.Owned.Count} parts"); break;
                case HubScreen: if (c!.Current > nights || ended && c.Current > 1) goto done; if (c.Data.Duel == null) await Spend(c); if (_fail == "") { await Tap(Act.Accept); } break;
                case EventScreen: case ResultsScreen { Again: true }:
                    {
                        int n = c!.Current, scrap = c.Garage.Scrap, miss = c.Record(n)?.Misses ?? 0; var e = c.Event(n); string goal = c.TargetText(e, CourseLibrary.Get(e.CourseId)); int had = _races; _last = null; await Tap(Act.Accept); await Settle(); if (_races == had) break; races++;
                        if (_last?.Rows is not { } rows) { _fail = "a race ended without a result"; break; } var me = rows.First(r => r.PilotId == MetaRules.Seven); var rec = c.Record(n)!; Say($"night {n} try {miss + 1}: goal {goal}, place {me.Place} in {me.Time:0.0} s, {(rec.Misses > miss ? rec.Vouched ? "missed, signed through" : "missed" : "met")}{(rec.Bonus ? ", bonus" : "")}, +{c.Garage.Scrap - scrap} scrap to {c.Garage.Scrap}. {Scores(c)}{(c.Data.Duel is { } d ? $". {d.Rival} wants a duel" : "")}"); break;
                    }
                case DuelScreen: { _duels++; int won = Totals.Get(c!.Data.Totals, Stat.DuelsWon); var d = c.Data.Duel!; await Tap(Act.Accept); await Settle(); if (c.Data.Duel != null) { _fail = "the duel is still owed"; break; } bool w = Totals.Get(c.Data.Totals, Stat.DuelsWon) > won; if (w) _won++; Say($"duel with {d.Rival}: {(w ? "won " + c.Data.Part?.PartId : "lost " + d.SevenStake)}"); break; }
                case PartScreen when c!.Data.Part != null: for (int i = 0; i < (int)part; i++) await Tap(Act.MenuRight); await Tap(Act.Accept); await Frames(12); if (c.Data.Part != null) _fail = "the part is still on the crane"; break;
                case EndingScreen: if (!ended) { ended = true; Say($"ending {c!.Data.Ending}: {Endings.Card(c.Data.Ending).title}. {races} races, {_duels} duels, {_won} won, spent {_spent}, left {c.Garage.Scrap}, {_w.Elapsed.TotalSeconds:0} s"); } await Tap(Act.Accept); break;
                case AskScreen: _fail = "an unexpected question: " + string.Join(" | ", Texts(f.Host.Top!)); break;
                default: await Tap(Act.Accept); await Frames(8); break;
            }
        }
        done: if (_fail != "") return; if (nights >= 16 && !ended) _fail = "the season never ended"; Say($"totals: {races} races, {_duels} duels, {_won} won, spent {_spent}, left {f.Career!.Garage.Scrap}, paints {f.Career.Garage.Paints.Count}");
    }
    static string Scores(Campaign c) => string.Join(" ", c.Data.Grudges.Rows().Select(r => $"{r.Rival} {r.Score}"));
    /// <summary>Buys what helps most for the money, on the parts page, with keys.</summary>
    async Task Spend(Campaign c)
    {
        Part? Best() => c.Garage.Shop(c.Act).Where(p => p.Price <= c.Garage.Scrap && Balance.Value(p.Mods) > Balance.Value(c.Garage.Fit(p.Slot).Mods) + .01f).MaxBy(p => Balance.Value(p.Mods) - Balance.Value(c.Garage.Fit(p.Slot).Mods));
        if (Best() == null) return; string first = f.Host.Top!.Focus!.Key!; if (!await To("Parts")) return; await Tap(Act.Accept); await Settle(); await Tap(Act.PageRight); await Settle();
        while (Best() is { } p) { int had = c.Garage.Scrap; if (!await To(p.Id)) return; await Tap(Act.Accept); await Settle(); if (c.Garage.Scrap != had - p.Price || c.Garage.Fit(p.Slot) != p) { _fail = $"{p.Name} was not bought and fitted"; return; } _spent += p.Price; Say($"bought {p.Name} for {p.Price}"); }
        await Tap(Act.Back); await Settle(); await To(first);
    }
}
