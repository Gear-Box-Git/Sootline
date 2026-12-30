using Godot;
namespace Sootline.Game;

public enum TagStyle : byte { Bone, Red, Dark, Ally }
public enum UiIcon : byte { Slug, Hound, Slam, Shield, Turbo, Hull, Bolt, Alert, Up, Down, UTurn, Gate }

/// <summary>
/// The look of every panel, label and number in the game. Colours, fonts and sizes come from here only.
/// Sizes are in canvas units of a 1080-high screen. Text goes through <see cref="Px"/> so Settings.TextScale works everywhere.
/// Painter methods draw into any CanvasItem from its _Draw. The controls at the end of this file are for menus.
/// </summary>
public static class Ui
{
    // ---------------------------------------------------------------- colour
    public static readonly Color Bone = new("e6decb"), Ink = new("1c1a18"), Amber = new("e0a33a"), Lamp = new("ffc68c"), Ash = new("a39a88"), Violet = new("cdd6ff"), White = new("fffaf0");
    /// <summary>Attack, danger, turbo. Moves toward vermilion in colour-safe mode, where it separates best from Ally.</summary>
    public static Color Red => Settings.ColourSafe ? new("e2570f") : new("d13f24");
    /// <summary>Red bright enough for small figures on a dark panel.</summary>
    public static Color RedText => Settings.ColourSafe ? new("ff8a3c") : new("ff6a47");
    /// <summary>Help, friends, good news. Turns blue in colour-safe mode.</summary>
    public static Color Ally => Settings.ColourSafe ? new("7cbcf0") : new("9fc79a");
    public static readonly Color PanelColor = new(.11f, .102f, .094f, .93f), Track = new(.07f, .063f, .055f, .74f), Rule = new(.9f, .87f, .8f, .16f);
    static readonly Color[] PlayerColours = [new("d13f24"), new("5f8a3a"), new("d9cfbb"), new("4a86b8"), new("e0a33a"), new("8f6bb0"), new("3fa39a"), new("d98aa0")];
    static readonly string[] PlayerNames = ["Player 1", "Player 2", "Player 3", "Player 4", "Player 5", "Player 6", "Player 7", "Player 8"];
    public static Color PlayerColour(int player) => PlayerColours[Math.Clamp(player, 0, 7)];
    public static string PlayerName(int player) => PlayerNames[Math.Clamp(player, 0, 7)];
    /// <summary>Readable text colour on a fill.</summary>
    public static Color On(Color fill) => fill.Luminance > .58f ? Ink : White;

    // ---------------------------------------------------------------- type
    /// <summary>Stencil display face: numbers, names, headings. Cap height is .8 of the size.</summary>
    public static readonly Font Stencil = new FontVariation { BaseFont = Load("BigShouldersStencil"), VariationOpentype = new() { [Tag4("wght")] = 800, [Tag4("opsz")] = 72 } };
    /// <summary>Body face, semi-bold. Cap height is .7 of the size.</summary>
    public static readonly Font Text = Load("BarlowCondensed-SemiBold"), TextMedium = Load("BarlowCondensed-Medium"), TextBold = Load("BarlowCondensed-Bold");
    static int Tag4(string s) => s[0] << 24 | s[1] << 16 | s[2] << 8 | s[3];
    static FontFile Load(string n) => GD.Load<FontFile>($"res://assets/fonts/{n}.ttf");
    /// <summary>Standard text sizes before scaling.</summary>
    public const int Small = 28, Body = 36, Large = 44, Heading = 60, Title = 104;
    /// <summary>Applies the player's text size setting.</summary>
    public static int Px(float size) => Mathf.RoundToInt(size * Settings.TextScale);
    /// <summary>For figures that are already huge: takes 40 % of the setting.</summary>
    public static int PxBig(float size) => Mathf.RoundToInt(size * (1 + (Settings.TextScale - 1) * .4f));
    public static float Cap(Font f, int size) => size * (f == Stencil ? .8f : .7f);

    static readonly Dictionary<(string, int, bool), float> Widths = [];
    /// <summary>Cached line width.</summary>
    public static float Width(Font f, string s, int size)
    {
        var k = (s, size, f == Stencil);
        if (Widths.TryGetValue(k, out float w)) return w;
        if (Widths.Count > 600) Widths.Clear();
        return Widths[k] = f.GetStringSize(s, HorizontalAlignment.Left, -1, size).X;
    }

