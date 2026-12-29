using Godot;
namespace Sootline.Game;

/// <summary>Anything that can hold the focus. Draws itself; knows whether it is lit; reacts the same way to pads, keys and mouse.</summary>
public abstract partial class Item : Control
{
    /// <summary>Stable name, so focus survives a rebuild.</summary>
    public string? Key; public bool First; public Action? OnFocus, Act; public string? Hint = "Select";
    /// <summary>Why it cannot be used now. It can still be focused, so the reason can be read.</summary>
    public string? Locked; public string Sfx = "confirm";
    /// <summary>One line about this item, for pages with a help line.</summary>
    public string? Help;
    protected float Lit01; protected bool On; float _press;
    protected Item() { MouseFilter = MouseFilterEnum.Stop; FocusMode = FocusModeEnum.None; }
    protected ScreenHost? Host { get { for (Node? p = GetParent(); p != null; p = p.GetParent()) if (p is Screen s) return s.H; return null; } }
    internal void Lit() { On = true; QueueRedraw(); } internal void Blur() { On = false; QueueRedraw(); }
    public virtual void Click()
    {
        if (Locked != null) { Sound.Ui("error"); Host?.Toast(Locked, true); return; }
        if (Act == null) return; _press = 1; if (Sfx != "") Sound.Ui(Sfx); Act();
    }
    /// <summary>Left or right on the item itself. True when it used the press.</summary>
    public virtual bool Step(int d) => false;
    protected virtual void ClickAt(Vector2 p) => Click();
    public override void _GuiInput(InputEvent e)
    {
        if (Host is not { } h || !h.Live(this)) return;
        if (e is InputEventMouseMotion m && m.Relative != Vector2.Zero && !On) h.SetFocus(this);
        else if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } b) { h.SetFocus(this, true); AcceptEvent(); ClickAt(b.Position); }
    }
    public override void _Process(double delta)
    {
        float to = On ? 1 : 0, dt = (float)delta; if (Lit01 == to && _press <= 0) return; Lit01 = Mathf.MoveToward(Lit01, to, dt * (On ? 11 : 7)); _press = Math.Max(0, _press - dt * 6); QueueRedraw();
    }
    /// <summary>Red plate with a lamp-yellow edge that grows in. Everything in focus wears it.</summary>
    protected void Glow(Rect2 r, float a = 1)
    {
        if (Lit01 <= 0) return; var c = (_press > 0 ? Ui.Red.Lerp(Ui.Lamp, _press * .5f) : Ui.Red) with { A = Lit01 * a }; DrawRect(r, c); DrawRect(new(r.Position, new(8 * Lit01, r.Size.Y)), Ui.Lamp with { A = Lit01 });
    }
    protected static float H(float size) => Ui.Px(size);
}

/// <summary>Bone plate, as in the workshop picture. For the few big choices on a page.</summary>
public partial class PlateButton : Item
{
    public string Text; readonly int _size; int Size9 => _size > Ui.Body ? Ui.PxBig(_size) : Ui.Px(_size); public bool Wide; public string? Note;
    public PlateButton() { Text = ""; } public PlateButton(string text, Action? act, int size = Ui.Body) { Text = text; Act = act; _size = size; Key = text; }
    public override Vector2 _GetMinimumSize() { int px = Size9; float w = Ui.Width(Ui.Text, Text, px) + px * 1.25f; if (Note != null) w = Math.Max(w, Ui.Width(Ui.Text, Note, Ui.Px(Ui.Small)) + px * 1.25f); return new(w, px * 1.9f + (Note != null ? Ui.Px(Ui.Small) * 1.15f : 0)); }
    public override void _Draw()
    {
        var r = new Rect2(default, Size); int px = Size9; Ui.Plate(this, r, Locked != null ? new(Ui.Ink, .82f) : Ui.Bone); Glow(r); var c = Locked != null ? Ui.Ash : Ui.Ink.Lerp(Ui.White, Lit01); if (Locked != null && Lit01 > 0) c = Ui.White;
        if (Note == null) { if (Wide) Ui.Write(this, Ui.Text, Text, new(px * .62f, Size.Y * .5f + px * .35f), px, c, 0); else Ui.WriteMid(this, Ui.Text, Text, r.GetCenter(), px, c, 0); }
        else { int s = Ui.Px(Ui.Small); Ui.Write(this, Ui.Text, Text, new(px * .62f, px * 1.28f), px, c, 0); Ui.Write(this, Ui.Text, Note, new(px * .62f, px * 1.28f + s * 1.25f), s, c with { A = .85f }, 0); }
    }
}

