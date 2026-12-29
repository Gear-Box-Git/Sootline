using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>A new part of the city, seen once before its first night.</summary>
public partial class ActScreen(Front f, int act) : Screen
{
    public override Shade Shade => Shade.Left; public override string? BackText => null;
    static readonly string[] Text =
    [
        "Foundries, tramways and wet brick. Five nights to prove that a patched-up craft from Yard 9 belongs on the road.",
        "Pylons, marsh and a storm that never leaves. The lightning picks someone every lap. Being picked makes you fast, until it does not.",
        "The sea took this side of the city and kept it. The road is water here, and it moves. Whoever leads leaves waves for the rest.",
        "Three nights left. Old streets at a speed nobody signed for, then one run from the city to the sea. Win that and the Soot Line opens.",
    ];
    protected override void Build()
    {
        var evs = SeasonPlan.Events.Where(e => e.Act == act).ToArray(); var v = Col(10, Ui.Label($"Season {f.Career!.Data.Season}, act {act} of 4", Ui.Body, Ui.Amber), Big.Head(SeasonPlan.ActNames[act - 1], 170), Para(Text[act - 1], Ui.Body + 2, null, 820), Gap(10), Para($"{evs.Length} nights: " + string.Join(", ", evs.Select(e => e.Name)) + ".", Ui.Body - 4, Ui.Bone with { A = .85f }, 820), Gap(18), new PlateButton("To the yard", () => f.Hub(), 46) { First = true, SizeFlagsHorizontal = SizeFlags.ShrinkBegin });
        AddChild(At(v, 0, .5f, 0, .5f, Edge + 20, 0, Edge + 860, 0)); v.GrowVertical = GrowDirection.Both;
    }
    public override void Shown(bool again) { if (again) return; f.ShowPlace(act switch { 1 => "stacks1", 2 => "works1", 3 => "sump1", _ => "haul" }, act == 3 ? PlaceShot.Street : PlaceShot.High, [], act switch { 1 => .02f, 2 => .10f, 3 => .06f, _ => .03f }); Sound.PlayMusic("yard"); Sound.Ambience(act switch { 2 => Sfx.AmbStorm, 3 => Sfx.AmbSea, _ => Sfx.AmbCity }, .5f); }
}

/// <summary>
/// The end of a season: a few still places, whoever has something to say about it, and the last word. Accept goes on; nothing runs away while you read.
/// </summary>
public partial class EndingScreen(Front f, Ending e) : Screen
{
    sealed record Page(string Course, PlaceShot Shot, float At, string[] Craft, string? Who, string Text);
    readonly List<Page> _p = []; int _n; float _t; public override string? BackText => null; public override Shade Shade => _n >= _p.Count ? Shade.Left : Shade.None; public override string? AcceptText => _n >= _p.Count ? base.AcceptText : "Go on";
    static string N(int n, string what) => $"{n} {what}{(n == 1 ? "" : "s")}";
    void Plan()
    {
        var g = f.Career!.Data.Grudges; var m = Core.Lines.EndingMoment(e); var rows = g.Rows(); string Say(string id) => Core.Lines.For(id, m)[0].Text;
        // Those with the strongest feelings speak: enemies first after a season of feuds, friends first after a season of favours.
        var who = (e switch { Ending.Feuds => rows.OrderByDescending(r => r.Score), Ending.Allies => rows.OrderBy(r => r.Score), _ => rows.OrderBy(r => Math.Abs(r.Score)) }).Take(3).Select(r => r.Rival).ToArray(); const string S = MetaRules.Seven;
        _p.Add(new("haul", PlaceShot.Away, .97f, e == Ending.Allies ? [S, who[0], who[1], who[2]] : [S], null, "The end of the Long Haul. The gates of the Soot Line stand open for the first time in nine years."));
        _p.Add(new("haul", PlaceShot.Low, .90f, [who[0]], who[0], Say(who[0]))); _p.Add(new("works1", e == Ending.Feuds ? PlaceShot.High : PlaceShot.Low, .30f, [who[1]], who[1], Say(who[1]))); _p.Add(new("stacks1", PlaceShot.Low, .55f, e == Ending.Allies ? [who[2], who[0], who[1]] : [who[2]], who[2], Say(who[2])));
        _p.Add(new("", PlaceShot.Low, 0, [], Speech.Marl, Say(Speech.Marl)));
    }
    protected override void Build()
    {
        if (_p.Count == 0) Plan(); var c = f.Career!;
        if (_n < _p.Count) { if (_p[_n].Who != null) return; var p = Panel(Para(_p[_n].Text, Ui.Body + 2, null, 900), 40, 24); p.GrowHorizontal = GrowDirection.Both; p.GrowVertical = GrowDirection.Begin; AddChild(At(p, .5f, 1, .5f, 1, 0, -Foot - 50, 0, -Foot - 50)); return; }
        var (title, text) = Endings.Card(e); int T(Stat s) => Totals.Get(c.Data.Totals, s); var v = Col(10, Ui.Label($"Season {c.Data.Season} is over", Ui.Body, Ui.Amber), Big.Head(title, 150), Para(text, Ui.Body + 2, null, 860), Gap(8), Para($"{N(T(Stat.Wins), "race")} won. {N(T(Stat.DuelsWon), "duel")} won. {N(T(Stat.Reflects), "rocket")} thrown back. {N(Endings.Feuds(c.Data.Grudges), "feud")} and {N(Endings.Allies(c.Data.Grudges), "friend")}.", Ui.Body - 4, Ui.Bone with { A = .85f }, 860), Gap(18));
        v.AddChild(Row(14, new PlateButton("To the yard", () => f.Hub(), 46) { First = true }, new PlateButton("Credits", () => H.Go(new CreditsScreen()), 46))); AddChild(At(v, 0, .5f, 0, .5f, Edge + 20, 0, Edge + 900, 0)); v.GrowVertical = GrowDirection.Both;
    }
    public override void Shown(bool again) { if (again) return; Sound.PlayMusic(e switch { Ending.Feuds => "ending_ash", Ending.Allies => "ending_road", _ => "ending_quiet" }); f.Radio.Low = true; f.Radio.Centre = .5f; Open(); }
    public override void Closed() => f.Radio.Low = false;
    void Open()
    {
        if (_p.Count == 0) Plan(); _t = 0; f.Radio.Hush(); if (_n >= _p.Count) { Rebuild(); H.Refresh(); return; } var p = _p[_n]; if (p.Course == "") f.ShowYard(YardShot.Title); else f.ShowPlace(p.Course, p.Shot, [.. p.Craft.Select(id => (id, id == MetaRules.Seven ? Outfit.Seven(f.Career!) : Outfit.Rival(id, f.Career!.Data.Grudges)))], p.At);
        Sound.Ambience(p.Course switch { "" => Sfx.AmbYard, "works1" => Sfx.AmbStorm, "haul" => Sfx.AmbSea, _ => Sfx.AmbCity }, .35f); Rebuild(); _said = p.Who == null;
    }
    internal void Last() { _n = _p.Count; Open(); }
    bool _said; public override void Tick(float dt) { _t += dt; if (!_said && _t > .8f) { _said = true; f.Radio.Say(_p[_n].Who!, _p[_n].Text, e == Ending.Feuds ? -1 : 1); } if (_n < _p.Count && _said && _t > 1.6f + RadioStrip.Seconds(_p[_n].Text)) { _n++; Open(); } }
    public override bool Pressed(Act a) { if (a != Act.Accept || _n >= _p.Count) return false; if (_t < .35f) return true; Sound.Ui("move"); _n++; Open(); return true; }
}
