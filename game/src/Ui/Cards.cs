using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>Pilot portraits. A person without a picture gets a plain plate, never an empty hole.</summary>
public static class Faces
{
    static readonly Dictionary<string, Texture2D?> All = [];
    public static Texture2D? Get(string id) { if (All.TryGetValue(id, out var t)) return t; string p = $"res://assets/textures/portraits/{id}.png"; return All[id] = ResourceLoader.Exists(p) ? GD.Load<Texture2D>(p) : null; }
    /// <summary>Head and collar, cut from the middle of the picture to fill any shape.</summary>
    public static void Draw(CanvasItem ci, string id, Rect2 r, float alpha = 1, float zoom = 1.12f)
    {
        if (Get(id) is not { } t) { ci.DrawRect(r, new Color(Pilots.Get(id).Paint) with { A = alpha }); return; }
        var s = t.GetSize(); float k = Math.Min(s.X / r.Size.X, s.Y / r.Size.Y) / zoom; var src = r.Size * k; ci.DrawTextureRectRegion(t, r, new(new Vector2((s.X - src.X) * .5f, (s.Y - src.Y) * .38f), src), new(1, 1, 1, alpha));
    }
    public static string Name(string id) => id == Speech.Marl ? "Marl" : Pilots.Get(id).Name;
}

public partial class Bust : Control
{
    readonly string _id = "seven"; readonly Color? _edge;
    public Bust() { } public Bust(string id, float w, float h = 0, Color? edge = null) { _id = id; _edge = edge; CustomMinimumSize = new(w, h > 0 ? h : w); MouseFilter = MouseFilterEnum.Ignore; }
    public override void _Draw() { Faces.Draw(this, _id, new(default, Size)); if (_edge is { } e) DrawRect(new(0, Size.Y - 8, Size.X, 8), e); }
}

