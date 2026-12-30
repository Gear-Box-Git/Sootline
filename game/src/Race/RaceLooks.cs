using Sootline.Core;
namespace Sootline.Game;

/// <summary>Turns what the season remembers about a craft into how it looks on the grid: paint, fitted parts and scars.</summary>
public static class RaceLooks
{
    /// <summary>The parts come from the grid entry itself, the same list its stats were added up from, so nobody looks other than they drive.</summary>
    public static CraftLook Season(Campaign c, Entrant e) => (e.PilotId == MetaRules.Seven ? Outfit.Seven(c) : Outfit.Rival(e.PilotId, e.Parts is { } ids ? [.. ids.Select(PartList.Get)] : c.Garage.RivalLoadout(e.PilotId, c.Act), c)) with { HasMast = e.HasMast };
    public static Func<int, CraftLook?> For(Campaign c, RaceConfig cfg) => i => Season(c, cfg.Entrants[i]);
}
