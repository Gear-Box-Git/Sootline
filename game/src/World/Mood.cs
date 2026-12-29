using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>
/// The hour and the weather of one course, on top of what its place looks like. All values multiply the place's own look, so 1 is "as the place is".
/// Low, High and Glow colour the air near the ground, overhead and toward the low light. Haze is how thick the air is, Rain how much falls, Cloud how closed the sky is.
/// Key is the strength of the sun, Lit the share of lit windows, Lamp the colour of street lamps, Sign the light in painted signs, Wall the paint of the blocks. Marks are the tall things that stand beside this course more than elsewhere.
/// </summary>
public sealed record Mood(Vector3 Low, Vector3 High, Vector3 Glow, float Haze, float Rain, float Cloud, float Key, float Lit, Vector3 Lamp, Vector3 Sign, Vector3 Wall, params string[] Marks)
{
    /// <summary>Signs from the atlas that hang along this course.</summary>
    public int[] Cells { get; init; } = [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11];
    static Vector3 V(float r, float g, float b) => new(r, g, b); static readonly Vector3 One = Vector3.One;
    static readonly Dictionary<string, Mood> All = new()
    {
        // The Stacks. Flare Row: late amber light, fire on the roofs. Hopper Lane: a pale morning of concrete dust. High Main: night, clear enough to see the whole city lit.
        ["stacks1"] = new(V(1.04f, .97f, .88f), One, V(1.18f, 1, .86f), .95f, .55f, 1, 1.1f, 1, One, One, One, "flarestack", "flarestack", "chimney") { Cells = [0, 1, 2, 5, 6, 9, 27] },
        ["stacks2"] = new(V(1.12f, 1.42f, 1.82f), V(2.3f, 2.8f, 3.4f), V(.40f, .55f, .78f), 1.55f, .30f, .45f, .66f, .36f, V(1, 1.18f, 1.65f), V(.8f, .8f, .8f), V(1.05f, 1.22f, 1.38f), "silo", "silo", "watertower") { Cells = [4, 10, 25, 26, 7, 24] },
        ["stacks3"] = new(V(.46f, .30f, .27f), V(.30f, .36f, .50f), V(.62f, .33f, .24f), .74f, 1.25f, 1.1f, .42f, 1.7f, V(1.05f, .80f, .55f), V(1.7f, 1.6f, 1.5f), V(.80f, .72f, .72f), "crane", "crane", "tower") { Cells = [8, 3, 11, 24, 8] },
        // The Works. Long Acre: the storm by day, wide and green. The Coil: the storm at night, lit by the coils. Spillway: spray and fog off the dam.
        ["works1"] = new(V(1.12f, 1.16f, 1.02f), V(1.1f, 1.1f, 1.1f), V(1.25f, 1.2f, 1), .82f, .9f, 1, 1.1f, .8f, One, One, One, "pylon"),
        ["works2"] = new(V(.40f, .47f, .66f), V(.42f, .50f, .82f), V(.30f, .36f, .62f), .92f, 1.1f, 1.1f, .48f, 1.5f, V(.92f, .98f, 1.3f), V(1.6f, 1.6f, 1.7f), V(.8f, .85f, 1), "coil", "coil", "transformer"),
        ["works3"] = new(V(1.80f, 1.74f, 1.92f), V(3.1f, 2.8f, 2.9f), V(.62f, .66f, .90f), 1.75f, 1.5f, .45f, .74f, 1, V(1.15f, 1, .78f), One, V(1.1f, 1.05f, 1), "coolingtower", "controlhouse"),
        // The Sump. Slick Field: the pale sun of the concept. Dead Fleet: fog, the sun a dim coin. Burnoff: dusk, the horizon on fire.
        ["sump1"] = new(One, One, One, 1, .3f, 1, 1, 1, One, One, One),
        ["sump2"] = new(V(1.22f, 1.28f, 1.42f), V(4.6f, 4.0f, 4.0f), V(.50f, .60f, .74f), 3.0f, .9f, .22f, .5f, 1, One, One, One),
        ["sump3"] = new(V(.66f, .42f, .33f), V(.62f, .55f, .62f), V(1.10f, .55f, .28f), .95f, .15f, 1.2f, .85f, 1, V(1, .8f, .6f), One, One),
    };
    /// <summary>The last race runs from evening through a night storm to first light over the sea. The number is how far along the road each hour stands.</summary>
    static readonly (float at, Mood m)[] Haul =
    [
        (0, new(V(.82f, .62f, .50f), V(.72f, .70f, .78f), V(1.05f, .62f, .40f), .9f, .5f, 1.1f, .8f, 1.35f, One, V(1.3f, 1.3f, 1.3f), V(.95f, .9f, .85f), "flarestack", "crane", "silo")),
        (.30f, new(V(.50f, .38f, .34f), V(.42f, .45f, .55f), V(.55f, .34f, .26f), .85f, 1, 1.1f, .5f, 1.6f, One, V(1.5f, 1.5f, 1.5f), V(.85f, .8f, .8f), "crane")),
        (.45f, new(V(.62f, .70f, .84f), V(.55f, .62f, .85f), V(.40f, .45f, .62f), .85f, 1.4f, 1.1f, .6f, 1.5f, One, V(1.5f, 1.5f, 1.5f), One, "coil", "pylon")),
        (.72f, new(V(.60f, .66f, .74f), V(.60f, .66f, .80f), V(.42f, .44f, .50f), 1, 1, 1.1f, .6f, 1.2f, One, One, One, "pylon")),
        (.82f, new(V(.58f, .62f, .66f), V(.70f, .80f, .92f), V(.50f, .42f, .36f), 1.05f, .5f, 1.1f, .6f, 1, One, One, One)),
        (.90f, new(V(.80f, .74f, .66f), V(.95f, 1, 1.05f), V(1.0f, .78f, .52f), .85f, .1f, 1, .9f, 1, One, One, One)),
        (.965f, new(V(1.10f, .95f, .76f), V(1.3f, 1.2f, 1.12f), V(1.45f, 1.05f, .68f), .62f, 0, .8f, 1.15f, 1, One, One, One)),
        (1, new(V(1.20f, 1.0f, .78f), V(1.4f, 1.25f, 1.12f), V(1.55f, 1.10f, .68f), .55f, 0, .75f, 1.2f, 1, One, One, One)),
    ];
    static readonly Mood Plain = new(One, One, One, 1, .7f, 1, 1, 1, One, One, One);