    // ---------------------------------------------------------------- painters
    static readonly Vector2[] Q = new Vector2[4], T = new Vector2[3];
    /// <summary>One line of text. at is the left end of the baseline. shadow 0..1 sets the soft drop shadow that keeps text readable over sky.</summary>
    public static void Write(CanvasItem ci, Font f, string s, Vector2 at, int size, Color c, float shadow = 1)
    {
        if (shadow > 0) Halo(ci, f, s, at, size, shadow * c.A);
        ci.DrawString(f, at, s, HorizontalAlignment.Left, -1, size, c);
    }
    static void Halo(CanvasItem ci, Font f, string s, Vector2 at, int size, float a)
    {
        // Stacked faint outlines read as a blurred shadow and cost no texture.
        var o = at + new Vector2(0, 1.5f + size * .02f); float u = Mathf.Max(1.4f, size * .032f);
        for (int i = 5; i >= 1; i--) ci.DrawStringOutline(f, o, s, HorizontalAlignment.Left, -1, size, Mathf.RoundToInt(u * i * 1.7f), new Color(.05f, .04f, .03f, (i > 3 ? .08f : i > 1 ? .2f : .72f) * a));
    }
    /// <summary>Text whose centre is at x and whose capitals are centred on y.</summary>
    public static void WriteMid(CanvasItem ci, Font f, string s, Vector2 mid, int size, Color c, float shadow = 1)
        => Write(ci, f, s, new(mid.X - Width(f, s, size) * .5f, mid.Y + Cap(f, size) * .5f), size, c, shadow);

    static readonly string[] Chars = [.. Enumerable.Range(0, 128).Select(i => ((char)i).ToString())];
    /// <summary>
    /// Figures in fixed digit cells, so running numbers never jitter. Takes a span, so counters need no strings.
    /// anchor is the baseline point: left end when align is 0, centre at .5, right end at 1. Returns the width.
    /// </summary>
    public static float Figures(CanvasItem ci, Font f, ReadOnlySpan<char> s, Vector2 anchor, float align, int size, Color c, float shadow = 1)
    {
        float cell = Width(f, "0", size), w = 0;
        foreach (char ch in s) w += Advance(f, ch, size, cell);
        float x0 = anchor.X - w * align;
        for (int pass = shadow > 0 ? 0 : 1; pass < 2; pass++)
        {
            float x = x0;
            foreach (char ch in s)
            {
                string g = Chars[ch & 127]; float a = Advance(f, ch, size, cell); var at = new Vector2(x + (a - Width(f, g, size)) * .5f, anchor.Y);
                if (pass == 0) Halo(ci, f, g, at, size, shadow * c.A); else ci.DrawString(f, at, g, HorizontalAlignment.Left, -1, size, c);
                x += a;
            }
        }
        return w;
    }
    static float Advance(Font f, char ch, int size, float cell) => char.IsAsciiDigit(ch) ? cell : Width(f, Chars[ch & 127], size);
    /// <summary>Writes m:ss.t into buf. decimals is 1 or 2. Truncates, as stopwatches do.</summary>
    public static ReadOnlySpan<char> Clock(Span<char> buf, float t, int decimals = 1)
    {
        int unit = decimals == 1 ? 10 : 100; int v = (int)(MathF.Max(0, t) * unit + .001f), sec = v / unit % 60, n = 0;
        (v / unit / 60).TryFormat(buf, out n); buf[n++] = ':'; buf[n++] = (char)('0' + sec / 10); buf[n++] = (char)('0' + sec % 10); buf[n++] = '.';
        if (decimals == 2) buf[n++] = (char)('0' + v / 10 % 10); buf[n++] = (char)('0' + v % 10);
        return buf[..n];
    }
    public static string Clock(float t, int decimals = 2) { if (!float.IsFinite(t)) return "No time"; Span<char> b = stackalloc char[16]; return new(Clock(b, t, decimals)); }
    static readonly string[] Ordinals = ["", "1st", "2nd", "3rd", "4th", "5th", "6th", "7th", "8th"];
    public static string Ordinal(int place) => Ordinals[Math.Clamp(place, 0, 8)];

