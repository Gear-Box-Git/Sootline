using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>A part won in a duel hangs from the crane. Three ways to deal with it, and the rival remembers which.</summary>
public partial class PartScreen(Front f) : Screen
{
    bool _done; PendingPart _w = null!; string _say = "", _score = ""; int _new; bool _busy; float _wait = -1;
    public override Shade Shade => Shade.None; public override string? BackText => null;
    protected override void Build()
    {
        var c = f.Career!; if (!_done) _w = c.Data.Part!; var p = PartList.Get(_w.PartId); string name = Speech.Short(_w.Rival); Title("Yard 9", $"{c.Garage.Scrap} scrap");
        var card = new PartCard(p, c.Garage, _w.WasMine ? $"Yours once. {name} won it, and now you have it back." : $"Won in a duel. {name} wants it back.", PartList.Starter(p.Slot) is var s && _done ? s : null, 520 * (1 + (Settings.TextScale - 1) * .4f)); AddChild(At(card, 1, 0, 1, 0, -Edge - card.CustomMinimumSize.X, 44, -Edge, 50));
        if (_busy) return; var row = Row(14); var fitted = c.Garage.Fit(p.Slot);
        if (!_done)
        {
            string swap = fitted.Essential ? "Goes on tonight" : $"Replaces {fitted.Name}"; row.AddChild(new PlateButton("Bolt it on", () => Do(PartChoice.Fit)) { Note = $"{swap}. {name} goes to {GrudgeCard.ScoreText(MetaRules.FitScore)}", First = true, Sfx = "" }); row.AddChild(new PlateButton("Sell for scrap", () => Do(PartChoice.Sell)) { Note = $"{p.SellPrice} scrap. {name} goes to {GrudgeCard.ScoreText(MetaRules.SellScore)}", Sfx = "" }); row.AddChild(new PlateButton("Give it back, end the grudge", () => Do(PartChoice.Return)) { Note = $"{name} goes to {GrudgeCard.ScoreText(MetaRules.ReturnScore)}", Sfx = "" });
        }
        else { row.AddChild(new PlateButton("To the yard", () => { if (c.Data.Duel != null) H.Swap(new DuelScreen(f)); else f.Hub(); }) { First = true }); row.AddChild(Panel(Ui.Label(_score, Ui.Body, GrudgeCard.ScoreColour(_new)), 24, 8)); }
        AddChild(At(row, 0, 1, 1, 1, Edge, -Foot - Ui.Px(Ui.Body) * 3.2f, -Edge, -Foot - 10)); row.Alignment = BoxContainer.AlignmentMode.Begin; foreach (var k in row.GetChildren()) ((Control)k).SizeFlagsVertical = SizeFlags.ShrinkEnd;
    }
    public override void Shown(bool again) { if (again) return; f.ShowYard(YardShot.Part); f.Yard.Hang(_w.PartId); f.Mood("yard"); f.Radio.Centre = .40f; f.Radio.Say(Speech.Marl, Core.Lines.For(Speech.Marl, Moment.DuelAdvice)[1].Text); }
    void Do(PartChoice choice)
    {
        var c = f.Career!; var p = PartList.Get(_w.PartId); bool own = Campaign.IsOwnPart(_w.Rival, _w.PartId); _new = c.Decide(choice); foreach (var x in c.CollectPaints()) H.Toast($"New paint: {x.Name}"); f.Save(); _done = _busy = true; string name = Speech.Short(_w.Rival); _score = $"{name} is now at {GrudgeCard.ScoreText(_new)}"; f.Radio.Hush();
        var m = choice switch { PartChoice.Fit => Moment.PartFitted, PartChoice.Sell => Moment.PartSold, _ => Moment.PartReturned }; var line = f.Lines.Pick(_w.Rival, m, 0, own); int mood = choice == PartChoice.Return ? 1 : -1; Rebuild();
        void End() { _busy = false; Rebuild(); f.Radio.Say(line, mood); f.Radio.Say(f.Lines.Pick(Speech.Marl, m), 0, true); }
        if (choice == PartChoice.Fit) f.Yard.Lower(() => { f.Dress(); f.Yard.Weld(p.Slot, 1.9f); _then = End; _wait = 1.5f; }); else { Sound.Ui(choice == PartChoice.Sell ? "scrap" : "give"); f.Yard.Hoist(() => { _then = End; _wait = .15f; }); }
    }
    Action? _then; public override void Tick(float dt) { if (_wait < 0 || (_wait -= dt) > 0) return; _wait = -1; var t = _then; _then = null; t?.Invoke(); }
}

