using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>Panels about one season event, shared by the yard, the map and the card before a race.</summary>
public static class EventInfo
{
    static Label L(string s, int size, Color? c = null) { var l = Ui.Label(s, size, c); l.AutowrapMode = TextServer.AutowrapMode.WordSmart; return l; }
    static Control Line(string head, string text, Color? c = null) { var v = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore }; v.AddThemeConstantOverride("separation", -4); v.AddChild(Ui.Label(head, Ui.Small - 2, Ui.Ash)); v.AddChild(L(text, Ui.Body - 2, c)); return v; }
    /// <summary>What decides the ending, and how far along it is.</summary>
    public static PanelContainer Ends(Campaign c)
    {
        var g = c.Data.Grudges; var v = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore }; v.AddThemeConstantOverride("separation", 6); v.AddChild(L("How the season ends", Ui.Small, Ui.Ash));
        void Count(string s, int n, int want, Color col) { var h = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore }; var l = Ui.Label(s, Ui.Small + 2, col); l.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; h.AddChild(l); h.AddChild(Ui.Label($"{n} of {want}", Ui.Small + 2, n >= want ? col : null)); v.AddChild(h); }
        Count("Enemies, +2 and up", Endings.Feuds(g), Endings.Many, Ui.RedText); Count("Friends, −1 and down", Endings.Allies(g), Endings.Friends, Ui.Ally); v.AddChild(L($"Either decides it. {(c.Data.SeasonWon ? "This season is over." : Endings.Outlook(g))}", Ui.Small + 2));
        var p = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore }; p.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = Ui.PanelColor, ContentMarginLeft = 28, ContentMarginRight = 28, ContentMarginTop = 14, ContentMarginBottom = 18 }); p.AddChild(v); return p;
    }
    public static PanelContainer Card(Campaign c, SeasonEvent e, float mapHeight = 210, bool lessons = true, bool named = true)
    {
        var course = CourseLibrary.Get(e.CourseId); var rec = c.Record(e.Number); var v = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore }; v.AddThemeConstantOverride("separation", 10);
        v.AddChild(L($"Night {e.Number}, {SeasonPlan.ActNames[e.Act - 1]}", Ui.Small, Ui.Ash)); if (named) { var name = Big.Head(e.Name, 54, Ui.Amber); name.AutowrapMode = TextServer.AutowrapMode.WordSmart; v.AddChild(name); } if (mapHeight > 0) v.AddChild(new CourseMap(e.CourseId, mapHeight));
        v.AddChild(L($"{course.Name}. {Front.Describe(e.Mode, e.Class, course, e.Laps)}", Ui.Small + 2)); v.AddChild(Line("Goal", c.TargetText(e, course))); if (c.EaseNote(e) is { } ease) v.AddChild(L(ease, Ui.Small + 2, Ui.Lamp)); v.AddChild(Line("Bonus", e.Bonus.Text + (rec?.Bonus == true ? ". Done" : $", {e.Bonus.Scrap} scrap"), rec?.Bonus == true ? Ui.Ally : null));
        if (lessons && e.Lessons.Length > 0) v.AddChild(Line("New tonight", string.Join(". ", e.Lessons.Select(l => Words.Buttons(l.Prompt))) + "."));
        if (rec is { BestPlace: > 0 }) v.AddChild(Line("Your best", e.Solo ? Ui.Clock(rec.BestTime) : rec.BestTime > 0 ? $"{Ui.Ordinal(rec.BestPlace)}, {Ui.Clock(rec.BestTime)}" : Ui.Ordinal(rec.BestPlace)));
        var p = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore }; p.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = Ui.PanelColor, ContentMarginLeft = 28, ContentMarginRight = 28, ContentMarginTop = 18, ContentMarginBottom = 22 }); p.AddChild(v); return p;
    }
}