    /// <summary>Slanted pip. slant is how far the top edge leans right.</summary>
    public static void Slant(CanvasItem ci, float x, float y, float w, float h, float slant, Color c)
    {
        Q[0] = new(x + slant, y); Q[1] = new(x + slant + w, y); Q[2] = new(x + w, y + h); Q[3] = new(x, y + h);
        ci.DrawColoredPolygon(Q, c);
    }
    public static void Tri(CanvasItem ci, Vector2 a, Vector2 b, Vector2 c, Color col)
    {
        if (Mathf.Abs((b - a).Cross(c - a)) < .5f) return;
        T[0] = a; T[1] = b; T[2] = c; ci.DrawColoredPolygon(T, col);
    }
    /// <summary>
    /// Row of slanted pips. fill is in pips and may be fractional; the last pip fades in quarters.
    /// marked puts a dark notch in lit pips, so two bars differ by shape as well as colour.
    /// </summary>
    public static void Pips(CanvasItem ci, Vector2 at, int count, float fill, float pitch, float h, Color lit, bool marked = false, float alpha = 1)
    {
        float w = pitch * .84f, sl = h * .32f;
        // One dark bed under the whole row keeps lit pips visible against bright sky.
        Slant(ci, at.X - 3, at.Y - 3, pitch * count - pitch * .16f + 5, h + 6, sl, new Color(.05f, .04f, .03f, .3f * alpha));
        for (int i = 0; i < count; i++)
        {
            float x = at.X + i * pitch, v = Mathf.Clamp(fill - i, 0, 1);
            Slant(ci, x, at.Y, w, h, sl, Track with { A = Track.A * alpha });
            if (v <= .02f) continue;
            Slant(ci, x, at.Y, w, h, sl, lit with { A = alpha * (v >= .98f ? 1 : .2f + .55f * v) });
            if (marked) Slant(ci, x + w * .38f, at.Y + h * .3f, w * .24f, h * .4f, sl * .4f, Ink with { A = .6f * alpha });
        }
    }
    /// <summary>Flat plate with a faint drop shadow.</summary>
    public static void Plate(CanvasItem ci, Rect2 r, Color fill)
    {
        ci.DrawRect(new Rect2(r.Position + new Vector2(0, 3), r.Size), new Color(0, 0, 0, .28f * fill.A));
        ci.DrawRect(r, fill);
    }
    public static (Color fill, Color text) Style(TagStyle s) => s switch { TagStyle.Red => (Red, White), TagStyle.Dark => (PanelColor, Bone), TagStyle.Ally => (Ally, Ink), _ => (Bone, Ink) };
    public static Vector2 TagSize(string s, int size) => new(Width(Text, s, size) + size * 1.1f, size * 1.58f);
    /// <summary>A label tag centred on mid. Returns the plate, so callers can hang a leader line on it.</summary>
    public static Rect2 Tag(CanvasItem ci, string s, Vector2 mid, int size, Color fill, Color text, float alpha = 1)
    {
        var sz = TagSize(s, size); var r = new Rect2((mid - sz * .5f).Round(), sz);
        Plate(ci, r, fill with { A = fill.A * alpha }); WriteMid(ci, Text, s, r.GetCenter(), size, text with { A = alpha }, 0);
        return r;
    }
    public static Rect2 Tag(CanvasItem ci, string s, Vector2 mid, int size, TagStyle style, float alpha = 1) { var (f, t) = Style(style); return Tag(ci, s, mid, size, f, t, alpha); }
    /// <summary>Leader line from the nearest edge of a tag to a point, ending in a dot.</summary>
    public static void Leader(CanvasItem ci, Rect2 tag, Vector2 to, Color c, float w = 4)
    {
        var from = to.Clamp(tag.Position + new Vector2(8, 1), tag.End - new Vector2(8, 1));
        if (from.DistanceSquaredTo(to) > 9) ci.DrawLine(from, to, c, w, true);
        ci.DrawCircle(to, w * 2.1f, c, true, -1, true);
    }

