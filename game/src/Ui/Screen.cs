using Godot;
namespace Sootline.Game;

/// <summary>Headings are large to begin with, so they take only part of the text size setting. Loud is true at the two largest sizes, where pages drop what they can spare.</summary>
public static class Big
{
    public static bool Loud => Settings.TextScale > 1.2f;
    public static Label Head(string s, int size = Ui.Heading, Color? c = null) => Ui.Head(s, Mathf.RoundToInt(Ui.PxBig(size) / Settings.TextScale), c);
}

public enum Shade : byte { None, Left, Sides, Full }

/// <summary>
/// One menu page. Build makes its controls and may run again at any time through Rebuild, for example after a purchase or a change of text size.
/// The host moves the focus, plays sounds, shows the button hints and handles Back.
/// </summary>
public abstract partial class Screen : Control
{
    public ScreenHost H { get; internal set; } = null!;
    public Item? Focus { get; internal set; }
    /// <summary>The fade now running. Coming back to a page that is still leaving must stop the old one, or it would hide the page again.</summary>
    internal Tween? Fade;
    /// <summary>An overlay keeps the page below it visible.</summary>
    public virtual bool Overlay => false;
    public virtual Shade Shade => Shade.Left;
    /// <summary>Label of the Back hint. Null hides Back and turns the button off.</summary>
    public virtual string? BackText => "Back";
    /// <summary>What Accept does to the item in focus.</summary>
    public virtual string? AcceptText => Focus?.Hint;
    /// <summary>More hints, left of Accept.</summary>
    public virtual IEnumerable<(Act act, string text)> Hints => [];
    /// <summary>True for pages where each player steers their own part, such as the join screen.</summary>
    public virtual bool OwnInput => false;
    protected abstract void Build();
    /// <summary>The page has come to the top, for the first time or again.</summary>
    public virtual void Shown(bool again) { }
    public virtual void Tick(float dt) { }
    /// <summary>Back was pressed. The default leaves the page.</summary>
    public virtual void Back() => H.Back();
    public virtual bool Pressed(Act a) => false;
    public virtual void FocusMoved() { }
    public virtual void Closed() { }

    string? _want;
    internal void Make() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; Theme = Ui.Theme; Build(); PickFirst(); }
    /// <summary>Makes the controls again and puts the focus back where it was.</summary>
    public void Rebuild()
    {
        string? key = Focus?.Key; int at = Focus == null ? -1 : Items().IndexOf(Focus); var scroll = Find<ScrollBox>(this).Select(s => s.ScrollVertical).ToList();
        foreach (var c in GetChildren()) { RemoveChild(c); c.QueueFree(); }
        Focus = null; Theme = Ui.Theme; Build(); var l = Items(); var to = l.Find(i => key != null && i.Key == key) ?? (at >= 0 && l.Count > 0 ? l[Math.Min(at, l.Count - 1)] : null); if (to != null) H.SetFocus(to, true); else PickFirst(); int n = 0; foreach (var s in Find<ScrollBox>(this)) if (n < scroll.Count) s.Restore(scroll[n++]);
    }
    /// <summary>Focuses the item with this key as soon as the page is built.</summary>
    public Screen StartAt(string? key) { _want = key; return this; }
    void PickFirst() { var l = Items(); var to = l.Find(i => _want != null && i.Key == _want) ?? l.Find(i => i.First) ?? l.FirstOrDefault(); _want = null; if (to != null) H.SetFocus(to, true); else FocusMoved(); }
    public List<Item> Items() => [.. Find<Item>(this).Where(i => i.IsVisibleInTree() || !IsInsideTree())];
    static IEnumerable<T> Find<T>(Node n) where T : Node { foreach (var c in n.GetChildren()) { if (c is T t) yield return t; foreach (var d in Find<T>(c)) yield return d; } }

    // ---------------------------------------------------------------- layout helpers shared by all pages
    public const float Edge = 44;
    protected static T At<T>(T c, float al, float at, float ar, float ab, float l, float t, float r, float b) where T : Control { c.AnchorLeft = al; c.AnchorTop = at; c.AnchorRight = ar; c.AnchorBottom = ab; c.OffsetLeft = l; c.OffsetTop = t; c.OffsetRight = r; c.OffsetBottom = b; return c; }
    protected static VBoxContainer Col(int gap = 10, params Control?[] kids) { var v = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; v.AddThemeConstantOverride("separation", gap); foreach (var k in kids) if (k != null) v.AddChild(k); return v; }
    protected static HBoxContainer Row(int gap = 14, params Control?[] kids) { var v = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; v.AddThemeConstantOverride("separation", gap); foreach (var k in kids) if (k != null) v.AddChild(k); return v; }
    protected static T Grow<T>(T c, float share = 1) where T : Control { c.SizeFlagsHorizontal = SizeFlags.ExpandFill; c.SizeFlagsStretchRatio = share; return c; }
    protected static T Mid<T>(T c) where T : Control { c.SizeFlagsVertical = SizeFlags.ShrinkCenter; return c; }
    protected static Label Para(string s, int size = Ui.Small, Color? c = null, float width = 0) { var l = Ui.Label(s, size, c); l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.CustomMinimumSize = new(width, 0); l.LabelSettings.LineSpacing = -2; return l; }
    protected static Control Gap(float h) => new() { CustomMinimumSize = new(0, h), MouseFilter = MouseFilterEnum.Ignore };
    protected static PanelContainer Panel(Control inside, float padX = 28, float padY = 22, float alpha = .93f) { var p = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore }; p.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = Ui.PanelColor with { A = alpha }, ContentMarginLeft = padX, ContentMarginRight = padX, ContentMarginTop = padY, ContentMarginBottom = padY }); p.AddChild(inside); return p; }
    /// <summary>Page title in the top left corner, as on the workshop picture, with an optional line under it.</summary>
    protected Control Title(string s, string? under = null)
    {
        var v = Col(2, Big.Head(s, Ui.Title)); if (under != null) { var l = Ui.Label(under, Ui.Small + 4, Ui.Bone); if (Shade == Shade.Full) v.AddChild(l); else { var p = Panel(l, 10, 1, .72f); p.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; v.AddChild(p); } } AddChild(At(v, 0, 0, 0, 0, Edge, 26, Edge + 900, 26)); return v;
    }
    /// <summary>Height left clear for the title and the hint line at the current text size.</summary>
    protected static float Top => 40 + Ui.PxBig(Ui.Title) * 1.12f + Ui.Px(Ui.Small + 4) * 1.3f;
    protected static float Foot => 38 + Ui.Px(Ui.Small) * 1.7f;
}