/// <summary>Seen from above: the road drawn from the course data itself, with its other ways round, the start and the direction.</summary>
public partial class CourseMap : Control
{
    Course? _c; Vector2[][] _p = []; Vector2 _for; Vector2 _start, _dir, _off; float _turn, _size = 1; readonly bool _plain;
    public CourseMap() { MouseFilter = MouseFilterEnum.Ignore; } public CourseMap(string id, float h, bool plain = false) : this() { CustomMinimumSize = new(0, h); _plain = plain; Set(id); }
    public void Set(string id) { _c = CourseLibrary.Get(id); _for = default; QueueRedraw(); }
    public static Color Tint(Place p) => p switch { Place.Works => new("9aa57a"), Place.Sump => new("4f9a8c"), Place.Haul => new("e0a33a"), _ => new("d06a3c") };
    void Fit()
    {
        // Try a few turns and keep the one that fills the frame best.
        float pad = Math.Min(Size.X, Size.Y) * .10f + 6; var area = Size - new Vector2(pad, pad) * 2; float best = 0; var raw = _c!.Routes.Select(r => r.Samples.Where((_, i) => i % 3 == 0 || i == r.Samples.Length - 1).Select(s => new Vector2(s.Pos.X, s.Pos.Z)).ToArray()).ToArray();
        for (int k = 0; k < 12; k++)
        {
            float a = k * Mathf.Pi / 12; var t = raw.Select(r => r.Select(p => p.Rotated(a)).ToArray()).ToArray(); var lo = new Vector2(t.Min(r => r.Min(p => p.X)), t.Min(r => r.Min(p => p.Y))); var hi = new Vector2(t.Max(r => r.Max(p => p.X)), t.Max(r => r.Max(p => p.Y))); float s = Math.Min(area.X / (hi.X - lo.X), area.Y / (hi.Y - lo.Y));
            if (s <= best * 1.02f) continue; best = s; var off = _off = Size * .5f - (lo + hi) * .5f * s; _turn = a; _size = s; _p = [.. t.Select(r => r.Select(p => p * s + off).ToArray())];
        }
        var f = _c.Main.At(_c.Main.Closed ? 0 : 90); int at = _c.Main.Closed ? 0 : Math.Min(8, _p[0].Length - 2); _start = _p[0][at]; _dir = (_p[0][at + 1] - _p[0][at]).Normalized(); _for = Size;
    }
    /// <summary>Where a point of the world lies on this map.</summary>
    public Vector2 Put(float x, float z) { if (_c != null && _for != Size && Size.X >= 20 && Size.Y >= 20) Fit(); return new Vector2(x, z).Rotated(_turn) * _size + _off; }
    public override void _Draw()
    {
        if (_c == null || Size.X < 20 || Size.Y < 20) return; if (_for != Size) Fit(); if (!_plain) DrawRect(new(default, Size), new(.05f, .045f, .04f, .75f)); float w = Mathf.Clamp(Size.Y * .026f, 3, 9); var tint = Tint(_c.Place);
        for (int i = 1; i < _p.Length; i++) { DrawPolyline(_p[i], new(0, 0, 0, .8f), w + 3, true); DrawPolyline(_p[i], tint with { A = .55f }, w * .45f, true); }
        var main = _p[0]; if (_c.Main.Closed) main = [.. main, main[0]]; DrawPolyline(main, new(0, 0, 0, .85f), w + 5, true);
        if (_c.Place == Place.Haul) { int n = main.Length; for (int i = 0; i + 1 < n; i++) { var z = _c.Main.Samples[Math.Min(i * 3, _c.Main.Samples.Length - 1)].Zone; DrawLine(main[i], main[i + 1], Tint(z), w, true); } } else DrawPolyline(main, Ui.Bone, w, true);
        foreach (var r in _c.Main.Samples.Select((s, i) => (s, i)).Where(x => x.s.Kind == SurfaceKind.Gap && x.i % 3 == 0)) { int k = Math.Min(r.i / 3, main.Length - 1); DrawCircle(main[k], w * .8f, Ui.Red, true, -1, true); }
        var side = _dir.Orthogonal(); DrawLine(_start - side * w * 2, _start + side * w * 2, Ui.Red, w * .8f, true); var tip = _start + _dir * w * 5; Ui.Tri(this, tip, tip - _dir * w * 2.4f + side * w * 1.5f, tip - _dir * w * 2.4f - side * w * 1.5f, Ui.Red);
    }
}

/// <summary>Everything about one part: name, bars now and after, every effect in figures, and what Marl has to say.</summary>
public partial class PartCard : PanelContainer
{
    public PartCard() { }
    /// <summary>against: the part the change is counted from. Null counts from what is fitted now.</summary>
    public PartCard(Part p, Garage g, string? foot = null, Part? against = null, float width = 560)
    {
        MouseFilter = MouseFilterEnum.Ignore; AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = Ui.PanelColor, ContentMarginLeft = 30, ContentMarginRight = 30, ContentMarginTop = 20, ContentMarginBottom = 24 }); CustomMinimumSize = new(width, 0);
        var v = new VBoxContainer(); v.AddThemeConstantOverride("separation", 0); AddChild(v); var name = Big.Head(p.Name, 50, Ui.Amber); name.AutowrapMode = TextServer.AutowrapMode.WordSmart; v.AddChild(name); v.AddChild(Text("Your craft with this part", Ui.Ash)); var then = g.Preview(p).then; var now = against == null ? g.Preview(p).now : g.Preview(against).then;
        for (int i = 0; i < Bars.Names.Length; i++) v.AddChild(new BarRow(Bars.Names[i], now[i], then[i] - now[i]));
        v.AddChild(new Control { CustomMinimumSize = new(0, 12) }); var e = Text(PartList.Effects(p) + ".", Ui.Bone); v.AddChild(e); v.AddChild(Text(foot ?? p.Flavour, Ui.Ash));
    }
    static Label Text(string s, Color c) { var l = Ui.Label(s, Ui.Small + 2, c); l.AutowrapMode = TextServer.AutowrapMode.WordSmart; return l; }
}
public partial class BarRow : Control
{
    readonly string _n = ""; readonly int _v, _d;
    public BarRow() { } public BarRow(string n, int v, int d) { _n = n; _v = v; _d = d; CustomMinimumSize = new(0, Ui.Px(Ui.Body) * 1.42f); MouseFilter = MouseFilterEnum.Ignore; }
    public override void _Draw()
    {
        int px = Ui.Px(Ui.Body - 2); DrawRect(new(0, 0, Size.X, 2), Ui.Rule); Ui.Write(this, Ui.Text, _n, new(0, Size.Y * .5f + px * .36f), px, Ui.Bone, 0); float w = Math.Min(248, Size.X * .52f), pitch = w / 5, h = 17, x = Size.X - w, y = (Size.Y - h) * .5f; int lo = Math.Min(_v, _v + _d), hi = Math.Max(_v, _v + _d);
        for (int i = 0; i < 5; i++)
        {
            // Gained pips are solid red. Lost ones are a red outline, so a loss never looks like a gain.
            float px0 = x + i * pitch; Ui.Slant(this, px0, y, pitch * .80f, h, h * .4f, new(.04f, .036f, .03f, 1)); if (i < lo) Ui.Slant(this, px0, y, pitch * .80f, h, h * .4f, Ui.Bone); else if (i < hi && _d > 0) Ui.Slant(this, px0, y, pitch * .80f, h, h * .4f, Ui.Red);
            else if (i < hi) { float s = h * .4f, ww = pitch * .80f; DrawPolyline([new(px0 + s, y), new(px0 + s + ww, y), new(px0 + ww, y + h), new(px0, y + h), new(px0 + s, y)], Ui.Red, 3, true); }
        }
    }
}