    /// <summary>
    /// Coloured edge of a card. Hostile edges are toothed like a saw, friendly ones are smooth, so nobody needs to see red from green.
    /// </summary>
    public static void Edge(CanvasItem ci, Rect2 r, bool hostile, float alpha = 1)
    {
        var c = (hostile ? Red : Ally) with { A = alpha };
        ci.DrawRect(r, c); if (!hostile) return;
        int n = Math.Max(2, (int)(r.Size.Y / (r.Size.X * 1.7f))); float h = r.Size.Y / n, d = r.Size.X * (Settings.ColourSafe ? 1.2f : .7f);
        for (int i = 0; i < n; i++) { float y = r.Position.Y + i * h; Tri(ci, new(r.End.X - .5f, y), new(r.End.X + d, y + h * .5f), new(r.End.X - .5f, y + h), c); }
    }

    /// <summary>Draws an icon in a box of the given height, centred on mid. All are single-colour shapes.</summary>
    public static void Icon(CanvasItem ci, UiIcon icon, Vector2 mid, float h, Color c)
    {
        float r = h * .5f; Vector2 P(float x, float y) => mid + new Vector2(x, y) * r;
        void Quad(Vector2 a, Vector2 b, Vector2 d, Vector2 e) { Q[0] = a; Q[1] = b; Q[2] = d; Q[3] = e; ci.DrawColoredPolygon(Q, c); }
        switch (icon)
        {
            case UiIcon.Slug: // Blunt, heavy, one band: goes straight.
                ci.DrawArc(P(.42f, 0), r * .22f, -Mathf.Pi / 2, Mathf.Pi / 2, 16, c, r * .46f, true);
                Quad(P(-.5f, -.45f), P(.44f, -.45f), P(.44f, .45f), P(-.5f, .45f)); Quad(P(-.95f, -.45f), P(-.68f, -.45f), P(-.68f, .45f), P(-.95f, .45f)); break;
            case UiIcon.Hound: // Dart with swept fins and a seeker ring: follows.
                Tri(ci, P(1.05f, 0), P(.1f, -.3f), P(.1f, .3f), c); Quad(P(-.75f, -.17f), P(.12f, -.17f), P(.12f, .17f), P(-.75f, .17f));
                Quad(P(-.3f, -.1f), P(-.72f, -.1f), P(-1.05f, -.85f), P(-.8f, -.85f)); Quad(P(-.3f, .1f), P(-.72f, .1f), P(-1.05f, .85f), P(-.8f, .85f));
                ci.DrawArc(P(.25f, 0), r * .82f, -.62f, .62f, 12, c, r * .14f, true); break;
            case UiIcon.Slam: // A post with a push to each side.
                Quad(P(-.12f, -.9f), P(.12f, -.9f), P(.12f, .9f), P(-.12f, .9f));
                Tri(ci, P(1.05f, 0), P(.4f, -.62f), P(.4f, .62f), c); Tri(ci, P(-1.05f, 0), P(-.4f, .62f), P(-.4f, -.62f), c); break;
            case UiIcon.Shield:
                Quad(P(-.75f, -.8f), P(.75f, -.8f), P(.75f, .1f), P(-.75f, .1f)); Quad(P(-.75f, .1f), P(.75f, .1f), P(.05f, .95f), P(-.05f, .95f)); break;
            case UiIcon.Turbo: // Double chevron.
                for (int i = 0; i < 2; i++) { float o = i * .85f - .95f; Quad(P(o, -.8f), P(o + .45f, -.8f), P(o + 1.05f, 0), P(o + .6f, 0)); Quad(P(o + .6f, 0), P(o + 1.05f, 0), P(o + .45f, .8f), P(o, .8f)); }
                break;
            case UiIcon.Hull: // Riveted plate.
                Quad(P(-.55f, -.8f), P(.95f, -.8f), P(.55f, .8f), P(-.95f, .8f)); break;
            case UiIcon.Bolt: Tri(ci, P(.35f, -1), P(-.55f, .15f), P(.1f, .15f), c); Tri(ci, P(-.35f, 1), P(.55f, -.15f), P(-.1f, -.15f), c); break;
            case UiIcon.Alert: // Triangle with a cut-out mark.
                Tri(ci, P(0, -.95f), P(1.05f, .85f), P(-1.05f, .85f), c); ci.DrawRect(new Rect2(P(-.11f, -.35f), new Vector2(.22f, .62f) * r), On(c)); ci.DrawRect(new Rect2(P(-.11f, .42f), new Vector2(.22f, .22f) * r), On(c)); break;
            case UiIcon.Up: Tri(ci, P(0, -.8f), P(.85f, .6f), P(-.85f, .6f), c); break;
            case UiIcon.Down: Tri(ci, P(0, .8f), P(-.85f, -.6f), P(.85f, -.6f), c); break;
            case UiIcon.UTurn: ci.DrawArc(P(0, -.1f), r * .5f, Mathf.Pi, Mathf.Tau, 20, c, r * .3f, true); Quad(P(.35f, -.1f), P(.65f, -.1f), P(.65f, .9f), P(.35f, .9f)); Tri(ci, P(-.5f, .9f), P(-1.05f, .05f), P(.05f, .05f), c); break;
            case UiIcon.Gate: Quad(P(-1, -.9f), P(-.72f, -.9f), P(-.72f, .9f), P(-1, .9f)); Quad(P(.72f, -.9f), P(1, -.9f), P(1, .9f), P(.72f, .9f)); Tri(ci, P(0, -.55f), P(.42f, .4f), P(-.42f, .4f), c); break;
        }
    }

