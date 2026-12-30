using System.Numerics;
namespace Sootline.Core;

public enum PadKind : byte { Slug, Hound, Turbo }
/// <summary>A pick-up. Lat is metres right of the centre line.</summary>
public readonly record struct Pad(PadKind Kind, int Route, float S, float Lat);
/// <summary>A grate in the main road that blows burning gas on a clock. Lat is metres right of the centre line, Phase the share of the period it is ahead.</summary>
public readonly record struct Vent(float S, float Lat, float Phase);
/// <summary>Sump gate: pass between Lat-HalfGap and Lat+HalfGap (main route coordinates). Gates at the same S are alternatives: any one of them counts.</summary>
public readonly record struct BuoyGate(float S, float Lat, float HalfGap);
/// <summary>Solid upright cylinder: rig legs, tanker hull sections, pylon feet on the course.</summary>
public readonly record struct Obstacle(Vector3 Pos, float Radius, float Height, string Look);
/// <summary>Named scenery the renderer builds. S/Lat are main-route coordinates; Size is a rough scale in metres.</summary>
public readonly record struct Landmark(string Look, float S, float Lat, float Size, float YawDeg = 0, string Name = "");

public sealed class WaterSpec
{
    /// <summary>World-space centre and edge length of the square wave field.</summary>
    public Vector2 Centre; public float Size = 2048; public float BaseY;
    /// <summary>Multiplier on the natural swell.</summary>
    public float Swell = 1f;
}

/// <summary>One finished, immutable course. Build with CourseBuilder.</summary>
public sealed class Course
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Blurb { get; init; }
    public required Place Place { get; init; }
    public required Route[] Routes { get; init; }
    public Route Main => Routes[0];
    public required int Laps { get; init; }
    public Pad[] Pads { get; init; } = [];
    public Vent[] Vents { get; init; } = [];
    public BuoyGate[] Gates { get; init; } = [];
    public Obstacle[] Obstacles { get; init; } = [];
    public Landmark[] Landmarks { get; init; } = [];
    public WaterSpec? Water { get; init; }
    /// <summary>Seed for scenery so every machine dresses the course the same way.</summary>
    public int SceneSeed { get; init; } = 7;
    public float LapLength => Main.Length;
    /// <summary>Open courses: road left after the finish line for craft to slow down on.</summary>
    public float Runoff { get; init; } = 60;
    /// <summary>True when storm charges fall somewhere on this course.</summary>
    public bool HasStorm { get; init; }

    /// <summary>Grid slot: two staggered columns behind the line. Slot 0 is the front.</summary>
    public (Vector3 pos, Vector3 fwd, float s, float lat) GridSlot(int slot)
    {
        float back = 14f + slot * 9f;
        float s = Main.Closed ? Main.Length - back : 90f - back;
        var f = Main.At(s);
        float lat = (slot % 2 == 0 ? -1 : 1) * MathF.Min(5.5f, f.Half * .45f);
        return (f.Pos + f.Right * lat + f.Up * Tuning.HoverHeight, f.Fwd, s, lat);
    }
}
