using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>
/// What a race came to. Places come in from the back, then the goal, the scrap and each grudge, one by one. Accept shows the rest at once.
/// </summary>
public partial class ResultsScreen(Front f, RaceReport r, RaceOutcome o, int actBefore) : Screen
{
    readonly List<(float at, Action act)> _show = []; float _t; bool _all; Label? _scrap; int _sum, _shown; bool _built;
    public override string? BackText => null; public override Shade Shade => Shade.Full;
    /// <summary>The next press of Accept races the same night again.</summary>
    internal bool Again => _all && Focus is { Key: "again" };
    bool CanRetry => f.Career!.CanEnter(r.Event.Number) && r.Ending == Ending.None;
    protected override void Build()
    {
        bool still = _built; _built = true; _show.Clear(); var c = f.Career!; var rows = o.Rows!; var me = rows.First(x => x.PilotId == MetaRules.Seven); bool solo = r.Event.Solo; float t = .15f;
        string head = solo ? r.Met ? "In time" : "Too slow" : r.Event.Mode == RaceMode.Teams ? $"Your pair came {Ui.Ordinal(r.Place)}" : r.Place == 1 ? "You won" : $"You came {Ui.Ordinal(r.Place)}"; Title(head, $"{r.Event.Name}. Goal: {r.Target}" + (r.Met ? ". Done" : ". Missed")); float y = Top + 20, w = 860 * (1 + (Settings.TextScale - 1) * .25f);
        var left = Col(0); if (solo) { left.AddChild(new TableLine(1, MetaRules.Seven, "Your time", "", Ui.Clock(me.Time), true, null, still ? -1 : .1f)); left.AddChild(new TableLine(2, MetaRules.Seven, "Best lap", "", Ui.Clock(me.BestLap), false, null, still ? -1 : .3f)); if (c.Record(r.Event.Number) is { BestTime: > 0 } rec) left.AddChild(new TableLine(3, MetaRules.Seven, "Your best here", "", Ui.Clock(rec.BestTime), false, null, still ? -1 : .5f)); t = .9f; }
        else
        {
            var cfg = o.Sim.Config; int mine = cfg.Entrants[me.Craft].Team; for (int i = 0; i < rows.Length; i++) { var x = rows[i]; float wait = (rows.Length - 1 - i) * .11f + .1f; bool pair = mine >= 0 && cfg.Entrants[x.Craft].Team == mine; left.AddChild(new TableLine(x.Place, x.PilotId, x.PilotId == MetaRules.Seven ? "Seven, you" : Speech.Short(x.PilotId) + (pair ? ", your pair" : ""), Words.Fate(x, r.Event.Mode), x.Points.ToString(), pair || x.PilotId == MetaRules.Seven, null, still ? -1 : wait, x.DoubledByCharge ? "Charged, double" : "")); } t = 1.15f;
        }
        AddChild(At(left, 0, 0, 0, 0, Edge, y, Edge + w, 0)); var right = Col(12); var sc = new ScrollBox(right); AddChild(At(sc, 0, 0, 1, 1, Edge + w + 40, 44, -Edge, -Foot - Ui.Px(Ui.Body) * 2.1f - 20)); void Add(Control k, string sfx = "", float gap = .3f) { right.AddChild(k); if (still) return; k.Modulate = new(1, 1, 1, 0); _show.Add((t, () => { k.CreateTween().TweenProperty(k, "modulate:a", 1f, .14); if (sfx != "") Sound.Ui(sfx); })); t += gap; }
        // scrap
        _sum = r.Scrap.Sum(l => l.Amount); var box = Col(4); var total = _scrap = Big.Head($"{(still ? _sum : 0)} scrap", 52, Ui.Amber); box.AddChild(total); foreach (var l in r.Scrap) box.AddChild(Pair(l.Text, "+" + l.Amount)); box.AddChild(Pair(r.Event.Bonus.Text, r.Bonus ? "Bonus done" : "Bonus missed", r.Bonus ? Ui.Ally : Ui.Ash)); box.AddChild(Pair("In your tin now", c.Garage.Scrap.ToString())); Add(Panel(box, 26, 14), "scrap", .45f); _shown = still ? _sum : 0;
        if (r.Vouched) Add(Note("Marl signed you through to the next night."), "confirm"); else if (!r.Met && c.NextTry(r.Event, CourseLibrary.Get(r.Event.CourseId)) is { } ease) Add(Note(ease));
        // grudges: one line for each rival, with what happened in order
        foreach (var g in r.Grudges.GroupBy(x => x.Rival).Select(g => (id: g.Key, all: g.ToList())).Where(g => g.all.Sum(x => x.Delta) != 0).OrderByDescending(g => Math.Abs(g.all.Sum(x => x.Delta)))) { int d = g.all.Sum(x => x.Delta), end = c.Data.Grudges.Score(g.id); string why = c.Data.Grudges.Get(g.id).Reason; Add(new GrudgeMove(g.id, end - d, end, why), "move", .38f); }
        if (!r.Grudges.Any(x => x.Delta != 0) && !solo) Add(Note("Nobody thinks any better or worse of you."));
        foreach (var u in r.Unlocked) Add(Note(u.StartsWith("Course: ") ? $"New course: {u[8..]}" : u.StartsWith("Class: ") ? $"New class: {u[7..]}" : SeasonPlan.ActNames.Contains(u) ? $"Next act: {u}" : u, Ui.Lamp), "confirm"); foreach (var p in r.Paints) Add(Note($"New paint: {p.Name}", Ui.Lamp), "fit");
        if (c.Data.Duel is { } du) Add(new StaticGrudge(c.Data.Grudges.Rows().First(x => x.Rival == du.Rival), 560), "error"); right.AddChild(Gap(6));
        var bar = Row(14); var next = new PlateButton(r.Ending != Ending.None ? "The road is open" : c.Data.Duel != null ? $"{Speech.Short(c.Data.Duel.Rival)} wants a word" : "Continue", () => f.AfterEvent(r, actBefore)) { First = r.Met || r.Vouched || !CanRetry, Key = "next" }; var again = new PlateButton(r.Met ? "Race again" : "Try again", () => f.RunEvent(r.Event)) { First = !r.Met && !r.Vouched && CanRetry, Key = "again", Locked = CanRetry ? null : "Not now. Somebody is waiting for you." };
        if (!r.Met && !r.Vouched && CanRetry) { bar.AddChild(again); bar.AddChild(next); } else { bar.AddChild(next); if (r.Ending == Ending.None) bar.AddChild(again); else again.Free(); } bar.GrowHorizontal = GrowDirection.Begin; bar.GrowVertical = GrowDirection.Begin; AddChild(At(bar, 1, 1, 1, 1, -Edge, -Foot, -Edge, -Foot)); if (still) _all = true;
    }
    static Control Pair(string a, string b, Color? c = null) { var h = Row(20, Grow(Para(a, Ui.Small + 4)), Mid(Ui.Label(b, Ui.Small + 4, c))); return h; }
    static Control Note(string s, Color? c = null) => Panel(Para(s, Ui.Body - 2, c), 26, 12);
    public override void Shown(bool again)
    {
        if (again) return; f.Radio.Centre = Big.Loud ? .27f : .5f; f.Radio.Lift = Big.Loud ? 36 : 118; f.Radio.Low = true; if (r.Vouched) f.Radio.Say(f.Lines.Pick(Speech.Marl, Moment.Vouched)); else if (!r.Met) f.Radio.Say(f.Lines.Pick(Speech.Marl, Moment.Missed)); else if (Core.Lines.For(Speech.Marl, Moment.After, r.Event.Number) is { Length: > 0 } l) f.Radio.Say(l[0]);
    }
    public override void Closed() { f.Radio.Low = false; f.Radio.Lift = 118; }
    public override void Tick(float dt)
    {
        _t += dt; while (_show.Count > 0 && _show[0].at <= _t) { var a = _show[0].act; _show.RemoveAt(0); a(); } if (_show.Count == 0) _all = true;
        if (_shown < _sum && _t > 1.2f) { _shown = Math.Min(_sum, _shown + Math.Max(1, (int)(_sum * dt * 1.6f))); _scrap!.Text = $"{_shown} scrap"; }
    }
    public override bool Pressed(Act a) { if (a != Act.Accept || _all) return false; Skip(); return true; }
    void Skip() { _all = true; foreach (var (_, act) in _show) act(); _show.Clear(); _shown = _sum; _scrap!.Text = $"{_sum} scrap"; foreach (var l in FindChildren("*", "", true, false).OfType<TableLine>()) l.Finish(); }
}
/// <summary>A rival's score sliding from old to new.</summary>
public partial class GrudgeMove : Control
{
    readonly string _id = "", _why = ""; readonly int _from, _to; float _t; readonly TextParagraph _p = new();
    public GrudgeMove() { } public GrudgeMove(string id, int from, int to, string why) { _id = id; _from = from; _to = to; _why = why; MouseFilter = MouseFilterEnum.Ignore; CustomMinimumSize = new(420, Ui.Px(Ui.Body) * 1.1f + Ui.Px(Ui.Small) * 1.5f + 20); }
    public override void _Process(double d) { if (_t < 1 && Modulate.A > .5f) { _t = Math.Min(1, _t + (float)d * 2.2f); QueueRedraw(); } }
    public override void _Draw()
    {
        int n = Ui.Px(Ui.Body), t = Ui.Px(Ui.Small), s = Ui.Px(50); Ui.Plate(this, new(default, Size), Ui.PanelColor); Faces.Draw(this, _id, new(0, 0, Size.Y, Size.Y), 1, 1.3f); Ui.Edge(this, new(Size.Y, 0, 6, Size.Y), _to > _from); float x = Size.Y + 26; string a = GrudgeCard.ScoreText(_from), b = GrudgeCard.ScoreText(_to); float bw = Ui.Width(Ui.Stencil, "+4", s), y = Size.Y * .5f + s * .4f, x2 = Size.X - 22 - bw, k = Mathf.SmoothStep(0, 1, _t);
        Ui.Write(this, Ui.Stencil, b, new(x2, y + (1 - k) * 14), s, GrudgeCard.ScoreColour(_to) with { A = k }, 0); Ui.Write(this, Ui.Stencil, a, new(x2 - bw - 46, y), s, Ui.Ash, 0); var m = new Vector2(x2 - 26, Size.Y * .5f); Ui.Tri(this, m + new Vector2(8, 0), m + new Vector2(-6, -9), m + new Vector2(-6, 9), Ui.Ash with { A = k });
        Ui.Write(this, Ui.Stencil, Speech.Short(_id), new(x, 10 + n * .82f), n, Ui.Bone, 0); _p.Clear(); _p.AddString(_why, Ui.Text, t); _p.Width = x2 - bw - 60 - x; _p.MaxLinesVisible = 1; _p.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; _p.Draw(GetCanvasItem(), new(x, 12 + n * .95f), Ui.Bone);
    }
}