/// <summary>Swap what you own, or buy from Marl. The craft in the shed changes as you look.</summary>
public partial class PartsScreen(Front f) : Screen
{
    int _tab; TabBar9 _bar = null!; Control? _card; Part? _on; Campaign C => f.Career!;
    public override IEnumerable<(Act, string)> Hints => _tab == 0 && _on is { Essential: false } ? [(Act.Extra, $"Sell for {_on.SellPrice}")] : [];
    protected override void Build()
    {
        var g = C.Garage; _card = null; _on = null; Title("Parts", $"{g.Scrap} scrap"); _bar = new TabBar9(["On the craft", "Marl's shelf"], _tab, n => { _tab = n; Focus = null; f.Dress(); Rebuild(); if (n == 1 && !Big.Loud) f.Radio.Say(f.Lines.Pick(Speech.Marl, Moment.Shop)); }); float y = Top + 14; AddChild(At(_bar, 0, 0, 0, 0, Edge, y, Edge + _bar.GetCombinedMinimumSize().X, y + Ui.Px(Ui.Body) * 1.7f)); y += Ui.Px(Ui.Body) * 1.7f + 16; var v = Col(0); float w = 720 * (1 + (Settings.TextScale - 1) * .6f);
        if (_tab == 0)
            foreach (var slot in Enum.GetValues<PartSlot>()) { var own = g.OwnedIn(slot).ToList(); int at = own.FindIndex(p => p.Id == g.Fit(slot).Id); v.AddChild(new ChoiceRow(Words.Slot(slot), [.. own.Select(p => p.Name)], at, i => { g.TryFit(own[i].Id); f.Save(); f.Dress(); f.Yard.Weld(slot, .7f, false); Sound.Ui("fit"); Show(own[i]); }) { MinWide = w, Key = slot.ToString(), OnFocus = () => Show(g.Fit(slot)), Hint = own.Count > 1 ? "Change" : null }); }
        else
        {
            var shop = g.Shop(C.Act).OrderBy(p => p.Slot).ThenBy(p => p.Price).ToList(); if (shop.Count == 0) v.AddChild(Para("Shelf is bare. You have bought everything Marl will admit to.", Ui.Body, null, w));
            foreach (var p in shop) v.AddChild(new PanelRow(p.Name, $"{p.Price}", () => Buy(p)) { MinWide = w, Key = p.Id, OnFocus = () => { Show(p); f.Dress(p); }, Hint = "Buy and fit", Sfx = "", Locked = p.Price > g.Scrap ? $"{p.Price - g.Scrap} scrap short." : null });
        }
        AddChild(At(Panel(new ScrollBox(v), 10, 8), 0, 0, 0, 0, Edge, y, Edge + w + 24, Math.Min(y + v.GetCombinedMinimumSize().Y + 18, GetViewportRect().Size.Y - Foot)));
    }
    void Show(Part p) { f.Yard.Face(p.Slot); _on = p; _card?.QueueFree(); var g = C.Garage; var now = g.Fit(p.Slot); _card = new PartCard(p, g, $"{Words.Slot(p.Slot)}. " + p.Flavour + (_tab == 1 && !now.Essential ? $" Takes the place of {now.Name}." : ""), _tab == 0 ? PartList.Starter(p.Slot) : null, 500 * (1 + (Settings.TextScale - 1) * .4f)); AddChild(At(_card, 1, 0, 1, 0, -Edge - _card.CustomMinimumSize.X, 44, -Edge, 50)); }
    void Buy(Part p) { var g = C.Garage; if (!g.TryBuy(p.Id, C.Act)) { Sound.Ui("error"); H.Toast(f.Lines.Pick(Speech.Marl, Moment.LowScrap)?.Text ?? "Not enough scrap.", true); return; } g.TryFit(p.Id); bool kept = f.Save(); f.Dress(); Sound.Ui("buy"); f.Yard.Weld(p.Slot, 1.6f); if (kept) H.Toast($"{p.Name} is on the craft."); Rebuild(); }
    public override bool Pressed(Act a)
    {
        switch (a)
        {
            case Act.PageLeft: return _bar.Turn(-1); case Act.PageRight: return _bar.Turn(1);
            case Act.Extra when _tab == 0:
                if (_on is not { Essential: false } p) { Sound.Ui("error"); H.Toast("Starter parts stay here.", true); return true; }
                H.Ask($"Sell {p.Name}?", $"Marl pays {p.SellPrice} scrap. " + (p.Signature != null ? "She will keep it on her shelf for a while." : "She may sell it back to you for the full price."), ("Keep it", null), ("Sell it", () => { C.Garage.TrySell(p.Id); bool kept = f.Save(); f.Dress(); Sound.Ui("scrap"); if (kept) H.Toast($"Sold for {p.SellPrice} scrap."); Rebuild(); })); return true;
        }
        return false;
    }
    public override void Shown(bool again) { f.ShowYard(YardShot.Shop); if (_on != null) f.Yard.Face(_on.Slot); f.Radio.Centre = .44f; }
    public override void Closed() => f.Dress();
}

