using Godot;
using Sootline.Core;
namespace Sootline.Game;
/// <summary>Reads one local player's controls.</summary>
public static class PlayerInput
{
    static bool K(Key k) => Godot.Input.IsPhysicalKeyPressed(k);
    public static CraftInput Read(int player) => player != 0 ? default : new CraftInput
    {
        Steer = (K(Key.Right) || K(Key.D) ? 1 : 0) - (K(Key.Left) || K(Key.A) ? 1 : 0), Accel = K(Key.W) || K(Key.Up) ? 1 : 0, Brake = K(Key.S) || K(Key.Down) ? 1 : 0,
        AirLeft = K(Key.Q) ? 1 : 0, AirRight = K(Key.E) ? 1 : 0, Turbo = K(Key.Shift), Fire = K(Key.Space), Shield = K(Key.F), Slam = K(Key.C), LookBack = K(Key.B),
    };
}
