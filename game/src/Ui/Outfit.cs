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
    /// <summary>Puts a whole loadout on a look. An engine won from its own pilot is no trophy. On any craft but Seven's a starter leaves the piece the craft was built with, and so do the signatures that are part of a rival's own model.</summary>
    public static CraftLook Fit(CraftLook l, Part[] fit, string pilot)
    {
        bool seven = pilot == MetaRules.Seven; int V(PartSlot s) { var p = fit[(int)s]; return !seven && p.Essential ? l.Of(s) : !seven && p.Signature == pilot && pilot is "vex" or "latch" or "doc" or "quill" ? 0 : Variants(p); }
        return l with { Main = V(PartSlot.Main), Second = V(PartSlot.Second), Pod = V(PartSlot.Pod), Nose = V(PartSlot.Nose), Wing = V(PartSlot.Wing), Fin = V(PartSlot.Fin), Coil = V(PartSlot.Coil), Rack = V(PartSlot.Rack), Mast = V(PartSlot.Mast), EngineFrom = fit[(int)PartSlot.Main].Signature is { } o && o != pilot ? o : null };
    }
    public static CraftLook Seven(Campaign c, Part? tryOn = null, string? paint = null)
    {
        var fit = c.Garage.Loadout(); if (tryOn != null) fit[(int)tryOn.Slot] = tryOn; var p = Paints.Get(paint ?? c.Garage.Paint);
        return Scarred(Fit(CraftLook.Default(MetaRules.Seven).In(p), fit, MetaRules.Seven), c, MetaRules.Seven);
    }
    /// <summary>A rival with these parts on, short of whatever Seven has taken, and with every scar.</summary>
    public static CraftLook Rival(string id, Part[] fit, Campaign c) => Scarred(Fit(CraftLook.Default(id) with { Nose = 0, Stripped = !fit.Any(p => p.Signature == id) }, fit, id), c, id);
    /// <summary>A rival as they would come to the grid tonight.</summary>
    public static CraftLook Rival(string id, Campaign c) => Rival(id, c.Garage.RivalLoadout(id, c.Act), c);
    /// <summary>The craft shows one streak a side: the newest colour there, as strong as all of that rival's marks together.</summary>
    static CraftLook Scarred(CraftLook l, Campaign c, string id)
    {
        var all = c.Data.Grudges.ScarsOn(id).ToList(); Scar Side(bool left) { var s = all.Where(x => x.Spot < MetaRules.ScarSpots / 2 == left).ToList(); if (s.Count == 0) return default; string by = s[^1].By; return new(by == MetaRules.Seven ? Paints.Get(c.Garage.Paint).Body : Pilots.Get(by).Paint, Math.Min(1, .25f + s.Where(x => x.By == by).Sum(x => x.Size) * .35f)); }
        return l with { Left = Side(true), Right = Side(false) };
    }
}
