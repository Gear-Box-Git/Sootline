using Sootline.Core;
namespace Sootline.Game;

/// <summary>A streak of someone else's paint. Colour is sRGB hex, Strength 0..1.</summary>
public readonly record struct Scar(string Colour, float Strength);

/// <summary>Everything that changes how a craft looks without changing how it drives. Part numbers are the node numbers in seven.glb, 0 for the starter; <see cref="Outfit"/> gives them.</summary>
public sealed record CraftLook(string Paint, string Trim)
{
    public Scar Left { get; init; }
    public Scar Right { get; init; }
    public int Nose { get; init; }
    public int Fin { get; init; }
    public int Pod { get; init; }
    public int Wing { get; init; }
    public int Main { get; init; }
    public int Second { get; init; }
    public int Coil { get; init; }
    public int Rack { get; init; }
    public int Mast { get; init; }
    public int Of(PartSlot s) => s switch { PartSlot.Main => Main, PartSlot.Second => Second, PartSlot.Pod => Pod, PartSlot.Nose => Nose, PartSlot.Wing => Wing, PartSlot.Fin => Fin, PartSlot.Coil => Coil, PartSlot.Rack => Rack, _ => Mast };
    /// <summary>The plain coil mast that storm courses call for. A fitted whip or rod stands in for it; ballast lies beside it.</summary>
    public bool HasMast { get; init; }
    public bool HasSkids { get; init; }
    /// <summary>Pilot id whose main engine is bolted on, or null for its own. It keeps the donor's paint and number.</summary>
    public string? EngineFrom { get; init; }
    /// <summary>A rival whose own signature part is gone, lost to Seven in a duel. The piece is missing from the craft.</summary>
    public bool Stripped { get; init; }
    /// <summary>Painted pattern in the trim colour, 0 plain. It is the place of the paint in <see cref="Paints.All"/>; the shapes are in craft_paint.gdshader.</summary>
    public int Livery { get; init; }
    public CraftLook In(Paint p) => this with { Paint = p.Body, Trim = p.Trim, Livery = Math.Max(0, Array.IndexOf(Paints.All, p)) };
    /// <summary>Paint loss, 0 fresh to 1 stripped.</summary>
    public float Age { get; init; } = .5f;
    public static CraftLook Default(string pilotId) { var p = Pilots.Get(pilotId); return new(p.Paint, p.Trim) { Nose = pilotId == "latch" ? 1 : 0 }; } // her blade is the snow plough
}
