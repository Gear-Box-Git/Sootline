using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>Hook for the sea. Called once for courses that have Water samples; null means nothing to add.</summary>
public static class SumpWorld
{
    public static Node3D? Build(RaceSim sim) => null;
}
