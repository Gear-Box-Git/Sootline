using Sootline.Core;
namespace Sootline.Game;

/// <summary>Turns what the season remembers about a craft into how it looks: paint, borrowed engine and scars.</summary>
public static class RaceLooks
{
    public static CraftLook Season(Campaign c, string pilot)
    {
        var look = CraftLook.Default(pilot); bool seven = pilot == MetaRules.Seven;
        if (seven) { var p = Paints.Get(c.Garage.Paint); look = look with { Paint = p.Body, Trim = p.Trim, EngineFrom = c.Garage.Fit(PartSlot.Main).Signature }; }
        return Scarred(look, c, pilot);
    }
    /// <summary>Adds the saved scars. Spots 0 to 11 are on the left, the rest on the right. The newest paint shows; older marks add to how much.</summary>
    public static CraftLook Scarred(CraftLook look, Campaign c, string pilot)
    {
        Scar l = default, r = default; string own = Paints.Get(c.Garage.Paint).Body;
        foreach (var s in c.Data.Grudges.ScarsOn(pilot))
        { string by = s.By == MetaRules.Seven ? own : Pilots.Get(s.By).Paint; if (s.Spot < MetaRules.ScarSpots / 2) l = new(by, Math.Min(1, l.Strength * .7f + s.Size * .5f)); else r = new(by, Math.Min(1, r.Strength * .7f + s.Size * .5f)); }
        return look with { Left = l, Right = r };
    }
}