/// <summary>Paint is earned, never bought. Looking at a tin paints the craft for as long as you look.</summary>
public partial class PaintScreen(Front f) : Screen
{
    Label? _name, _how; Campaign C => f.Career!;
    protected override void Build()
    {
        var g = C.Garage; Title("Paint", $"{g.Paints.Count} of {Paints.All.Length} earned"); _name = Big.Head("", 54, Ui.Amber); _how = Para("", Ui.Body - 2, null, 520); var grid = new GridContainer { Columns = 3, MouseFilter = MouseFilterEnum.Ignore }; grid.AddThemeConstantOverride("h_separation", 10); grid.AddThemeConstantOverride("v_separation", 10);
        foreach (var p in Paints.All) { bool have = g.Paints.Contains(p.Id); int n = Math.Min(p.Count, Totals.Get(C.Data.Totals, p.Need)); grid.AddChild(new PaintTin(p, have, g.Paint == p.Id, have ? "" : $"{Count(p, n)} of {Count(p, p.Count)}", () => { g.Paint = p.Id; bool kept = f.Save(); f.Dress(); if (kept) H.Toast($"{p.Name} it is."); Rebuild(); }) { First = g.Paint == p.Id, OnFocus = () => { f.Dress(null, p.Id); _name.Text = p.Name; _how.Text = p.How; } }); }
        AddChild(At(new ScrollBox(grid), 0, 0, 0, 1, Edge, Top + 16, Edge + 724, -Foot)); var card = Panel(Col(4, _name, _how)); AddChild(At(card, 1, 0, 1, 0, -Edge - 576, 44, -Edge, 50));
    }
    static string Count(Paint p, int n) => p.Need == Stat.AirTenths ? $"{n / 10} s" : n.ToString();
    public override void Shown(bool again) => f.ShowYard(YardShot.Paint); public override void Closed() => f.Dress();
}
public partial class PaintTin : Item
{
    readonly Paint _p = null!; readonly bool _have, _now; readonly string _todo = "";
    public PaintTin() { } public PaintTin(Paint p, bool have, bool now, string todo, Action use) { _p = p; _have = have; _now = now; _todo = todo; Act = use; Key = p.Id; Hint = "Use"; Sfx = "fit"; Locked = have ? null : p.How; CustomMinimumSize = new(232, 92 + Ui.Px(Ui.Small) * 1.5f); }
    public override void _Draw()
    {
        int t = Ui.Px(Ui.Small - 2), fit = t; while (fit > 16 && Ui.Width(Ui.Text, _p.Name, fit) > Size.X - 24) fit--; var r = new Rect2(default, Size); Ui.Plate(this, r, new(Ui.Ink, .95f)); Glow(r); var sw = new Rect2(14, 12, Size.X - 28, Size.Y - t * 1.5f - 20); var body = new Color(_p.Body); DrawRect(sw, _have ? body : body.Lerp(Ui.Ink, .45f)); DrawRect(new(sw.Position + new Vector2(sw.Size.X * .68f, 0), new(sw.Size.X * .32f, sw.Size.Y)), _have ? new Color(_p.Trim) : new Color(_p.Trim).Lerp(Ui.Ink, .5f));
        if (_todo != "") Ui.WriteMid(this, Ui.TextBold, _todo, sw.GetCenter(), Ui.Px(Ui.Small), Ui.White); else if (_now) Ui.Tag(this, "On now", sw.GetCenter(), Ui.Px(Ui.Small - 2), TagStyle.Bone); Ui.Write(this, Ui.Text, _p.Name, new(14, Size.Y - t * .55f), fit, _have || Lit01 > .5f ? Ui.Bone : Ui.Ash, 0);
    }
}
