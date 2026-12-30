using Godot;
namespace Sootline.Game;

/// <summary>
/// What this race is about. Up to three short rows under the lap clock (gap to a ghost, who goes out next, team place), and a goal
/// card at the left that comes up at the start and again for a moment when a bonus goal moves. Draws nothing the rest of the time.
/// </summary>
public partial class HudBoard : Control
{
    struct Row { public string Label, Value; public Color Tint; }
    readonly Hud _h; readonly Row[] _rows = new Row[3]; int _count; bool _drew;
    string _goal = "", _bonus = "", _progress = ""; bool _met, _lost; float _age = 99, _life;
    public HudBoard(Hud h) { _h = h; SetAnchorsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; for (int i = 0; i < 3; i++) _rows[i] = new() { Label = "", Value = "" }; }

    /// <summary>An empty label removes the row. Strings are compared, so callers may set the same text every tick.</summary>
    public void Set(int i, string label, string value, Color tint)
    {
        ref var r = ref _rows[i]; if (r.Label == label && r.Value == value && r.Tint == tint) return;
        r.Label = label; r.Value = value; r.Tint = tint; _count = 0; foreach (var x in _rows) if (x.Label != "") _count++; QueueRedraw();
    }
    public void Goals(string goal, string bonus, string progress, bool met, bool lost, float seconds)
    { _goal = goal; _bonus = bonus; _progress = progress; _met = met; _lost = lost; if (_age >= _life) _age = 0; else _age = Mathf.Min(_age, .2f); _life = seconds; QueueRedraw(); }
    public void Present(float dt) { _age += dt; bool on = _age < _life; if (on || _drew) QueueRedraw(); _drew = on; }

    int Size1 => Ui.Px(_h.M.Lap * .8f);
    float Top => _h.Safe.Position.Y + Ui.Px(_h.M.Lap) * (_h.ShowsBest ? 4.35f : 3.1f);
    /// <summary>Room the rows take, so notices can start below them.</summary>
    public float Height => _count * Size1 * 1.25f + (_count > 0 ? Ui.Px(_h.M.Lap) * .5f : 0) + (_h.ShowsBest ? Ui.Px(_h.M.Lap) * 1.2f : 0);

    /// <summary>Lower edge of the goal card and of the rows, or 0 while they are not shown.</summary>
    public bool GoalUp => _age < _life;
    public float GoalBottom => _age < _life ? _goalEnd : 0; float _goalEnd;
    public float RowsBottom => _count > 0 ? Top + Height : 0;

    public override void _Draw()
    {
        var s = _h.Safe; int size = Size1; float y = Top;
        foreach (var r in _rows)
        {
            if (r.Label == "") continue;
            float w = r.Value == "" ? 0 : Ui.Figures(this, Ui.Text, r.Value, new(s.End.X, y), 1, size, r.Tint) + size * .4f;
            Ui.Write(this, Ui.Text, r.Label, new(s.End.X - w - Ui.Width(Ui.Text, r.Label, size), y), size, r.Value == "" ? r.Tint : Ui.Bone); y += size * 1.25f;
        }
        if (_age < _life) DrawGoals();
    }
    void DrawGoals()
    {
        var s = _h.Safe; int head = Ui.Px(_h.M.Name * 1.5f), text = Ui.Px(_h.M.Name * 1.2f); float a = Mathf.Clamp(Mathf.Min(_age / .15f, (_life - _age) / .35f), 0, 1), pad = head * .5f;
        float wg = _goal == "" ? 0 : Ui.Width(Ui.Text, "Goal", text) + text * .6f + Ui.Width(Ui.Stencil, _goal, head), wb = _bonus == "" ? 0 : Ui.Width(Ui.Text, "Bonus", text) + text * .6f + Ui.Width(Ui.Text, _bonus, text) + (_progress == "" ? 0 : text * .8f + Ui.Width(Ui.Stencil, _progress, head));
        float h = pad * 1.4f + (_goal == "" ? 0 : head * 1.25f) + (_bonus == "" ? 0 : head * 1.25f), w = Mathf.Max(wg, wb) + pad * 2 + 7;
        var r = new Rect2(s.Position.X - (1 - a) * 30, s.Position.Y + (_h.Sim.Craft.Length > 1 ? Ui.PxBig(_h.M.Place) * .95f : 0), w, h);
        _goalEnd = r.End.Y; // the radio card starts below this one
        Ui.Plate(this, r, Ui.PanelColor with { A = .88f * a }); DrawRect(new(r.Position, new(7, h)), Ui.Amber with { A = a });
        float x = r.Position.X + 7 + pad, y = r.Position.Y + pad * .7f + head * .95f;
        if (_goal != "") { float l = Ui.Width(Ui.Text, "Goal", text) + text * .6f; Ui.Write(this, Ui.Text, "Goal", new(x, y), text, Ui.Ash with { A = a }, 0); Ui.Write(this, Ui.Stencil, _goal, new(x + l, y), head, Ui.Bone with { A = a }, 0); y += head * 1.25f; }
        if (_bonus == "") return;
        // Done reads "Done", lost reads "Gone": words, not only colours.
        var tint = _met ? Ui.Ally : _lost ? Ui.Ash : Ui.Lamp; float bl = Ui.Width(Ui.Text, "Bonus", text) + text * .6f, bw = Ui.Width(Ui.Text, _bonus, text);
        Ui.Write(this, Ui.Text, "Bonus", new(x, y), text, Ui.Ash with { A = a }, 0); Ui.Write(this, Ui.Text, _bonus, new(x + bl, y), text, (_lost ? Ui.Ash : Ui.Bone) with { A = a }, 0);
        if (_progress != "") Ui.Write(this, Ui.Stencil, _progress, new(x + bl + bw + text * .8f, y), head, tint with { A = a }, 0);
    }
}
