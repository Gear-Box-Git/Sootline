using Godot;
namespace Sootline.Game;

/// <summary>
/// Shows a stack of pages and drives them with any device: focus by geometry, repeat, sounds, hints, Back, mouse. Needs nothing else,
/// so the pause menu can use it in the middle of a race.
/// </summary>
public partial class ScreenHost : CanvasLayer
{
    readonly List<Screen> _stack = []; readonly Control _pages = Full(), _over = Full(); HintBar _hints = null!; ShadeView _shade = null!; Toaster _toast = null!;
    public Screen? Top => _stack.Count > 0 ? _stack[^1] : null;
    public int Depth => _stack.Count;
    /// <summary>Pages under the first one that have not been shown yet.</summary>
    internal int Waiting => _stack.Count(s => s.GetParent() == null);
    /// <summary>Pages that have left the stack, or are covered by a full page, and are still to be seen.</summary>
    internal int Ghosts { get { int from = _stack.FindLastIndex(s => !s.Overlay); return _pages.GetChildren().OfType<Screen>().Count(s => s.Visible && !(_stack.IndexOf(s) is var i && i >= from && i >= 0)); } }
    /// <summary>While true no page gets input. Used during fades and races.</summary>
    public bool Frozen;
    /// <summary>Which player steers. -1 is anyone.</summary>
    public int Player = -1;
    public event Action? Changed;
    static Control Full() { var c = new Control { MouseFilter = Control.MouseFilterEnum.Ignore }; c.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); return c; }
    public ScreenHost() { Layer = 20; ProcessMode = ProcessModeEnum.Always; }
    public override void _Ready() { AddChild(_shade = new ShadeView()); AddChild(_pages); AddChild(_over); _over.AddChild(_hints = new HintBar(this)); _over.AddChild(_toast = new Toaster()); }

    public override void _ExitTree() { foreach (var s in _stack) if (s.GetParent() == null) s.QueueFree(); _stack.Clear(); }

    // ---------------------------------------------------------------- the stack
    public void Go(Screen s)
    {
        if (Top is { } t && !s.Overlay) Leave(t, false); s.H = this; _stack.Add(s); Enter(s, 1); s.Shown(false); Refresh();
    }
    /// <summary>Puts a page in place of the top one.</summary>
    public void Swap(Screen s) { if (Top is { } t) { _stack.RemoveAt(_stack.Count - 1); Leave(t, true); } if (Top is { Visible: true } u && !s.Overlay) Leave(u, false); s.H = this; _stack.Add(s); Enter(s, 1); s.Shown(false); Refresh(); }
    /// <summary>Clears everything and starts again from this page.</summary>
    public void Reset(params Screen[] pages) { while (_stack.Count > 0) { Leave(_stack[^1], true); _stack.RemoveAt(_stack.Count - 1); } foreach (var s in pages) { s.H = this; _stack.Add(s); } Enter(_stack[^1], 1); _stack[^1].Shown(false); Refresh(); }
    public void Back(bool sound = true)
    {
        if (_stack.Count <= 1) return; if (sound) Sound.Ui("back"); Close();
    }
    /// <summary>Leaves the top page without a sound, even if it is the last.</summary>
    public void Close()
    {
        if (_stack.Count == 0) return; var t = _stack[^1]; _stack.RemoveAt(_stack.Count - 1); Leave(t, true); if (Top is { } u) { if (!t.Overlay || !u.Visible || u.GetParent() == null) { Enter(u, -1); } u.Shown(true); } Refresh();
    }
    void Enter(Screen s, int from)
    {
        s.Visible = true; if (s.GetParent() == null) _pages.AddChild(s); if (s.GetChildCount() == 0) s.Make(); else s.Rebuild(); s.Modulate = new(1, 1, 1, 0); s.Position = Vector2.Zero;
        float slide = Settings.ReducedShake || s.Overlay ? 0 : 34 * from; s.OffsetLeft = s.OffsetRight = slide; s.Fade?.Kill(); var t = s.Fade = s.CreateTween().SetParallel().SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic); t.TweenProperty(s, "modulate:a", 1f, .16); t.TweenProperty(s, "offset_left", 0f, .24); t.TweenProperty(s, "offset_right", 0f, .24);
    }
    static void Leave(Screen s, bool gone)
    {
        // A page under the first one may never have been shown.
        if (gone) s.Closed(); if (s.GetParent() == null) { if (gone) s.Free(); return; }
        s.Fade?.Kill(); var t = s.Fade = s.CreateTween(); t.TweenProperty(s, "modulate:a", 0f, .09); t.TweenCallback(Callable.From(() => { if (gone) s.QueueFree(); else s.Visible = false; }));
    }
    internal void Refresh() { _shade.Want = Top?.Shade ?? Shade.None; _hints.QueueRedraw(); Changed?.Invoke(); }
    /// <summary>Hides the pages and hints, for a race or a clean picture.</summary>
    public void Hide(bool on) { _pages.Visible = _over.Visible = _shade.Visible = !on; }
    /// <summary>One line at the bottom of the screen for a few seconds: saved, not enough scrap, a backup was used.</summary>
    public void Toast(string s, bool bad = false) => _toast.Say(s, bad);
    /// <summary>A question with a few answers. The first is the safe one. Back picks it.</summary>
    public void Ask(string title, string text, params (string label, Action? act)[] answers) => Go(new AskScreen(title, text, answers));
    /// <summary>Redraws every page, after text size or colours changed.</summary>
    public void Restyle() { foreach (var s in _stack) if (s.Visible && s.GetParent() != null) s.Rebuild(); _hints.QueueRedraw(); }

    // ---------------------------------------------------------------- input
    bool _mouse = true;
    public override void _Input(InputEvent e)
    {
        if (Frozen || Top is not { } s) return;
        if (e is InputEventMouseMotion m && m.Relative.LengthSquared() > 1 || e is InputEventMouseButton) Pointer(true); else if (e is InputEventKey { Pressed: true } or InputEventJoypadButton { Pressed: true } || e is InputEventJoypadMotion j && Mathf.Abs(j.AxisValue) > .5f) Pointer(false);
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right } && !InputHub.Capturing && s.BackText != null) { s.Back(); GetViewport().SetInputAsHandled(); }
    }
    void Pointer(bool on) { if (_mouse == on) return; _mouse = on; Input.MouseMode = on ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Hidden; }
    int _guard;
    public override void _Process(double delta)
    {
        if (Frozen || Top is not { } s) { _guard = 2; return; }
        s.Tick((float)delta); if (Top != s || Frozen) return; if (InputHub.Capturing) { _guard = 2; return; } if (_guard > 0) { _guard--; return; }
        if (s.OwnInput) return;
        bool P(Act a) => PlayerInput.Pressed(a, Player);
        if (P(Act.MenuUp)) Move(s, Vector2.Up); else if (P(Act.MenuDown)) Move(s, Vector2.Down);
        if (Top != s) return; if (P(Act.MenuLeft)) Move(s, Vector2.Left); else if (P(Act.MenuRight)) Move(s, Vector2.Right);
        if (Top != s) return; foreach (var a in (ReadOnlySpan<Act>)[Act.Extra, Act.PageLeft, Act.PageRight]) if (P(a) && s.Pressed(a)) { _hints.QueueRedraw(); return; }
        if (P(Act.Accept)) { if (!s.Pressed(Act.Accept)) s.Focus?.Click(); } else if (P(Act.Back) && s.BackText != null) s.Back();
    }
    /// <summary>A hint was clicked with the mouse.</summary>
    internal void Click(Act a) { if (Frozen || Top is not { } s) return; if (a == Act.Back) s.Back(); else if (a == Act.Accept) { if (!s.Pressed(a)) s.Focus?.Click(); } else s.Pressed(a); }
    public void SetFocus(Item i, bool quiet = false)
    {
        var s = Of(i); if (s == null || s.Focus == i) return; if (s.Focus is { } o && IsInstanceValid(o)) o.Blur(); s.Focus = i; i.Lit(); if (!quiet) Sound.Ui("move");
        for (Node? n = i.GetParent(); n != null && n != s; n = n.GetParent()) if (n is ScrollBox b) { if (quiet) Callable.From(() => { if (IsInstanceValid(b) && IsInstanceValid(i) && b.IsInsideTree()) b.Ensure(i, true); }).CallDeferred(); else b.Ensure(i, false); }
        s.FocusMoved(); i.OnFocus?.Invoke(); _hints.QueueRedraw();
    }
    static Screen? Of(Node n) { for (Node? p = n; p != null; p = p.GetParent()) if (p is Screen s) return s; return null; }
    internal bool Live(Item i) => !Frozen && Top != null && Of(i) == Top && !InputHub.Capturing && !Top.OwnInput;
    void Move(Screen s, Vector2 d)
    {
        if (s.Focus is not { } f) { if (s.Items().FirstOrDefault() is { } first) SetFocus(first); return; }
        if (d.X != 0 && f.Step((int)d.X)) { _hints.QueueRedraw(); return; }
        if (Next(s, f, d) is { } n) SetFocus(n);
    }
    /// <summary>Nearest item in a direction. Being in line counts for more than being close. At the end of a column it goes round.</summary>
    static Item? Next(Screen s, Item f, Vector2 d)
    {
        var a = f.GetGlobalRect(); Item? best = null, far = null; float bs = 1e9f, fs = 0; bool v = d.Y != 0; var axis = v ? Vector2.Down : Vector2.Right; float sg = v ? d.Y : d.X;
        foreach (var i in s.Items())
        {
            if (i == f) continue; var b = i.GetGlobalRect(); float along = (b.GetCenter() - a.GetCenter()).Dot(axis) * sg, gap = v ? Math.Max(0, Math.Max(b.Position.X - a.End.X, a.Position.X - b.End.X)) : Math.Max(0, Math.Max(b.Position.Y - a.End.Y, a.Position.Y - b.End.Y)), off = Math.Abs(v ? b.GetCenter().X - a.GetCenter().X : b.GetCenter().Y - a.GetCenter().Y);
            float edge = v ? sg > 0 ? b.Position.Y - a.End.Y : a.Position.Y - b.End.Y : sg > 0 ? b.Position.X - a.End.X : a.Position.X - b.End.X;
            if (along > 4 && edge > -Math.Min(v ? a.Size.Y : a.Size.X, v ? b.Size.Y : b.Size.X) * .5f) { float c = Math.Max(0, edge) + gap * (v ? 2.2f : 3f) + off * .12f; if (!v && gap > 60) c += 900; if (c < bs) { bs = c; best = i; } }
            else if (v && along < -4 && gap <= 0 && -along > fs) { fs = -along; far = i; }
        }
        return best ?? far;
    }
}