    /// <summary>share is how far along the course the viewer is, 0 to 1. Only the last race changes on the way.</summary>
    public static Mood Of(Course c, float share = 0)
    {
        if (c.Place != Place.Haul) return All.GetValueOrDefault(c.Id, Plain);
        int i = 0; while (i < Haul.Length - 2 && share > Haul[i + 1].at) i++; float k = MathX.Clamp01((share - Haul[i].at) / (Haul[i + 1].at - Haul[i].at)); return Mix(Haul[i].m, Haul[i + 1].m, k);
    }
    public static bool Changes(Course c) => c.Place == Place.Haul;
    static Mood Mix(Mood a, Mood b, float k)
    {
        float F(float x, float y) => x + (y - x) * k;
        return new(a.Low.Lerp(b.Low, k), a.High.Lerp(b.High, k), a.Glow.Lerp(b.Glow, k), F(a.Haze, b.Haze), F(a.Rain, b.Rain), F(a.Cloud, b.Cloud), F(a.Key, b.Key), F(a.Lit, b.Lit), a.Lamp.Lerp(b.Lamp, k), a.Sign.Lerp(b.Sign, k), a.Wall.Lerp(b.Wall, k), k < .5f ? a.Marks : b.Marks);
    }
    static readonly StringName NLow = "soot_low", NHigh = "soot_high", NGlow = "soot_glow", NLamp = "soot_lamp";
    /// <summary>Tells every shader. w carries: haze, cloud, lit windows, sign light.</summary>
    public void Send()
    {
        static Vector4 W(Vector3 v, float w) => new(v.X, v.Y, v.Z, w);
        RenderingServer.GlobalShaderParameterSet(NLow, W(Low, Haze)); RenderingServer.GlobalShaderParameterSet(NHigh, W(High, Cloud)); RenderingServer.GlobalShaderParameterSet(NGlow, W(Glow, Lit)); RenderingServer.GlobalShaderParameterSet(NLamp, W(Lamp, Sign.X));
    }
    public static Color Tint(Color c, Vector3 k) => new(c.R * k.X, c.G * k.Y, c.B * k.Z, c.A);
}
