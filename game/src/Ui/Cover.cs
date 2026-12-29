using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>Hides loading. Shows where you are going, the map and one thing worth knowing. Without a course it is a quick dip to black.</summary>
public partial class Cover : CanvasLayer
{
    readonly Control _root = new() { MouseFilter = Control.MouseFilterEnum.Stop, Modulate = new(1, 1, 1, 0), Visible = false }; float _a, _to; Control? _card;
    public Cover() { Layer = 60; ProcessMode = ProcessModeEnum.Always; }
    public override void _Ready() { _root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); AddChild(_root); }
    public bool Closed => _a >= 1; public bool Open => _a <= 0;
    public void Black() { Card(null); _to = 1; }
    public void Lift() => _to = 0;
    void Card(Control? c) { foreach (var k in _root.GetChildren()) { _root.RemoveChild(k); k.QueueFree(); } var b = new ColorRect { Color = new("0d0c0a"), MouseFilter = Control.MouseFilterEnum.Ignore }; b.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); _root.AddChild(b); if (c != null) _root.AddChild(c); }
    public void Show(Course course, string title, string sub, string tip) { Card(new LoadCard(course, title, sub, tip)); _to = 1; }
    public override void _Process(double delta) { if (_a != _to) _a = Mathf.MoveToward(_a, _to, (float)delta * (_to > 0 ? 7 : 3.2f)); _root.Visible = _a > 0; _root.Modulate = new(1, 1, 1, _a); }
}
public partial class LoadCard : Control
{
    readonly Course _c = null!; readonly string _title = "", _sub = "", _tip = ""; float _t; readonly TextParagraph _p = new();
    public LoadCard() { } public LoadCard(Course c, string title, string sub, string tip)
    {
        _c = c; _title = title; _sub = sub; _tip = tip; SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; Theme = Ui.Theme;
        var m = new CourseMap(c.Id, 0, true) { AnchorLeft = .42f, AnchorRight = 1, AnchorTop = 0, AnchorBottom = 1, OffsetLeft = 0, OffsetRight = -60, OffsetTop = 70, OffsetBottom = -120, Modulate = new(1, 1, 1, .55f) }; AddChild(m);
    }
    public override void _Process(double delta) { _t += (float)delta; QueueRedraw(); }
    public override void _Draw()
    {
        int h = Ui.Px(130), b = Ui.Px(Ui.Body); float x = 80, y = Size.Y * .40f; int fit = h; while (Ui.Width(Ui.Stencil, _title, fit) > Size.X * .55f && fit > 60) fit -= 4; Ui.Write(this, Ui.Stencil, _title, new(x, y), fit, Ui.Bone); Ui.Write(this, Ui.Text, _sub, new(x + 4, y + b * 1.6f), b, Ui.Lamp);
        _p.Clear(); _p.AddString(_tip, Ui.Text, b); _p.Width = Size.X * .42f; _p.Draw(GetCanvasItem(), new(x + 4, Size.Y - 210 - _p.GetSize().Y * .5f), Ui.Bone); float p = _t * .9f % 1.4f; for (int i = 0; i < 12; i++) { float d = Mathf.Clamp(p * 12 - i, 0, 1); Ui.Slant(this, x + 4 + i * 22, Size.Y - 96, 17, 14, 5, Ui.Bone.Lerp(Ui.Red, d) with { A = .18f + .82f * d }); }
    }
}
