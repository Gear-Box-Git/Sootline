using Godot;
using Sootline.Core;
namespace Sootline.Game;
/// <summary>Engines, impacts, warnings and adaptive music for one race.</summary>
public partial class AudioDirector(RaceView race) : Node
{
    readonly RaceView _race = race;
    public void On(in RaceEvent e) { }
    public void Present(float dt) { _ = _race; }
}