/// <summary>A rival has had enough. The grid of tonight's course, both craft nose on, and what each stands to lose.</summary>
public partial class DuelScreen(Front f) : Screen
{
    public override Shade Shade => Shade.Sides; public override string? BackText => "To the yard";
    protected override void Build()
    {
        var c = f.Career!; var d = c.Data.Duel!; var rows = c.Data.Grudges.Rows(); var top = rows.Where(r => r.Rival == d.Rival).Concat(rows.Where(r => r.Rival != d.Rival)).Take(Settings.TextScale > 1.2f ? 2 : 3); Title("Grudges"); var v = Col(12); foreach (var r in top) v.AddChild(new StaticGrudge(r, 620, 122)); AddChild(At(v, 0, 0, 0, 0, Edge, 40 + Ui.PxBig(Ui.Title) * 1.1f, Edge + 620, 0));
        string who = Speech.Short(d.Rival); var right = Col(4, Right(Big.Head("Settle it", 126)), Right(Ui.Label("One lap. Loser hands over a part.", Ui.Body)), Gap(14)); string win = d.RivalStake != null ? PartList.Get(d.RivalStake).Name : $"{Campaign.EmptyHandsPurse} scrap", lose = d.SevenStake != null ? PartList.Get(d.SevenStake).Name : "Nothing. You have only starter parts";
        var stake = Panel(Col(2, Ui.Label("If you win, you get", Ui.Small, Ui.Ash), Para(win, Ui.Body + 2, Ui.Lamp, 420), Gap(6), Ui.Label($"If {who} wins, {Speech.Subject(d.Rival)} gets", Ui.Small, Ui.Ash), Para(lose, Ui.Body + 2, null, 420)), 26, 16); stake.SizeFlagsHorizontal = SizeFlags.ShrinkEnd; right.AddChild(stake); right.GrowHorizontal = GrowDirection.Begin; AddChild(At(right, 1, 0, 1, 0, -Edge, 34, -Edge, 34));
        var bar = Row(14, new PlateButton("Settle it", f.RunDuel, 48) { First = true }, new PlateButton("Walk away", Walk, 48)); bar.GrowVertical = GrowDirection.Begin; AddChild(At(bar, 0, 1, 0, 1, Edge, -44, Edge + 600, -44));
        static Label Right(Label l) { l.HorizontalAlignment = HorizontalAlignment.Right; return l; }
        void Walk() => H.Ask("Walk away?", d.SevenStake != null ? $"That counts as losing. {who} takes {PartList.Get(d.SevenStake).Name} and the grudge is settled." : $"That counts as losing, but you have nothing {Speech.Subject(d.Rival)} wants. The grudge is settled.", ("Stay", null), ("Walk away", f.ForfeitDuel));
    }
    public override void Shown(bool again)
    {
        var c = f.Career!; var d = c.Data.Duel!; f.ShowPlace(Modes.DuelCourse(d.CourseId), PlaceShot.Grid, [(MetaRules.Seven, Outfit.Seven(c)), (d.Rival, Outfit.Rival(d.Rival, c))]); Sound.PlayMusic("duel"); Sound.Ambience(Sfx.AmbCity, .5f); if (again) return; Sound.Sting("duel_sting"); f.Radio.Centre = Big.Loud ? .6f : .5f; f.Radio.Low = true;
        f.Radio.Say(f.Lines.Pick(d.Rival, Moment.DuelDemand), -1); if (!c.Data.LessonsSeen.Contains(nameof(Skill.Duel))) { c.Data.LessonsSeen.Add(nameof(Skill.Duel)); f.Save(); f.Radio.Say(Core.Lines.For(Speech.Marl, Moment.Lesson, (int)Skill.Duel)[0], 0, true); }
    }
    public override void Closed() => f.Radio.Low = false;
    public override void Back() { Sound.Ui("back"); f.Hub(); }
}
/// <summary>One clear sentence about who won and what changes hands.</summary>
public partial class DuelResultScreen(Front f, DuelReport r) : Screen
{
    public override string? BackText => null;
    protected override void Build()
    {
        string who = Speech.Short(r.Rival); Title(r.Outcome switch { DuelOutcome.Won => "You won it", DuelOutcome.Lost => $"{who} won it", _ => "Dead heat" }, r.Text); var v = Col(16); var g = f.Career!.Data.Grudges.Rows().First(x => x.Rival == r.Rival); v.AddChild(new StaticGrudge(g, 700, 130));
        if (r.PartLost != null) v.AddChild(Panel(Col(4, Ui.Label("Gone from your craft", Ui.Small, Ui.Ash), Big.Head(PartList.Get(r.PartLost).Name, 50, Ui.RedText), Para($"{who} races with it now. Beat {Speech.Object(r.Rival)} in another duel to get it back.", Ui.Small + 4, null, 640)))); foreach (var p in r.Paints) v.AddChild(Panel(Ui.Label($"New paint: {p.Name}", Ui.Body, Ui.Lamp), 26, 12));
        v.AddChild(new PlateButton(r.PartWon != null ? "Bring it to the yard" : "To the yard", () => f.Hub(), 46) { First = true, SizeFlagsHorizontal = SizeFlags.ShrinkBegin }); AddChild(At(v, 0, 0, 0, 0, Edge, Top + 30, Edge + 700, 0));
    }
    public override void Shown(bool again) { if (again) return; f.Radio.Centre = .62f; f.Radio.Say(f.Lines.Pick(r.Rival, r.Outcome == DuelOutcome.Won ? Moment.DuelLost : Moment.DuelWon, 0, Campaign.IsOwnPart(r.Rival, r.PartWon ?? r.PartLost)), r.Outcome == DuelOutcome.Won ? 0 : -1); Sound.RivalSting(r.Rival); }
}
