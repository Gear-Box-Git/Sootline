using Sootline.Core;
namespace Sootline.Game;

/// <summary>Turns saved parts, paint and scars into the look of a craft.</summary>
public static class Outfit
{
    /// <summary>Which of the three modelled shapes stands for a part.</summary>
    public static int Variants(Part p) => p.Look switch
    {
        "nose/plough" or "nose/scoop" => 1, "nose/needle" => 2, "fin/split" or "fin/vane" => 1, "fin/stub" => 2,
        "pod/tank" or "pod/weight" => 1, "pod/flare" or "pod/lamp" => 2, "wing/broad" or "wing/boards" => 1, "wing/clipped" => 2, _ => 0,
    };
    public static CraftLook Seven(Campaign c, Part? tryOn = null, string? paint = null)
    {
        var fit = c.Garage.Loadout(); if (tryOn != null) fit[(int)tryOn.Slot] = tryOn; var p = Paints.Get(paint ?? c.Garage.Paint); int V(PartSlot s) => Variants(fit[(int)s]); var main = fit[(int)PartSlot.Main]; var mast = fit[(int)PartSlot.Mast];
        return Scarred(new CraftLook(p.Body, p.Trim) { Nose = V(PartSlot.Nose), Fin = V(PartSlot.Fin), Pod = V(PartSlot.Pod), Wing = V(PartSlot.Wing), EngineFrom = main.Signature, HasMast = !mast.Essential && mast.Id != "mast.lead", Age = .5f }, c.Data.Grudges, MetaRules.Seven);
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
