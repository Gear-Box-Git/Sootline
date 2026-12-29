using Godot;
using Sootline.Core;
namespace Sootline.Game;
/// <summary>One player's HUD. panes is the number of players on screen, for compact layouts.</summary>
public partial class Hud : Control
{
    readonly RaceView _race; readonly Craft _me; readonly Label _l = new();
    public Hud(RaceView race, Craft me, int panes) { _race = race; _me = me; _ = panes; SetAnchorsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; AddChild(_l); _l.AddThemeFontSizeOverride("font_size", 40); }
    public void On(in RaceEvent e) { }
    public void Present(float dt) => _l.Text = $"{_me.Place}/{_race.Sim.Craft.Length}  Lap {_me.Lap} of {_race.Sim.Laps}  {_me.ForwardSpeed * Tuning.DialKmh:F0} km/h";
}