    // ---------------------------------------------------------------- menu theme
    static Theme? _theme; static float _themeScale; static bool _themeSafe;
    /// <summary>Theme for menu screens: set it once on the screen's root Control. Rebuilt when text size or colour-safe mode changes.</summary>
    public static Theme Theme { get { if (_theme == null || _themeScale != Settings.TextScale || _themeSafe != Settings.ColourSafe) _theme = Build(); return _theme; } }
    static StyleBoxFlat Box(Color c, float x, float y, Color? edge = null, int left = 0)
    {
        var b = new StyleBoxFlat { BgColor = c, ContentMarginLeft = x, ContentMarginRight = x, ContentMarginTop = y, ContentMarginBottom = y };
        if (edge is { } e) { b.BorderColor = e; b.BorderWidthLeft = left; }
        return b;
    }
    static Theme Build()
    {
        _themeScale = Settings.TextScale; _themeSafe = Settings.ColourSafe;
        var t = new Theme { DefaultFont = Text, DefaultFontSize = Px(Body) };
        t.SetColor("font_color", "Label", Bone); t.SetColor("font_shadow_color", "Label", new Color(0, 0, 0, .45f)); t.SetConstant("shadow_offset_x", "Label", 0); t.SetConstant("shadow_offset_y", "Label", 2);
        // Bone plates. The focused one turns red and grows a lamp-yellow edge, so focus is not colour alone.
        foreach (var k in (string[])["Button", "OptionButton", "MenuButton"])
        {
            t.SetStylebox("normal", k, Box(Bone, 24, 12)); t.SetStylebox("hover", k, Box(White, 24, 12)); t.SetStylebox("disabled", k, Box(new(Ink, .7f), 24, 12));
            t.SetStylebox("pressed", k, Box(Red.Darkened(.2f), 24, 12)); t.SetStylebox("focus", k, Box(Red, 24, 12, Lamp, 8));
            t.SetColor("font_color", k, Ink); t.SetColor("font_hover_color", k, Ink); t.SetColor("font_pressed_color", k, White); t.SetColor("font_focus_color", k, White); t.SetColor("font_hover_pressed_color", k, White); t.SetColor("font_disabled_color", k, Ash);
        }
        t.SetStylebox("panel", "PanelContainer", Box(PanelColor, 28, 22)); t.SetStylebox("panel", "Panel", Box(PanelColor, 28, 22)); t.SetStylebox("panel", "PopupMenu", Box(new(Ink, .98f), 16, 12)); t.SetStylebox("hover", "PopupMenu", Box(Red, 8, 4));
        t.SetColor("font_color", "PopupMenu", Bone); t.SetColor("font_hover_color", "PopupMenu", White);
        foreach (var k in (string[])["HSlider", "ProgressBar"])
        {
            t.SetStylebox(k == "HSlider" ? "slider" : "background", k, Box(new(Ink, .85f), 0, 7)); t.SetStylebox(k == "HSlider" ? "grabber_area" : "fill", k, Box(Bone, 0, 7));
            t.SetStylebox("grabber_area_highlight", k, Box(Red, 0, 7));
        }
        foreach (var k in (string[])["CheckBox", "CheckButton"]) { t.SetStylebox("focus", k, Box(new(Red, .85f), 12, 8, Lamp, 8)); t.SetStylebox("normal", k, Box(new(0, 0, 0, 0), 12, 8)); t.SetStylebox("pressed", k, Box(new(0, 0, 0, 0), 12, 8)); t.SetColor("font_color", k, Bone); t.SetColor("font_pressed_color", k, Bone); t.SetColor("font_focus_color", k, White); }
        t.SetStylebox("separator", "HSeparator", new StyleBoxLine { Color = Rule, Thickness = 2 });
        t.SetConstant("separation", "VBoxContainer", 12); t.SetConstant("separation", "HBoxContainer", 14);
        return t;
    }