/// <summary>Yard 9 between races. The first line is always the next thing to do.</summary>
public partial class HubScreen(Front f) : Screen
{
    float _idle; public override string? BackText => "Main menu"; Campaign C => f.Career!;
    protected override void Build()
    {
        var c = C; var e = c.Event(c.Current); Title("Yard 9", $"Season {c.Data.Season}. {c.Garage.Scrap} scrap"); var v = Col(2);
        void Add(string s, string side, Action a, bool first = false) => v.AddChild(new MenuRow(s, a, 50) { Side = side, CustomMinimumSize = new(500, 0), First = first });
        if (c.Data.Duel is { } d) Add($"Settle it with {Speech.Short(d.Rival)}", "", () => H.Go(new DuelScreen(f)), true); else if (c.CanStartNextSeason) { Add($"Start season {c.Data.Season + 1}", "", NextSeason, true); if (c.Data.Ending != Ending.None) Add("See the ending again", "", () => H.Reset(new EndingScreen(f, c.Data.Ending))); } else Add("Next race", e.Name, () => H.Go(new EventScreen(f, e)), true);
        int buy = c.Garage.Shop(c.Act).Count(p => p.Price <= c.Garage.Scrap); Add("Parts", buy > 0 ? buy == 1 ? "1 you can afford" : $"{buy} you can afford" : "", () => H.Go(new PartsScreen(f))); Add("Paint", $"{c.Garage.Paints.Count} of {Paints.All.Length}", () => H.Go(new PaintScreen(f)));
        int mad = c.Data.Grudges.Rows().Count(r => r.WantsDuel); Add("Grudges", mad > 0 ? mad == 1 ? "1 wants a duel" : $"{mad} want a duel" : "", () => H.Go(new BoardScreen(f))); Add("Season map", $"Night {c.Current} of 16", () => H.Go(new SeasonScreen(f))); Add("Saves", "", () => H.Go(new SavesScreen(f))); Add("Settings", "", () => H.Go(new SettingsScreen())); AddChild(At(v, 0, 0, 0, 0, Edge - 14, Top + (Big.Loud ? 96 : 26), 560, 0));
        if (c.Data.Duel == null) { var card = EventInfo.Card(c, e, Big.Loud ? 100 : 190, !Big.Loud); AddChild(At(card, 1, 0, 1, 0, -Edge - 500 * (1 + (Settings.TextScale - 1) * .25f), 36, -Edge, 40)); }
        else { var g = c.Data.Grudges.Rows().First(r => r.Rival == c.Data.Duel.Rival); AddChild(At(new GrudgeCard(g.Rival, g.Text, g.Score, 640) { MouseFilter = MouseFilterEnum.Ignore }, 1, 0, 1, 0, -Edge - 640, 36, -Edge, 40)); }
    }
    void NextSeason() => H.Ask($"Run it again as season {C.Data.Season + 1}?", "Every race goes up a class and rivals drive better. Parts, paint, scrap and scars stay with you.", ("Not yet", null), ("Start the season", () => { C.StartNextSeason(); f.Save(); f.Dress(); H.Go(new ActScreen(f, 1)); f.Radio.Say(f.Lines.Pick(Speech.Marl, Moment.SeasonTwo)); }));
    public override void Shown(bool again)
    {
        f.ShowYard(YardShot.Hub); f.Yard.Hang(null); f.Dress(); f.Mood("yard"); f.Radio.Centre = .46f; if (again) return; int last = C.Current - 1;
        if (C.Data.LessonsSeen.Contains("met-marl") == false) { C.Data.LessonsSeen.Add("met-marl"); f.Save(); f.Radio.Say(Speech.Marl, Core.Lines.For(Speech.Marl, Moment.Idle)[2].Text); } else f.Radio.Say(f.Lines.Pick(Speech.Marl, Moment.Idle)); _idle = 0; _ = last;
    }
    public override void Tick(float dt) { if ((_idle += dt) > 34 && !f.Radio.Busy) { _idle = 0; f.Radio.Say(f.Lines.Pick(Speech.Marl, Moment.Idle)); } if (_idle > 6 && !f.Yard.Welding && (int)(_idle / 9) % 2 == 1 && GD.Randf() < dt * .5f) f.Yard.Weld((PartSlot)GD.RandRange(0, 5), .9f + GD.Randf(), false); }
    public override void Back() { Sound.Ui("back"); f.Title(); }
}