/// <summary>Scrolls without the engine's bars. A thin mark shows where you are when there is more than fits.</summary>
public partial class ScrollBox : ScrollContainer
{
    float _to = -1; int _hold = -1;
    public ScrollBox(Control inside) { HorizontalScrollMode = ScrollMode.Disabled; VerticalScrollMode = ScrollMode.ShowNever; inside.SizeFlagsHorizontal = SizeFlags.ExpandFill; MouseFilter = MouseFilterEnum.Pass; AddChild(inside); }
    public ScrollBox() { }
    /// <summary>True when some of the text is out of sight.</summary>
    public bool More => IsInsideTree() && GetVScrollBar().MaxValue > Size.Y + 2;
    /// <summary>Turns to the next part, and from the end back to the top. For text with nothing in it to focus.</summary>
    public void Page() { float max = (float)(GetVScrollBar().MaxValue - Size.Y); _to = ScrollVertical >= max - 2 ? 0 : Math.Min(max, ScrollVertical + Size.Y * .8f); Sound.Ui("move"); }
    public override void _Ready() { GetVScrollBar().ValueChanged += _ => QueueRedraw(); Resized += QueueRedraw; }
    public void Ensure(Control c, bool now)
    {
        float y = c.GlobalPosition.Y - GlobalPosition.Y + ScrollVertical, pad = 14, max = (float)(GetVScrollBar().MaxValue - Size.Y); float to = _to < 0 ? ScrollVertical : _to;
        if (y - pad < to) to = y - pad; else if (y + c.Size.Y + pad > to + Size.Y) to = y + c.Size.Y + pad - Size.Y; _to = Mathf.Clamp(to, 0, Math.Max(0, max)); if (now) { ScrollVertical = (int)_to; _to = -1; }
    }
    public void Restore(int y) { _hold = y; }
    public override void _GuiInput(InputEvent e) { if (e is InputEventMouseButton) _to = -1; }
    public override void _Process(double delta)
    {
        if (_hold >= 0) { ScrollVertical = _hold; if (GetVScrollBar().MaxValue > Size.Y || _hold == 0) _hold = -1; }
        if (_to < 0) return; float v = Mathf.Lerp(ScrollVertical, _to, 1 - Mathf.Exp(-18 * (float)delta)); if (Mathf.Abs(v - _to) < 1.5f) { ScrollVertical = (int)_to; _to = -1; } else ScrollVertical = (int)Mathf.Round(v);
    }
    public override void _Draw()
    {
        float all = (float)GetVScrollBar().MaxValue; if (all <= Size.Y + 2) return; float h = Size.Y * Size.Y / all, y = ScrollVertical / all * Size.Y;
        DrawRect(new(Size.X - 5, 0, 4, Size.Y), new(Ui.Bone, .12f)); DrawRect(new(Size.X - 5, y, 4, h), new(Ui.Bone, .7f));
    }
}