/// <summary>Darkens the picture behind text. Never a flat wall: the scene stays visible.</summary>
public partial class ShadeView : Control
{
    public Shade Want; readonly float[] _a = new float[4]; readonly TextureRect[] _r = new TextureRect[4];
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; var ink = new Color(.045f, .038f, .032f);
        TextureRect G(Vector2 from, Vector2 to, float[] at, float[] al) { var t = new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = MouseFilterEnum.Ignore, Modulate = new(1, 1, 1, 0), Texture = new GradientTexture2D { Width = 256, Height = 64, FillFrom = from, FillTo = to, Gradient = new Gradient { Offsets = at, Colors = [.. al.Select(x => new Color(ink, x))] } } }; t.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); AddChild(t); return t; }
        _r[0] = G(new(0, 0), new(0, 1), [0, .16f, .80f, 1], [.34f, 0, 0, .42f]); _r[1] = G(new(0, 0), new(1, 0), [0, .36f, .64f], [.86f, .64f, 0]); _r[2] = G(new(0, 0), new(1, 0), [0, .30f, .5f, .70f, 1], [.72f, .30f, .06f, .30f, .72f]); _r[3] = G(new(0, 0), new(0, 1), [0, 1], [.80f, .86f]);
    }
    public override void _Process(double delta)
    {
        for (int i = 0; i < 4; i++) { float w = i == 0 ? 1 : (int)Want == i ? 1 : 0; if (_a[i] == w) continue; _a[i] = Mathf.MoveToward(_a[i], w, (float)delta * 5); _r[i].Modulate = new(1, 1, 1, _a[i]); }
    }
}