/// <summary>The card before a race: what is asked, who is out there and how they feel about you.</summary>
public partial class EventScreen(Front f, SeasonEvent e) : Screen
{
    ScrollBox? _read; public override IEnumerable<(Act, string)> Hints => _read is { More: true } ? [(Act.PageRight, "Read on")] : []; public override bool Pressed(Act a) { if (a != Act.PageRight || _read is not { More: true } r) return false; r.Page(); return true; }
    protected override void Build()
    {
        var c = f.Career!; var course = CourseLibrary.Get(e.CourseId); Title(e.Name, $"Night {e.Number}. {course.Name}, {Words.Place(course.Place)}"); var card = EventInfo.Card(c, e, Big.Loud ? 0 : 250, true, false); AddChild(At(_read = new ScrollBox(card), 1, 0, 1, 1, -Edge - 560 * (1 + (Settings.TextScale - 1) * .4f), 36, -Edge, -Foot - 6)); var left = Col(8);
        left.AddChild(Para(course.Blurb, Ui.Body - 2, null, 620)); left.AddChild(Gap(6));
        if (e.Solo) left.AddChild(Para("Nobody else on the road. Only the bell.", Ui.Body - 2, Ui.Ash, 620));
        else
        {
            var rows = c.Data.Grudges.Rows(); if (e.Mode == RaceMode.Teams) { var p = rows.First(r => r.Rival == c.Partner); left.AddChild(Ui.Label("On your wire tonight", Ui.Small, Ui.Ash)); left.AddChild(new GrudgeCard(p.Rival, p.Text, p.Score, 640, 100) { MouseFilter = MouseFilterEnum.Ignore }); }
            var hot = rows.Where(r => r.Score != 0 && !(e.Mode == RaceMode.Teams && r.Rival == c.Partner)).OrderByDescending(r => Math.Abs(r.Score)).Take(e.Mode == RaceMode.Teams ? Big.Loud ? 1 : 2 : Big.Loud ? 2 : 3).OrderByDescending(r => r.Score).ToList(); if (hot.Count > 0) left.AddChild(Ui.Label("On the grid with you", Ui.Small, Ui.Ash)); foreach (var r in hot) left.AddChild(new StaticGrudge(r));
        }
        AddChild(At(left, 0, 0, 0, 0, Edge, Top + 18, Edge + 640, 0)); var go = new PlateButton("Start", Start, 52) { First = true, Sfx = "confirm", CustomMinimumSize = new(300, 0) };
        var level = SettingRows.Level(); level.MinWide = 420; var bar = Row(16, go, Mid(Panel(level, 6, 2))); AddChild(At(bar, 0, 1, 0, 1, Edge, -44 - go.GetCombinedMinimumSize().Y, Edge + 900, -44)); bar.GrowVertical = GrowDirection.Begin;
    }
    void Start() { SettingsFile.Save(); f.RunEvent(e); }
    public override void Shown(bool again) { f.ShowYard(YardShot.Door); if (again) return; f.Radio.Centre = .67f; f.Radio.Low = true; var l = Core.Lines.For(Speech.Marl, Moment.Before, e.Number); if (l.Length > 0) f.Radio.Say(l[0]); }
    public override void Closed() { f.Radio.Hush(); f.Radio.Low = false; }
}
/// <summary>A grudge line that only informs.</summary>
public partial class StaticGrudge : GrudgeCard { public StaticGrudge() { } public StaticGrudge(GrudgeRow r, float wide = 640, float bust = 100) : base(r.Rival, r.Text, r.Score, wide, bust) { MouseFilter = MouseFilterEnum.Ignore; } }