/// <summary>A line of the main menu: large stencil type with no plate until it is in focus.</summary>
public partial class MenuRow : Item
{
    public string Text, Side = ""; readonly int _size;
    public MenuRow() { Text = ""; } public MenuRow(string text, Action act, int size = 58) { Text = text; Act = act; _size = size; Key = text; }
    public override Vector2 _GetMinimumSize() { int px = Ui.PxBig(_size); return new(Ui.Width(Ui.Stencil, Text, px) + px + (Side == "" ? 0 : Ui.Width(Ui.Text, Side, Ui.Px(Ui.Small)) + 30), px * 1.24f); }
    public override void _Draw()
    {
        int px = Ui.PxBig(_size); float w = Ui.Width(Ui.Stencil, Text, px); Glow(new(0, 0, Size.X, Size.Y)); float x = 18 + 8 * Lit01; Ui.Write(this, Ui.Stencil, Text, new(x, Size.Y * .5f + px * .4f), px, Locked != null ? Ui.Ash : Ui.Bone.Lerp(Ui.White, Lit01), 1 - Lit01);
        if (Side != "") { int s = Ui.Px(Ui.Small); Ui.Write(this, Ui.Text, Side, new(Size.X - 18 - Ui.Width(Ui.Text, Side, s), Size.Y * .5f + s * .35f), s, (Lit01 > .5f ? Ui.White : Ui.Lamp), 1 - Lit01); }
    }
}

/// <summary>A row in a dark panel: label on the left, something on the right. Base of the setting rows.</summary>
public partial class PanelRow : Item
{
    public string Label = "", Value = ""; public Color? ValueColour; public float MinWide = 420; public UiIcon? Mark;
    public PanelRow() { } public PanelRow(string label, string value = "", Action? act = null) { Label = label; Value = value; Act = act; Key = label; }
    public override Vector2 _GetMinimumSize() { int px = Ui.Px(Ui.Body - 2); return new(MinWide, px * (Big.Loud ? 1.4f : 1.62f)); }
    protected Color Ink01 => Locked != null && Lit01 < .5f ? Ui.Ash : Ui.Bone.Lerp(Ui.White, Lit01);
    protected void Base() { Glow(new(default, Size)); DrawRect(new(0, Size.Y - 2, Size.X, 2), Ui.Rule with { A = Ui.Rule.A * (1 - Lit01) }); int px = Ui.Px(Ui.Body - 2); Ui.Write(this, Ui.Text, Label, new(16 + 6 * Lit01, Size.Y * .5f + px * .35f), px, Ink01, 0); }
    public override void _Draw() { Base(); int px = Ui.Px(Ui.Body - 2); if (Value != "") Ui.Write(this, Ui.Text, Value, new(Size.X - 16 - Ui.Width(Ui.Text, Value, px), Size.Y * .5f + px * .35f), px, Lit01 > .5f ? Ui.White : ValueColour ?? (Locked != null ? Ui.Ash : Ui.Bone), 0); }
}

/// <summary>Picks one of several values with left and right. Accept goes to the next one.</summary>
public partial class ChoiceRow : PanelRow
{
    readonly IReadOnlyList<string> _all = []; int _at; readonly Action<int>? _set; public bool Wrap = true; public Func<int, string?>? Lock;
    public ChoiceRow() { } public ChoiceRow(string label, IReadOnlyList<string> all, int at, Action<int> set) : base(label) { _all = all; _at = Math.Clamp(at, 0, Math.Max(0, all.Count - 1)); _set = set; Hint = "Change"; MinWide = 560; }
    /// <summary>On or off.</summary>
    public static ChoiceRow Toggle(string label, bool on, Action<bool> set) => new(label, ["Off", "On"], on ? 1 : 0, i => set(i == 1));
    public int Index => _at;
    public override bool Step(int d)
    {
        if (_all.Count < 2) { Sound.Ui("error"); return true; } int n = _at + d; if (n < 0 || n >= _all.Count) { if (!Wrap && _all.Count > 2) { Sound.Ui("error"); return true; } n = (n + _all.Count) % _all.Count; }
        if (Locked != null || Lock?.Invoke(n) is not null) { Sound.Ui("error"); Host?.Toast(Locked ?? Lock!(n)!, true); if (Locked != null) return true; for (int k = 0; k < _all.Count && Lock!(n) != null; k++) n = (n + d + _all.Count) % _all.Count; if (n == _at) return true; }
        _at = n; Sound.Ui("move"); _set?.Invoke(n); QueueRedraw(); return true;
    }
    public override void Click() => Step(1);
    protected override void ClickAt(Vector2 p) => Step(p.X > Size.X * .5f && p.X < Size.X - ValueWide() + 40 ? -1 : 1);
    float ValueWide() { int px = Ui.Px(Ui.Body - 2); float w = 0; foreach (var s in _all) w = Math.Max(w, Ui.Width(Ui.Text, s, px)); return Math.Min(w, Size.X * .62f) + px * 2.4f; }
    public override void _Draw()
    {
        Base(); if (_all.Count == 0) return; int px = Ui.Px(Ui.Body - 2); float w = ValueWide(), x = Size.X - 12 - w, y = Size.Y * .5f, a = px * .30f; var c = Lit01 > .5f ? Ui.White : Ui.Bone; Ui.WriteMid(this, Ui.Text, _all[_at], new(x + w * .5f, y), px, c, 0);
        if (_all.Count > 1) { var k = c with { A = .35f + .65f * Lit01 }; Ui.Tri(this, new(x + 4, y), new(x + 4 + a * 1.5f, y - a), new(x + 4 + a * 1.5f, y + a), k); Ui.Tri(this, new(x + w - 4, y), new(x + w - 4 - a * 1.5f, y + a), new(x + w - 4 - a * 1.5f, y - a), k); }
    }
}

