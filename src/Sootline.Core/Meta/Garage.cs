namespace Sootline.Core;

/// <summary>Seven's parts, scrap and paint, plus which parts have changed hands.</summary>
public sealed class Garage
{
    public int Scrap { get; set; } = MetaRules.StartScrap;
    /// <summary>Parts owned beyond the starters, which are always there.</summary>
    public List<string> Owned { get; set; } = [];
    /// <summary>Fitted part by slot name. A missing slot means the starter.</summary>
    public Dictionary<string, string> Fitted { get; set; } = [];
    /// <summary>Rival parts now gone from that rival.</summary>
    public Dictionary<string, List<string>> RivalLost { get; set; } = [];
    /// <summary>Parts rivals won from Seven.</summary>
    public Dictionary<string, List<string>> RivalWon { get; set; } = [];
    /// <summary>Signature parts sold to Marl. She will sell them back.</summary>
    public List<string> Shelf { get; set; } = [];
    public string Paint { get; set; } = "yard";
    public List<string> Paints { get; set; } = ["yard"];

    public bool Owns(string id) => PartList.Find(id) is { } p && (p.Essential || Owned.Contains(id));
    public Part Fit(PartSlot s) => Fitted.TryGetValue(s.ToString(), out var id) && Owns(id) && PartList.Find(id) is { } p && p.Slot == s ? p : PartList.Starter(s);
    public Part[] Loadout() => [.. Enum.GetValues<PartSlot>().Select(Fit)];
    public CraftStats Stats() => PartList.Stats(Loadout());
    /// <summary>Bars now and with this part fitted, for the part card: bone is current, red is the change.</summary>
    public (Bars now, Bars then) Preview(Part p)
    {
        var l = Loadout(); var now = PartList.BarsFor(PartList.Stats(l)); l[(int)p.Slot] = p;
        return (now, PartList.BarsFor(PartList.Stats(l)));
    }
    public bool TryFit(string id) { if (!Owns(id)) return false; var p = PartList.Get(id); if (p.Essential) Fitted.Remove(p.Slot.ToString()); else Fitted[p.Slot.ToString()] = id; return true; }
    public IEnumerable<Part> OwnedIn(PartSlot s) => PartList.All.Where(p => p.Slot == s && Owns(p.Id));
    public bool RivalHolds(string id) => RivalWon.Values.Any(l => l.Contains(id));
    /// <summary>What Marl has out tonight.</summary>
    public IEnumerable<Part> Shop(int act) => PartList.All.Where(p => !p.Essential && !Owns(p.Id) && !RivalHolds(p.Id) && (p.Signature == null ? p.Tier <= act : Shelf.Contains(p.Id)));
    public bool TryBuy(string id, int act)
    {
        if (Shop(act).FirstOrDefault(p => p.Id == id) is not { } p || p.Price > Scrap) return false;
        Scrap -= p.Price; Owned.Add(id); Shelf.Remove(id); return true;
    }
    public bool TrySell(string id)
    {
        if (PartList.Find(id) is not { Essential: false } p || !Owned.Contains(id)) return false;
        Remove(id); Scrap += p.SellPrice; if (p.Signature != null) Shelf.Add(id); return true;
    }
    internal void Remove(string id) { Owned.Remove(id); if (PartList.Find(id) is { } p && Fitted.GetValueOrDefault(p.Slot.ToString()) == id) Fitted.Remove(p.Slot.ToString()); }
    static List<string> List(Dictionary<string, List<string>> d, string k) { if (!d.TryGetValue(k, out var l)) d[k] = l = []; return l; }
    public Part[] RivalLoadout(string rival, int act) => RivalLoadouts.For(rival, act, RivalLost.GetValueOrDefault(rival), RivalWon.GetValueOrDefault(rival));

    /// <summary>What the rival puts up: a part they took from you first, then their signature, then the dearest thing on the craft. Null means scrap.</summary>
    public string? RivalStake(string rival, int act)
    {
        if (RivalWon.GetValueOrDefault(rival) is { Count: > 0 } won) return won.OrderByDescending(id => PartList.Find(id)?.Price ?? 0).First();
        return RivalLoadout(rival, act).Where(p => !p.Essential && !Owns(p.Id)).OrderByDescending(p => p.Signature == rival).ThenByDescending(p => p.Price).Select(p => p.Id).FirstOrDefault();
    }
    /// <summary>What Seven puts up: the rival's own part if fitted or shelved, else the dearest fitted part, else the dearest spare. Null means nothing to lose.</summary>
    public string? SevenStake(string rival)
    {
        var sig = PartList.Signature(rival); if (sig != null && Owned.Contains(sig.Id)) return sig.Id;
        return Loadout().Where(p => !p.Essential).OrderByDescending(p => p.Price).Select(p => p.Id).FirstOrDefault()
            ?? Owned.Select(PartList.Find).Where(p => p is { Essential: false }).OrderByDescending(p => p!.Price).Select(p => p!.Id).FirstOrDefault();
    }
    /// <summary>Takes a part off the rival. Returns true if it had been Seven's before.</summary>
    internal bool TakeFrom(string rival, string id) { if (List(RivalWon, rival).Remove(id)) return true; List(RivalLost, rival).Add(id); return false; }
    internal void GiveBack(string rival, string id, bool wasMine) { if (wasMine) List(RivalWon, rival).Add(id); else List(RivalLost, rival).Remove(id); }
    internal void LoseTo(string rival, string id) { Remove(id); if (!List(RivalLost, rival).Remove(id)) List(RivalWon, rival).Add(id); }
}