/// <summary>Sixteen nights in four acts, and the season table.</summary>
public partial class SeasonScreen(Front f) : Screen
{
    int _tab; TabBar9 _bar = null!; Control? _info; public override Shade Shade => Shade.Full;
    protected override void Build()
    {
        var c = f.Career!; Title("Season map"); _bar = new TabBar9(["Nights", "Table"], _tab, n => { _tab = n; Focus = null; Rebuild(); }); float y = 40 + Ui.PxBig(Ui.Title) * 1.12f; AddChild(At(_bar, 0, 0, 0, 0, Edge, y, Edge + _bar.GetCombinedMinimumSize().X, y + Ui.Px(Ui.Body) * 1.7f)); y += Ui.Px(Ui.Body) * 1.7f + 20; _info = null;
        if (_tab == 1) { Table(c, y); return; }
        var acts = Col(10); for (int a = 1; a <= 4; a++) { var evs = SeasonPlan.Events.Where(e => e.Act == a).ToArray(); acts.AddChild(Ui.Label($"Act {a}: {SeasonPlan.ActNames[a - 1]}", Ui.Small + 2, a <= c.Act ? Ui.Amber : Ui.Ash)); var row = Row(10); foreach (var e0 in evs) { var e = c.Event(e0.Number); row.AddChild(new NightTicket(c, e, () => H.Go(new EventScreen(f, e))) { OnFocus = () => Info(e), First = e.Number == c.Current }); } acts.AddChild(row); }
        AddChild(At(new ScrollBox(acts), 0, 0, 1, 1, Edge, y, -Edge - InfoWide - 30, -Foot)); if (Focus is NightTicket) return; Info(c.Event(c.Current));
    }
    static float InfoWide => 470 * (1 + (Settings.TextScale - 1) * .4f);
    void Info(SeasonEvent e) { _info?.QueueFree(); _info = Col(12, EventInfo.Card(f.Career!, e, Big.Loud ? 110 : 190, false), Big.Loud ? null : EventInfo.Ends(f.Career!)); AddChild(At(_info, 1, 0, 1, 0, -Edge - InfoWide, 36, -Edge, 40)); }
    void Table(Campaign c, float y)
    {
        var t = c.Table(); var v = Col(4); if (t.Length == 0) v.AddChild(Para("The table opens after your first race.", Ui.Body, null, 700)); foreach (var r in t) v.AddChild(new TableLine(r.Place, r.Id, Speech.Short(r.Id), $"{r.Wins} {(r.Wins == 1 ? "win" : "wins")}", r.Points.ToString(), r.Id == MetaRules.Seven)); v.AddChild(Gap(10)); v.AddChild(Para("Your best run of every night counts. Solo runs do not.", Ui.Small, Ui.Ash, 900)); AddChild(At(v, 0, 0, 0, 0, Edge, y, Edge + 980, 0));
    }
    public override bool Pressed(Act a) => a switch { Act.PageLeft => _bar.Turn(-1), Act.PageRight => _bar.Turn(1), _ => false };
    public override void Shown(bool again) { f.ShowYard(YardShot.Board); f.Radio.Centre = .5f; }
}
/// <summary>One night on the season map.</summary>
public partial class NightTicket : Item
{
    readonly SeasonEvent _e = null!; readonly EventState _s; readonly EventRecord? _r;
    public NightTicket() { } public NightTicket(Campaign c, SeasonEvent e, Action go) { _e = e; _s = c.State(e.Number); _r = c.Record(e.Number); Key = "n" + e.Number; Act = go; Hint = "Open"; Locked = _s == EventState.Locked ? "Finish the nights before it first." : !c.CanEnter(e.Number) ? c.Data.Duel != null ? $"{Speech.Short(c.Data.Duel.Rival)} wants a duel first." : "Decide about the part on the crane first." : null; }
    public override Vector2 _GetMinimumSize() => new(Math.Max(206, Ui.Px(Ui.Small) * 5.6f), Ui.Px(50) + Ui.Px(Ui.Small) * 2.7f + 20);
    public override void _Draw()
    {
        bool shut = _s == EventState.Locked; var r = new Rect2(default, Size); Ui.Plate(this, r, new Color(Ui.Ink, shut ? .55f : .95f)); Glow(r); int n = Ui.Px(50), t = Ui.Px(Ui.Small); var c = shut && Lit01 < .5f ? Ui.Ash with { A = .7f } : Ui.Bone; Ui.Write(this, Ui.Stencil, _e.Number.ToString(), new(18, 8 + n * .82f), n, _s == EventState.Open && Lit01 < .5f ? Ui.Amber : c, 0);
        float x = 18; string name = _e.Name; int cut = name.Length; if (Ui.Width(Ui.Text, name, t) > Size.X - 30) { cut = name.LastIndexOf(' ', Math.Min(name.Length - 1, name.Length * 2 / 3)); if (cut < 1) cut = name.Length; } Ui.Write(this, Ui.Text, name[..cut], new(x, n + 10 + t), t, c, 0); if (cut < name.Length) Ui.Write(this, Ui.Text, name[(cut + 1)..], new(x, n + 10 + t * 2.1f), t, c, 0);
        string mark = _s switch { EventState.Done => _r!.BestPlace > 0 && !_e.Solo ? Ui.Ordinal(_r.BestPlace) : "Done", EventState.Vouched => "Signed off", EventState.Open => "Next", _ => "" }; if (mark != "") Ui.Write(this, Ui.Text, mark, new(Size.X - 14 - Ui.Width(Ui.Text, mark, t), 8 + n * .72f), t, _s == EventState.Done ? Lit01 > .5f ? Ui.White : Ui.Ally : c, 0); if (_r?.Bonus == true) Ui.Icon(this, UiIcon.Bolt, new(Size.X - 26, Size.Y - 26), 26, Ui.Lamp);
    }
}
/// <summary>A line of a results or points table.</summary>
public partial class TableLine : Control
{
    readonly int _p; readonly string _id = "", _name = "", _mid = "", _end = ""; readonly bool _me; readonly Color? _tint; float _in = 1, _wait; readonly string _extra = "";
    public TableLine() { } public TableLine(int place, string pilot, string name, string mid, string end, bool me, Color? tint = null, float wait = -1, string extra = "") { _p = place; _id = pilot; _name = name; _mid = mid; _end = end; _me = me; _tint = tint; _wait = wait; _in = wait >= 0 ? 0 : 1; _extra = extra; MouseFilter = MouseFilterEnum.Ignore; CustomMinimumSize = new(760, Ui.PxBig(Ui.Body) * 1.62f); }
    public override void _Process(double d) { if (_in >= 1) { SetProcess(false); return; } if ((_wait -= (float)d) > 0) return; _in = Math.Min(1, _in + (float)d * 5); QueueRedraw(); }
    public void Finish() { _in = 1; _wait = 0; QueueRedraw(); }
    public override void _Draw()
    {
        if (_in <= 0) return; float a = _in, o = (1 - _in) * (1 - _in) * 60; int px = Ui.Px(Ui.Body - 2), n = Ui.Px(Ui.Body + 4); float y = Size.Y * .5f, h = Size.Y; DrawRect(new(o, 0, Size.X, h - 3), _me ? new Color(.30f, .12f, .07f, .95f * a) : Ui.PanelColor with { A = .90f * a }); if (_tint is { } tc) DrawRect(new(o, 0, 8, h - 3), tc with { A = a }); else if (_me) DrawRect(new(o, 0, 8, h - 3), Ui.Lamp with { A = a });
        Ui.WriteMid(this, Ui.Stencil, _p.ToString(), new(o + 42, y - 1), n, Ui.Bone with { A = a }, 0); Faces.Draw(this, _id, new(o + 78, 0, h - 3, h - 3), a, 1.5f); float x = o + 78 + h + 12; Ui.Write(this, Ui.Text, _name, new(x, y + px * .35f), px, Ui.Bone with { A = a }, 0);
        float e = Ui.Width(Ui.Stencil, _end, n); Ui.Write(this, Ui.Stencil, _end, new(o + Size.X - 22 - e, y + n * .4f), n, Ui.Bone with { A = a }, 0); float xx = o + Size.X - 22 - Math.Max(e, n * 1.6f) - 26; if (_extra != "") { float ew = Ui.Width(Ui.Text, _extra, px); Ui.Write(this, Ui.Text, _extra, new(xx - ew, y + px * .35f), px, Ui.Lamp with { A = a }, 0); xx -= Math.Max(ew, px * 3) + 26; } Ui.Write(this, Ui.Text, _mid, new(xx - Ui.Width(Ui.Text, _mid, px), y + px * .35f), px, Ui.Ash with { A = a }, 0);
    }
}

