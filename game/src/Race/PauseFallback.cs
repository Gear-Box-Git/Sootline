using Godot;
namespace Sootline.Game;

/// <summary>Plain stand-in with the same call as PauseMenu.Open, for as long as the front end is not merged. See RaceHost.OpenPause.</summary>
public partial class PauseFallback : Control
{
    /// <summary>done gets null to carry on, or what to do instead. It is called once and the menu removes itself.</summary>
    public static void Open(Node parent, Action<RaceExit?> done)
    {
        var layer = new CanvasLayer { Layer = 20 }; parent.AddChild(layer); var m = new PauseFallback { _done = done, Theme = Ui.Theme, _layer = layer }; m.SetAnchorsPreset(LayoutPreset.FullRect); layer.AddChild(m);
    }
    Action<RaceExit?>? _done; CanvasLayer _layer = null!;
    public override void _Ready()
    {
        var dim = new ColorRect { Color = new(.05f, .045f, .04f, .6f) }; dim.SetAnchorsPreset(LayoutPreset.FullRect); AddChild(dim);
        var mid = new CenterContainer(); mid.SetAnchorsPreset(LayoutPreset.FullRect); AddChild(mid); var panel = new PanelContainer(); mid.AddChild(panel); var box = new VBoxContainer { CustomMinimumSize = new(460, 0) }; panel.AddChild(box);
        box.AddChild(Ui.Head("Paused")); var go = new UiButton("Carry on", () => End(null)); box.AddChild(go); box.AddChild(new UiButton("Start this race again", () => End(RaceExit.Restart))); box.AddChild(new UiButton("Leave the race", () => End(RaceExit.Quit))); go.GrabFocus();
    }
    int _age;
    public override void _Process(double delta) { if (++_age > 2 && (PlayerInput.Pressed(Act.Pause) || PlayerInput.Pressed(Act.Back))) End(null); }
    void End(RaceExit? e) { if (_done is not { } d) return; _done = null; _layer.QueueFree(); d(e); }
}