    /// <summary>Plain body label in the kit's style.</summary>
    public static Label Label(string s, int size = Body, Color? c = null) => Styled(s, Text, Px(size), c ?? Bone);
    /// <summary>Stencil heading or figure.</summary>
    public static Label Head(string s, int size = Heading, Color? c = null) => Styled(s, Stencil, Px(size), c ?? Bone);
    static Label Styled(string s, Font f, int px, Color c) => new()
    {
        Text = s,
        LabelSettings = new() { Font = f, FontSize = px, FontColor = c, ShadowColor = new(0, 0, 0, .35f), ShadowOffset = new(0, 2 + px * .02f), ShadowSize = Math.Max(3, px / 12) },
    };
}

/// <summary>A label tag as a control: bone for facts, red for threats, dark for notices.</summary>
public partial class UiTag : Control
{
    string _text = ""; Color? _fill; TagStyle _style; int _size = Ui.Body;
    public UiTag() => MouseFilter = MouseFilterEnum.Ignore;
    public UiTag(string text, TagStyle style = TagStyle.Bone, int size = Ui.Body) : this() { _text = text; _style = style; _size = size; Refit(); }
    public string Text { get => _text; set { if (_text == value) return; _text = value; Refit(); } }
    public TagStyle Style { get => _style; set { _style = value; _fill = null; QueueRedraw(); } }
    /// <summary>Overrides the style's fill, for example with a player colour.</summary>
    public Color Fill { get => _fill ?? Ui.Style(_style).fill; set { _fill = value; QueueRedraw(); } }
    void Refit() { CustomMinimumSize = Ui.TagSize(_text, Ui.Px(_size)); QueueRedraw(); }
    public override void _Draw() => Ui.Tag(this, _text, Size * .5f, Ui.Px(_size), Fill, _fill is { } f ? Ui.On(f) : Ui.Style(_style).text);
}

/// <summary>Slanted pip bar. Change marks pips gained (or lost) against Value in red, as on part cards.</summary>
public partial class UiPips : Control
{
    float _value, _change; int _count = 5;
    public UiPips() { CustomMinimumSize = new(230, 18); MouseFilter = MouseFilterEnum.Ignore; }
    public UiPips(int count, float value, float change = 0) : this() { _count = count; _value = value; _change = change; }
    public int Count { get => _count; set { _count = value; QueueRedraw(); } }
    public float Value { get => _value; set { _value = value; QueueRedraw(); } }
    public float Change { get => _change; set { _change = value; QueueRedraw(); } }
    public override void _Draw()
    {
        float pitch = (Size.X - Size.Y * .32f) / _count, lo = Math.Min(_value, _value + _change), hi = Math.Max(_value, _value + _change);
        Ui.Pips(this, Vector2.Zero, _count, hi, pitch, Size.Y, Ui.Red, _change != 0);
        for (int i = 0; i < (int)(lo + .01f); i++) Ui.Slant(this, i * pitch, 0, pitch * .84f, Size.Y, Size.Y * .32f, Ui.Bone);
    }
}

/// <summary>Button in the kit's style. The theme supplies normal, hover, focus and pressed looks.</summary>
public partial class UiButton : Button
{
    public UiButton() { Theme = Ui.Theme; FocusMode = FocusModeEnum.All; }
    public UiButton(string text, Action? pressed = null) : this() { Text = text; if (pressed != null) Pressed += pressed; }
}
