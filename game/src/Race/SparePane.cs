using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>
/// What three players see in the fourth quarter: the whole course with everyone on it, the order, and the biggest debts between players.
/// The map is drawn once. Dots move every frame, words change only when the order or a debt does.
/// </summary>
public partial class SparePane : Control
{
    sealed partial class Layer(Action<Layer> paint) : Control { readonly Action<Layer> _p = paint; public override void _Draw() => _p(this); }
    readonly RaceView _race = null!; readonly CourseMap _map = null!; readonly Layer _dots = null!, _words = null!; string[] _names = []; Color[] _tint = []; int _key = -1; float _wait;
    /// <summary>One line about who owes whom, or null. Asked twice a second.</summary>
    public Func<string?>? Debts; string? _debt;
    static readonly string[] Num = [.. Enumerable.Range(0, 17).Select(i => i.ToString())];
    public SparePane() { }
    public SparePane(RaceView race)
    {
        _race = race; MouseFilter = MouseFilterEnum.Ignore; ClipContents = true;
        AddChild(_map = new CourseMap(race.Sim.Course.Id, 100, true)); _map.AnchorRight = .60f; _map.AnchorBottom = 1; _map.OffsetLeft = _map.OffsetTop = 6; _map.OffsetBottom = -70;
        _dots = new Layer(Dots) { MouseFilter = MouseFilterEnum.Ignore }; _words = new Layer(Words) { MouseFilter = MouseFilterEnum.Ignore }; foreach (var l in new[] { _words, _dots }) { l.SetAnchorsPreset(LayoutPreset.FullRect); AddChild(l); }
        _names = [.. race.Sim.Craft.Select(c => race.NameOf?.Invoke(c.Index) ?? (c.Player >= 0 ? Ui.PlayerName(c.Player) : Pilots.Get(c.PilotId).Short))]; _tint = [.. race.Sim.Craft.Select(c => c.Player >= 0 ? Ui.PlayerColour(c.Player) : new Color(Pilots.Get(c.PilotId).Paint).Lerp(Ui.Ash, .45f))];
    }
    public override void _Draw() => DrawRect(new(Vector2.Zero, Size), new("1a1714"));
    public void Present(float dt)
    {
        _dots.QueueRedraw(); if ((_wait -= dt) > 0) return; _wait = .2f; int key = Settings.ColourSafe ? 1 : 0; key = key * 31 + (int)(Settings.TextScale * 100); foreach (int i in _race.Sim.Order) key = key * 31 + i * 4 + (_race.Sim.Craft[i].Out ? 1 : _race.Sim.Craft[i].Finished ? 2 : 0);
        var d = Debts?.Invoke(); if (key == _key && d == _debt) return; _key = key; _debt = d; _words.QueueRedraw();
    }
    static bool Off(Craft c) => c.State is CraftState.Eliminated or CraftState.Waiting;
    void Dots(Layer b)
    {
        var at = _map.Position; foreach (int pass in (ReadOnlySpan<int>)[0, 1]) foreach (var c in _race.Sim.Craft)
            {
                if (Off(c) || (c.Player >= 0) != (pass == 1)) continue; var p = _race.Visuals[c.Index].Shown.Origin; var q = at + _map.Put(p.X, p.Z);
                if (pass == 0) { b.DrawCircle(q, 8, Ui.Ink, true, -1, true); b.DrawCircle(q, 5.5f, _tint[c.Index], true, -1, true); continue; }
                b.DrawCircle(q, 17, Ui.White, true, -1, true); b.DrawCircle(q, 14.5f, _tint[c.Index], true, -1, true); Ui.WriteMid(b, Ui.TextBold, Num[c.Player + 1], q, 23, Ui.On(_tint[c.Index]), 0);
            }
    }
    void Words(Layer b)
    {
        var order = _race.Sim.Order; float x = Size.X * .62f, end = Size.X - 22, foot = _debt == null ? 20 : 74, row = (Size.Y - foot - 20) / Math.Max(6, order.Length); int px = Math.Min(Ui.Px(29), (int)(row * .66f)); float y = 20 + row * .5f;
        for (int i = 0; i < order.Length; i++, y += row)
        {
            var c = _race.Sim.Craft[order[i]]; bool me = c.Player >= 0, off = Off(c) || c.Salvage; var tint = _tint[c.Index]; var ink = off ? Ui.Ash : me ? Ui.On(tint) : Ui.Bone;
            if (me && !off) b.DrawRect(new(x, y - row * .43f, end - x, row * .86f), tint); else Ui.Slant(b, x + px * 1.35f, y - px * .34f, px * .3f, px * .68f, px * .16f, off ? Ui.Ash : tint);
            Ui.Write(b, Ui.Stencil, Num[i + 1], new(x + 12, y + px * .4f), px, ink, 0); string n = _names[c.Index]; int fit = px; string tail = c.Salvage ? "Salvage" : off ? "Out" : c.Finished ? "Home" : ""; float tw = tail == "" ? 0 : Ui.Width(Ui.Text, tail, px) + 14; while (fit > 14 && Ui.Width(Ui.Text, n, fit) > end - x - px * 2 - tw - 8) fit--;
            Ui.Write(b, Ui.Text, n, new(x + px * 1.95f, y + fit * .35f), fit, ink, 0); if (tw > 0) Ui.Write(b, Ui.Text, tail, new(end - tw, y + px * .35f), px, ink, 0);
        }
        if (_debt == null) return; int s = Ui.Px(28); while (s > 16 && Ui.Width(Ui.Text, _debt, s) > Size.X - 60) s--; b.DrawRect(new(22, Size.Y - 64, Size.X - 44, 2), Ui.Rule); Ui.WriteMid(b, Ui.Text, _debt, new(Size.X * .5f, Size.Y - 34), s, Ui.Lamp, 0);
    }
}