/// <summary>Buttons that work now, with the names printed on the device in hand. Each one can be clicked.</summary>
public partial class HintBar : Control
{
    readonly ScreenHost _h; readonly List<(Rect2 r, Act a)> _hit = []; int _ver = -1; string _sig = "";
    public HintBar(ScreenHost h) { _h = h; AnchorLeft = 0; AnchorRight = 1; AnchorTop = AnchorBottom = 1; OffsetTop = -110; MouseFilter = MouseFilterEnum.Pass; }
    public HintBar() { _h = null!; }
    List<(Act, string)> Now() { var l = new List<(Act, string)>(); if (_h.Top is not { } s) return l; l.AddRange(s.Hints); if (s.AcceptText is { } a) l.Add((Act.Accept, a)); if (s.BackText is { } b) l.Add((Act.Back, b)); return l; }
    public override void _Process(double delta) { string sig = string.Join('|', Now()); if (_ver != PlayerInput.Version || sig != _sig) { _ver = PlayerInput.Version; _sig = sig; QueueRedraw(); } }
    public override bool _HasPoint(Vector2 p) { foreach (var (r, _) in _hit) if (r.HasPoint(p)) return true; return false; }
    public override void _GuiInput(InputEvent e) { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } b) foreach (var (r, a) in _hit) if (r.HasPoint(b.Position)) { AcceptEvent(); _h.Click(a); return; } }
    public override void _Draw()
    {
        _hit.Clear(); int px = Ui.Px(Ui.Small); float x = Size.X - Screen.Edge, h = px * 1.5f, y = Size.Y - 30 - h; var l = Now(); l.Reverse();
        foreach (var (a, s) in l)
        {
            float w = Ui.Width(Ui.Text, s, px); string g = PlayerInput.Glyph(Math.Max(0, _h.Player), a); float gw = Math.Max(h, Ui.Width(Ui.TextBold, g, px) + px * .7f), x0 = x - w - 12 - gw; var chip = new Rect2(x0, y, gw, h);
            DrawRect(chip, new(Ui.Ink, .92f)); DrawRect(chip, new(Ui.Bone, .85f), false, 2); Ui.WriteMid(this, Ui.TextBold, g, chip.GetCenter(), px, Ui.Bone, 0); Ui.Write(this, Ui.Text, s, new(x - w, y + h * .5f + px * .35f), px, Ui.Bone); _hit.Add((new(x0 - 6, y - 8, x - x0 + 12, h + 16), a)); x = x0 - 34;
        }
    }
}

