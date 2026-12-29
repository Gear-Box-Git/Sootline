using Sootline.Core;
namespace Sootline.Game;

/// <summary>Turns saved parts, paint and scars into the look of a craft.</summary>
public static class Outfit
{
    /// <summary>Number of the modelled shape for a part: the node number in seven.glb. 0 is the starter. The main engine won from Vex is Vex's own model.</summary>
    public static int Variants(Part p) => p.Look switch
    {
        "main/kettle" => 1, "main/long" => 2, "main/twinring" => 3, "main/fortyfour" => 0,
        "second/pump" => 1, "second/siren" => 2, "second/battered" => 3,
        "pod/tank" => 1, "pod/flare" => 2, "pod/weight" => 3, "pod/lamp" => 4,
        "nose/plough" => 1, "nose/needle" => 2, "nose/scoop" => 3,
        "wing/broad" => 1, "wing/clipped" => 2, "wing/boards" => 3,
        "fin/split" => 1, "fin/stub" => 2, "fin/vane" => 3,
        "coil/triple" => 1, "coil/clinic" => 2, "coil/bare" => 3,
        "rack/rail" => 1, "rack/tubes" => 2, "rack/padded" => 3, "rack/bare" => 4,
        "mast/lead" => 1, "mast/whip" => 2, "mast/rod" => 3, _ => 0,
    };
    /// <summary>Puts a whole loadout on a look. An engine won from its own pilot is no trophy.</summary>
    public static CraftLook Fit(CraftLook l, Part[] fit, string pilot)
    {
        int V(PartSlot s) => Variants(fit[(int)s]);
        return l with { Main = V(PartSlot.Main), Second = V(PartSlot.Second), Pod = V(PartSlot.Pod), Nose = V(PartSlot.Nose), Wing = V(PartSlot.Wing), Fin = V(PartSlot.Fin), Coil = V(PartSlot.Coil), Rack = V(PartSlot.Rack), Mast = V(PartSlot.Mast), EngineFrom = fit[(int)PartSlot.Main].Signature is { } o && o != pilot ? o : null };
    }
    public static CraftLook Seven(Campaign c, Part? tryOn = null, string? paint = null)
    {
        var fit = c.Garage.Loadout(); if (tryOn != null) fit[(int)tryOn.Slot] = tryOn; var p = Paints.Get(paint ?? c.Garage.Paint);
        return Scarred(Fit(CraftLook.Default(MetaRules.Seven).In(p), fit, MetaRules.Seven), c.Data.Grudges, MetaRules.Seven);
    }
    public static CraftLook Rival(string id, GrudgeState g) => Scarred(CraftLook.Default(id), g, id);
    /// <summary>The craft shows one streak a side: the newest colour there, as strong as all of that rival's marks together.</summary>
    static CraftLook Scarred(CraftLook l, GrudgeState g, string id)
    {
        var all = g.ScarsOn(id).ToList(); Scar Side(bool left) { var s = all.Where(x => x.Spot < MetaRules.ScarSpots / 2 == left).ToList(); if (s.Count == 0) return default; string by = s[^1].By; return new(Pilots.Get(by).Paint, Math.Min(1, .25f + s.Where(x => x.By == by).Sum(x => x.Size) * .35f)); }
        return l with { Left = Side(true), Right = Side(false) };
    }
    /// <summary>Looks for a season race: Seven as built, rivals with the marks they carry.</summary>
    public static Func<int, CraftLook?> ForSeason(Campaign c, RaceConfig cfg) => i => cfg.Entrants[i].PilotId == MetaRules.Seven ? Seven(c) with { HasMast = cfg.Entrants[i].HasMast } : Rival(cfg.Entrants[i].PilotId, c.Data.Grudges) with { HasMast = cfg.Entrants[i].HasMast };
}
