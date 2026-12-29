using Sootline.Core;
namespace Sootline.Game;

/// <summary>A streak of someone else's paint. Colour is sRGB hex, Strength 0..1.</summary>
public readonly record struct Scar(string Colour, float Strength);

/// <summary>Everything that changes how a craft looks without changing how it drives. Part ids are 0..2; only Seven's craft has variants.</summary>
public sealed record CraftLook(string Paint, string Trim)
{
    public Scar Left { get; init; }
    public Scar Right { get; init; }
    public int Nose { get; init; }
    public int Fin { get; init; }
    public int Pod { get; init; }
    public int Wing { get; init; }
    public bool HasMast { get; init; }
    public bool HasSkids { get; init; }
    /// <summary>Pilot id whose main engine is bolted on, or null for its own. It keeps the donor's paint and number.</summary>
    public string? EngineFrom { get; init; }
    /// <summary>Paint loss, 0 fresh to 1 stripped.</summary>
    public float Age { get; init; } = .5f;
    public static CraftLook Default(string pilotId) { var p = Pilots.Get(pilotId); return new(p.Paint, p.Trim); }
}