/// <summary>Everyone Seven has dealings with. One rival at a time in detail.</summary>
public partial class BoardScreen(Front f) : Screen
{
    public override IEnumerable<(Act, string)> Hints => _info is { More: true } ? [(Act.PageRight, "Read on")] : []; public override bool Pressed(Act a) { if (a != Act.PageRight || _info is not { More: true } r) return false; r.Page(); return true; }
    ScrollBox? _info; public override Shade Shade => Shade.Full;
    protected override void Build()
    {
        _info = null; var c = f.Career!; Title("Grudges", "From +4 they want a duel. From −1 they mostly hold their fire."); var v = Col(8); foreach (var r in c.Data.Grudges.Rows()) v.AddChild(new GrudgeCard(r.Rival, r.Text, r.Score, 740, 100, 1) { OnFocus = () => Info(r) }); AddChild(At(new ScrollBox(v), 0, 0, 0, 1, Edge, Top + 14, Edge + 752, -Foot)); if (Items().FirstOrDefault() is GrudgeCard) Info(c.Data.Grudges.Rows()[0]);
    }
    void Info(GrudgeRow r)
    {
        _info?.QueueFree(); var c = f.Career!; var g = c.Data.Grudges.Get(r.Rival); var p = Pilots.Get(r.Rival); var part = PartList.Signature(r.Rival); string sub = Speech.Cap(Speech.Subject(r.Rival)), has = c.HoldsPartOf(r.Rival) ? $"You have it. {sub} wants it back." : c.Garage.RivalLost.GetValueOrDefault(r.Rival)?.Contains(part.Id) == true ? "Sold. Marl may still have it." : "Still on the craft."; var scars = c.Data.Grudges.ScarsOn(r.Rival).ToList(); int mine = scars.Count(s => s.By == MetaRules.Seven), onMe = c.Data.Grudges.ScarsOn(MetaRules.Seven).Count(s => s.By == r.Rival);
        string feel = r.Band switch { GrudgeBand.Ally => "Holds fire and covers you.", GrudgeBand.Warm => "Mostly leaves you alone.", GrudgeBand.Even => "No side taken.", GrudgeBand.Sore => "Aims for you when it is easy.", _ => "Hunts you before anyone else." }; static string N(int n, string one, string many) => n == 1 ? one : $"{(n == 0 ? "No" : n.ToString())} {many}";
        var v = Col(10, Row(22, new Bust(r.Rival, 170, 190), Grow(Col(2, Big.Head(p.Name, 54, Ui.Amber), Para($"Number {p.Number}. {p.Temper}", Ui.Small + 2), Para(feel, Ui.Body - 2, GrudgeCard.ScoreColour(r.Score)), Big.Loud ? Para(r.Text, Ui.Small + 2) : null))), new ScarStrip(scars, p.Paint), Para($"{Scrapes(scars)}{N(mine, "1 mark", "marks")} of your paint on this craft. {N(onMe, "1 mark", "marks")} of theirs on yours.", Ui.Small + 2), Para($"Hits by you: {g.HitsBySeven}. Hits on you: {g.HitsOnSeven}. Times you covered {Speech.Object(r.Rival)}: {g.Favours}.", Ui.Small + 2), Para($"{part.Name}: {PartList.Effects(part)}. {has}", Ui.Small + 2, Ui.Ash)); if (g.Cooldown > 0) v.AddChild(Para(g.Cooldown == 1 ? "Will not ask for a duel in the next race." : $"Will not ask for a duel in the next {g.Cooldown} races.", Ui.Small + 2, Ui.Ash)); _info = new ScrollBox(Col(12, Panel(v, 30, Big.Loud ? 16 : 24), EventInfo.Ends(c))); AddChild(At(_info, 0, 0, 1, 1, Edge + 790, Top + 14, -Edge, -Foot));
    }
    /// <summary>Names whoever left the other scratches on the strip, so white paint there is not taken for yours.</summary>
    static string Scrapes(List<Core.Scar> s) { var by = s.Where(x => x.By != MetaRules.Seven).Select(x => x.By).Distinct().Select(Speech.Short).Take(3).ToArray(); return by.Length == 0 ? "" : $"Scratches from {(by.Length == 1 ? by[0] : string.Join(", ", by[..^1]) + " and " + by[^1])}. "; }
    public override void Shown(bool again) => f.ShowYard(YardShot.Board);
}
/// <summary>A side panel of a craft with every scrape on it, in the colour of whoever left it.</summary>
public partial class ScarStrip : Control
{
    readonly List<Core.Scar> _s = []; readonly Color _paint;
    public ScarStrip() { } public ScarStrip(List<Core.Scar> s, string paint) { _s = s; _paint = new(paint); CustomMinimumSize = new(0, 84); MouseFilter = MouseFilterEnum.Ignore; }
    public override void _Draw()
    {
        DrawRect(new(default, Size), _paint.Darkened(.25f)); for (float x = 14; x < Size.X; x += 74) { DrawCircle(new(x, 9), 2.5f, new(0, 0, 0, .4f)); DrawCircle(new(x, Size.Y - 9), 2.5f, new(0, 0, 0, .4f)); }
        foreach (var s in _s) { float x = (s.Spot % 12 + .3f) / 12 * Size.X, y = 20 + s.Spot / 12 * 34, w = 40 + s.Size * 90; var c = new Color(Pilots.Get(s.By).Paint); for (int i = 0; i < 7; i++) { float k = ((s.Spot * 7 + i * 13) % 10) / 10f; DrawLine(new(x + k * 22, y + i * 3.4f), new(Math.Min(Size.X - 4, x + w * (.55f + .45f * ((i * 5 + s.Spot) % 7) / 7f)), y + i * 3.4f - 5), c with { A = .9f }, 2.6f); } }
    }
}