/// <summary>One line of the grudge board, as on the grid picture: portrait, name, why, and the score.</summary>
public partial class GrudgeCard : Item
{
    readonly string _id = "", _text = ""; readonly int _score, _lines = 2; readonly float _wide, _bust; readonly TextParagraph _p = new();
    public GrudgeCard() { } public GrudgeCard(string id, string text, int score, float wide = 640, float bust = 122, int lines = 2) { _lines = lines; _id = id; _text = text; _score = score; _wide = wide; Key = id; Hint = null; _bust = Math.Max(bust, Ui.Px(Ui.Large) * 1.0f + Ui.Px(Ui.Small) * (lines == 1 ? 1.15f : 2.35f) + 14); }
    public override Vector2 _GetMinimumSize() => new(_wide, _bust);
    public static Color ScoreColour(int s) => s > 0 ? Ui.RedText : s < 0 ? Ui.Ally : Ui.Ash;
    public static string ScoreText(int s) => s > 0 ? $"+{s}" : s < 0 ? $"−{-s}" : "0";
    public override void _Draw()
    {
        var r = new Rect2(default, Size); Ui.Plate(this, r, Ui.PanelColor); if (Lit01 > 0) { DrawRect(new(_bust, 0, Size.X - _bust, Size.Y), Ui.Bone with { A = .10f * Lit01 }); DrawRect(new(Size.X - 8 * Lit01, 0, 8 * Lit01, Size.Y), Ui.Lamp with { A = Lit01 }); }
        Faces.Draw(this, _id, new(0, 0, _bust, Size.Y)); int n = Ui.Px(Ui.Large), t = Ui.Px(Ui.Small), sc = Ui.Px(64); string s = ScoreText(_score); float sw = Math.Max(Ui.Width(Ui.Stencil, s, sc), sc * .8f), x = _bust + 20, w = Size.X - x - sw - 40;
        _p.Clear(); _p.AddString(_text, Ui.Text, t); _p.Width = w; _p.MaxLinesVisible = _lines; _p.TextOverrunBehavior = TextServer.OverrunBehavior.TrimWordEllipsis; int lines = Math.Min(_lines, _p.GetLineCount()); float block = n * .9f + lines * t * 1.12f + 6, y = (Size.Y - block) * .5f;
        Ui.Write(this, Ui.Stencil, Faces.Name(_id), new(x, y + n * .82f), n, Ui.Bone, 0); _p.Draw(GetCanvasItem(), new(x, y + n * .9f + 6), Ui.Bone); Ui.Write(this, Ui.Stencil, s, new(Size.X - 26 - Ui.Width(Ui.Stencil, s, sc), Size.Y * .5f + sc * .4f), sc, ScoreColour(_score), 0);
    }
}

