using Godot;
using Sootline.Core;
namespace Sootline.Game;
/// <summary>Rockets, sparks, lightning, spray. Reacts to race events and never changes the race.</summary>
public partial class FxDirector(RaceView race) : Node3D
{
    readonly RaceView _race = race;
    public void On(in RaceEvent e) { }
    public void Present(float alpha, float dt) { _ = _race; }
}