/// <summary>A value on ten slanted pips.</summary>
public partial class SliderRow : PanelRow
{
    float _v; readonly float _lo, _hi, _step; readonly Action<float>? _set; readonly Func<float, string>? _show;
    public SliderRow() { } public SliderRow(string label, float v, float lo, float hi, float step, Func<float, string> show, Action<float> set) : base(label) { _v = v; _lo = lo; _hi = hi; _step = step; _show = show; _set = set; Hint = null; MinWide = 560; }
    public override void Click() { }
    void Put(float v) { v = Math.Clamp(MathF.Round(v / _step) * _step, _lo, _hi); if (Math.Abs(v - _v) < 1e-4f) return; _v = v; Sound.Ui("move"); _set?.Invoke(v); QueueRedraw(); }
    public override bool Step(int d) { float was = _v; Put(_v + d * _step); if (was == _v) Sound.Ui("error"); return true; }
    (float x, float w) Bar() { float w = Math.Min(330, Size.X * .36f); return (Size.X - 16 - Ui.Px(Ui.Body) * 2.4f - w, w); }
    protected override void ClickAt(Vector2 p) { var (x, w) = Bar(); if (p.X > x - 20 && p.X < x + w + 20) Put(_lo + (_hi - _lo) * Mathf.Clamp((p.X - x) / w, 0, 1)); }
    public override void _GuiInput(InputEvent e) { base._GuiInput(e); if (e is InputEventMouseMotion m && (m.ButtonMask & MouseButtonMask.Left) != 0 && On) ClickAt(m.Position); }
    public override void _Draw()
    {
        Base(); int px = Ui.Px(Ui.Body - 2); var (x, w) = Bar(); float h = px * .55f; Ui.Pips(this, new(x, Size.Y * .5f - h * .5f), 10, (_v - _lo) / (_hi - _lo) * 10, w / 10, h, Lit01 > .5f ? Ui.White : Ui.Bone);
        string s = _show!(_v); Ui.Write(this, Ui.Text, s, new(Size.X - 16 - Ui.Width(Ui.Text, s, px), Size.Y * .5f + px * .35f), px, Lit01 > .5f ? Ui.White : Ui.Bone, 0);
    }
}

/// <summary>Row of page tabs, moved with the two page buttons. Not part of the normal focus path, but each tab can be clicked.</summary>
public partial class TabBar9 : Control
{
    readonly string[] _all = []; int _at; readonly Action<int>? _set; readonly List<Rect2> _hit = [];
    public TabBar9() { } public TabBar9(string[] all, int at, Action<int> set) { _all = all; _at = at; _set = set; MouseFilter = MouseFilterEnum.Stop; }
    public override Vector2 _GetMinimumSize() { int px = Ui.Px(Ui.Body); float w = 0; foreach (var s in _all) w += Ui.Width(Ui.Text, s, px) + px * 1.2f + 6; return new(w + px * 4, px * 1.7f); }
    public bool Turn(int d) { int n = (_at + d + _all.Length) % _all.Length; Sound.Ui("move"); _set?.Invoke(n); return true; }
    public override void _Process(double delta) { if (_ver != PlayerInput.Version) { _ver = PlayerInput.Version; QueueRedraw(); } } int _ver = -1;
    public override void _GuiInput(InputEvent e) { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } b) for (int i = 0; i < _hit.Count; i++) if (_hit[i].HasPoint(b.Position) && i != _at) { Sound.Ui("move"); _set?.Invoke(i); return; } }
    public override void _Draw()
    {
        _hit.Clear(); int px = Ui.Px(Ui.Body), g = Ui.Px(Ui.Small - 2); float x = Chip(0, Act.PageLeft, g) + 14, h = Size.Y;
        for (int i = 0; i < _all.Length; i++) { float w = Ui.Width(Ui.Text, _all[i], px) + px * 1.2f; var r = new Rect2(x, 0, w, h); if (i == _at) DrawRect(r, Ui.Bone); else DrawRect(r, new(Ui.Ink, .82f)); Ui.WriteMid(this, Ui.Text, _all[i], r.GetCenter(), px, i == _at ? Ui.Ink : Ui.Bone, 0); _hit.Add(r); x += w + 6; }
        Chip(x + 8, Act.PageRight, g);
    }
    float Chip(float x, Act a, int px) { string s = PlayerInput.Glyph(0, a); float w = Math.Max(px * 1.5f, Ui.Width(Ui.TextBold, s, px) + px * .7f), h = px * 1.5f; var r = new Rect2(x, (Size.Y - h) * .5f, w, h); DrawRect(r, new(Ui.Ink, .9f)); DrawRect(r, new(Ui.Bone, .7f), false, 2); Ui.WriteMid(this, Ui.TextBold, s, r.GetCenter(), px, Ui.Bone, 0); return x + w; }
}