/// <summary>
/// The yard's radio: who speaks, a line of text and a garbled voice. The text stays even when speech subtitles are off in races, because here it carries the story.
/// </summary>
public partial class RadioStrip : Control
{
    string _who = "", _text = ""; bool _hostile; float _t = 99, _life; readonly TextParagraph _p = new(); readonly Queue<(string, string, int)> _next = [];
    /// <summary>Where the strip hangs: its centre line as a share of the width.</summary>
    public float Centre = .5f; public bool Low; public float Lift = 118;
    /// <summary>The page on top now, and the one whose line this is. A page that did not ask for the line must not be covered by it.</summary>
    public Func<Screen?>? Page; Screen? _owner;
    public RadioStrip() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; }
    public bool Busy => _t < _life; public string Speaker => Busy ? _who : "";
    public static float Seconds(string s) => 2.6f + s.Length * .062f;
    /// <summary>mood: below 0 hostile, 0 neutral, above 0 friendly.</summary>
    public void Say(string who, string text, int mood = 0, bool queue = false)
    {
        if (queue && Busy) { _next.Enqueue((who, text, mood)); return; } _owner = Page?.Invoke(); _who = who; _text = text; _hostile = mood < 0; _t = 0; _life = Seconds(text); Sound.Radio(who, mood, Math.Clamp(text.Length * .05f, .9f, 4.5f)); QueueRedraw();
    }
    public void Say(Line? l, int mood = 0, bool queue = false) { if (l != null) Say(l.Speaker, l.Text, mood, queue); }
    /// <summary>Another page has come up. Its reader needs the space, so the line goes. A question on top of the same page changes nothing.</summary>
    public void Turned() { if (Page?.Invoke() is { Overlay: false } p && p != _owner && (Busy || _next.Count > 0)) Hush(); }
    public void Hush() { _next.Clear(); if (!Busy) return; _t = Math.Max(_t, _life - .25f); Sound.RadioStop(); }
    public override void _Process(double delta) { if (_t > _life + .1f) { if (_next.Count > 0) { var (a, b, c) = _next.Dequeue(); Say(a, b, c); } return; } _t += (float)delta; QueueRedraw(); }
    public override void _Draw()
    {
        if (_t >= _life) return; float a = Mathf.Clamp(Math.Min(_t / .14f, (_life - _t) / .25f), 0, 1), slide = (1 - a) * -18; int n = Ui.Px(Ui.Body + 2), t = Ui.Px(Ui.Body - 2); float bust = 118 * (1 + (Settings.TextScale - 1) * .6f), w = Math.Min(Big.Loud && Low ? 960 : 820, Size.X - 100);
        _p.Clear(); _p.AddString("“" + _text + "”", Ui.Text, t); _p.Width = w - bust - 58; _p.LineSpacing = -2; var sz = _p.GetSize(); float h = Math.Max(bust, n * 1.1f + sz.Y + 30), x = Math.Clamp(Size.X * Centre - w * .5f, 30, Size.X - w - 30), y = (Low ? Size.Y - h - Lift : 34) + slide; var r = new Rect2(x, y, w, h);
        Ui.Plate(this, r, Ui.PanelColor with { A = .95f * a }); Faces.Draw(this, _who, new(x, y, bust, h), a); Ui.Edge(this, new(x + bust, y, 7, h), _hostile, a); Ui.Write(this, Ui.Stencil, Faces.Name(_who), new(x + bust + 32, y + 14 + n * .8f), n, Ui.Amber with { A = a }, 0); _p.Draw(GetCanvasItem(), new(x + bust + 32, y + 16 + n * 1.02f), Ui.Bone with { A = a });
    }
}