public partial class Toaster : Control
{
    string _s = ""; bool _bad; float _t = 99;
    public Toaster() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; }
    public void Say(string s, bool bad) { _s = s; _bad = bad; _t = 0; QueueRedraw(); }
    public override void _Process(double delta) { if (_t > Life) return; _t += (float)delta; QueueRedraw(); }
    float Life => 2.2f + _s.Length * .05f;
    public override void _Draw()
    {
        if (_t > Life) return; float a = Mathf.Clamp(Math.Min(_t / .12f, (Life - _t) / .3f), 0, 1); int px = Ui.Px(Ui.Small + 4); float w = Math.Min(Ui.Width(Ui.Text, _s, px) + 60, Size.X - 80), y = Size.Y - 150 - px; var r = new Rect2((Size.X - w) * .5f, y, w, px * 1.75f);
        Ui.Plate(this, r, Ui.PanelColor with { A = .96f * a }); Ui.Edge(this, new(r.Position, new(9, r.Size.Y)), _bad, a); Ui.WriteMid(this, Ui.Text, _s, r.GetCenter() + new Vector2(4, 0), px, Ui.Bone with { A = a }, 0);
    }
}

/// <summary>A question over the page below.</summary>
public partial class AskScreen(string title, string text, (string label, Action? act)[] answers) : Screen
{
    public override bool Overlay => true; public override Shade Shade => Shade.Full; public override string? BackText => answers[0].label;
    protected override void Build()
    {
        var row = Row(14); foreach (var (l, a) in answers) row.AddChild(new PlateButton(l, () => { H.Close(); a?.Invoke(); }) { Sfx = a == null ? "back" : "confirm" });
        var body = Col(18, Big.Head(title, Ui.Heading + 8), Para(text, Ui.Body, null, 860), Gap(4), row); var p = Panel(body, 44, 36, .97f); p.GrowHorizontal = GrowDirection.Both; p.GrowVertical = GrowDirection.Both; AddChild(At(p, .5f, .5f, .5f, .5f, 0, 0, 0, 0));
    }
    public override void Back() { Sound.Ui("back"); H.Close(); answers[0].act?.Invoke(); }
}
