namespace Sootline.Core;

public enum PartSlot : byte { Main, Second, Pod, Nose, Wing, Fin, Coil, Rack, Mast }

/// <summary>Changes around zero, added up over all fitted parts.</summary>
public readonly record struct PartMods(float Speed = 0, float Accel = 0, float Turbo = 0, float Shield = 0, float Rockets = 0, float Grip = 0, float Hull = 0, float Slam = 0)
{
    public float this[int i] => i switch { 0 => Speed, 1 => Accel, 2 => Turbo, 3 => Shield, 4 => Rockets, 5 => Grip, 6 => Hull, _ => Slam };
    public const int Count = 8;
}
/// <summary>Look is a stable key for the craft art: slot, then shape. Tier is the act in which Marl first stocks it.</summary>
public sealed record Part(string Id, string Name, PartSlot Slot, PartMods Mods, int Price, int Tier, string Look, string Flavour, string? Signature = null)
{
    /// <summary>Starter parts are never lost or sold, so every slot always has something in it.</summary>
    public bool Essential => Price == 0;
    public int SellPrice => (int)(Price * MetaRules.SellShare);
}
/// <summary>Five-step bars, 1 to 5.</summary>
public readonly record struct Bars(int Speed, int Turbo, int Shield, int Rockets, int Handling)
{
    public int this[int i] => i switch { 0 => Speed, 1 => Turbo, 2 => Shield, 3 => Rockets, _ => Handling };
    public static readonly string[] Names = ["Speed", "Turbo", "Shield", "Rockets", "Handling"];
}

public static class PartList
{
    /// <summary>No build strays further than this from standard, however parts stack.</summary>
    public const float MaxSwing = .12f;
    public static readonly Part[] All =
    [
        // Main engine: the big turbine
        new("main.yard", "Yard Nine turbine", PartSlot.Main, new(), 0, 1, "main/ringed", "Older than the yard. Louder than the yard."),
        new("main.kettle", "Tarrow kettle", PartSlot.Main, new(Speed: -.02f, Accel: .07f, Turbo: .03f, Hull: -.03f), 220, 1, "main/kettle", "Boils quickly, sulks at the top end."),
        new("main.longbarrel", "Longbarrel turbine", PartSlot.Main, new(Speed: .035f, Accel: -.05f, Grip: -.02f), 440, 2, "main/long", "Takes a street to wake up. Takes a district to stop."),
        new("main.vex", "Vex's left engine", PartSlot.Main, new(Speed: .06f, Accel: -.06f, Turbo: .04f, Rockets: .04f, Grip: -.04f, Hull: -.04f, Slam: -.04f), 480, 1, "main/fortyfour", "Number 44, stencilled twice so nobody could be in doubt.", "vex"),
        new("main.collier", "Collier twin-ring", PartSlot.Main, new(Speed: .02f, Turbo: -.05f, Hull: .05f, Slam: .02f), 460, 4, "main/twinring", "Built to pull forty tons of coal. You are lighter than coal."),
        // Second engine: the small one
        new("second.yard", "Yard Nine sidekick", PartSlot.Second, new(), 0, 1, "second/stub", "Pulls slightly left. So do you, now."),
        new("second.pump", "Drainage pump", PartSlot.Second, new(Speed: -.015f, Accel: .05f, Grip: .02f), 180, 1, "second/pump", "Moved rainwater for thirty years. It has had enough of rain."),
        new("second.siren", "Siren turbine", PartSlot.Second, new(Speed: .025f, Shield: -.04f, Hull: -.02f), 380, 2, "second/siren", "Screams above half throttle. Nobody has found the off switch."),
        new("second.latch", "Latch's spare", PartSlot.Second, new(Speed: .02f, Accel: .04f, Hull: -.06f, Slam: .07f, Grip: -.03f), 420, 1, "second/battered", "Dented on every side, including one that should not be reachable.", "latch"),
        // Pod: the outrigger on its bent pipe
        new("pod.yard", "Bent-pipe pod", PartSlot.Pod, new(), 0, 1, "pod/plain", "The bend is structural. Marl says so."),
        new("pod.reserve", "Reserve tank pod", PartSlot.Pod, new(Turbo: .08f, Accel: -.03f, Hull: -.03f), 260, 1, "pod/tank", "Half as much again in the tank, and all of it beside your ear."),
        new("pod.counter", "Counterweight pod", PartSlot.Pod, new(Speed: -.015f, Grip: .06f), 300, 2, "pod/weight", "A tram wheel in a tin. It works, which annoys engineers."),
        new("pod.flare", "Flare canister", PartSlot.Pod, new(Speed: .01f, Rockets: .05f, Hull: -.05f), 420, 4, "pod/flare", "Contents under pressure. So is everyone."),
        new("pod.silas", "The Crane spotlight", PartSlot.Pod, new(Turbo: .09f, Rockets: .03f, Shield: -.05f, Hull: -.03f), 430, 1, "pod/lamp", "Mostly lamp. Silas insists the lamp is the fast bit.", "silas"),
        // Nose
        new("nose.yard", "Boxed nose", PartSlot.Nose, new(), 0, 1, "nose/box", "Shaped by a door it once met."),
        new("nose.plough", "Snow plough", PartSlot.Nose, new(Speed: -.02f, Hull: .05f, Slam: .08f), 210, 1, "nose/plough", "It never snows in Carrow Reach. It does not need to."),
        new("nose.needle", "Needle cowl", PartSlot.Nose, new(Speed: .025f, Hull: -.06f, Slam: -.03f), 360, 2, "nose/needle", "Parts the smog politely. Parts from the craft easily."),
        new("nose.scoop", "Gulper scoop", PartSlot.Nose, new(Accel: .04f, Turbo: .04f, Speed: -.015f, Shield: -.02f), 340, 3, "nose/scoop", "Eats air, soot and, on one occasion, a flag."),
        // Wing
        new("wing.yard", "Shop-door wing", PartSlot.Wing, new(), 0, 1, "wing/plain", "You can still read OPEN on the underside."),
        new("wing.broad", "Broad plank", PartSlot.Wing, new(Speed: -.02f, Grip: .07f), 230, 1, "wing/broad", "Corners like a tram. Goes like one too."),
        new("wing.clipped", "Clipped wing", PartSlot.Wing, new(Speed: .02f, Accel: .02f, Grip: -.06f), 320, 2, "wing/clipped", "Somebody cut the ends off and called it progress."),
        new("wing.nan", "Nan's tide boards", PartSlot.Wing, new(Speed: -.01f, Grip: .06f, Hull: .05f, Accel: -.03f), 410, 1, "wing/boards", "Hull planks from three boats. She will tell you which.", "nan"),
        // Fin
        new("fin.yard", "Slab fin", PartSlot.Fin, new(), 0, 1, "fin/slab", "Keeps the back at the back."),
        new("fin.split", "Split tail", PartSlot.Fin, new(Grip: .05f, Shield: -.03f, Hull: -.02f), 200, 1, "fin/split", "Twice the fins, half the paint."),
        new("fin.stub", "Sawn-off fin", PartSlot.Fin, new(Speed: .015f, Grip: -.04f, Rockets: .02f), 300, 2, "fin/stub", "The rest of it is on a barrier in The Stacks."),
        new("fin.vane", "Weather vane", PartSlot.Fin, new(Accel: .03f, Turbo: .03f, Slam: -.05f, Rockets: -.02f), 340, 3, "fin/vane", "Always knows where the wind is. Rarely shares it."),
        // Shield coil
        new("coil.yard", "Salvage coil", PartSlot.Coil, new(), 0, 1, "coil/plain", "Hums in the key of nearly."),
        new("coil.triple", "Triple winding", PartSlot.Coil, new(Shield: .08f, Accel: -.04f, Speed: -.005f), 270, 1, "coil/triple", "Three times the copper. Marl counts it nightly."),
        new("coil.doc", "Doc's clinic coil", PartSlot.Coil, new(Shield: .1f, Hull: .03f, Rockets: -.06f, Slam: -.04f), 420, 1, "coil/clinic", "Ran an operating theatre once. Still smells of it.", "doc"),
        new("coil.bare", "Bare filament", PartSlot.Coil, new(Shield: -.08f, Accel: .04f, Turbo: .04f), 220, 2, "coil/bare", "Protects you from draughts."),
        // Rocket rack
        new("rack.yard", "Milk-crate rack", PartSlot.Rack, new(), 0, 1, "rack/crate", "Still says RETURN EMPTY. You do."),
        new("rack.rail", "Tram-rail launcher", PartSlot.Rack, new(Rockets: .08f, Grip: -.02f, Accel: -.02f), 280, 1, "rack/rail", "Straight, heavy and convinced it is right."),
        new("rack.tube", "Drainpipe tubes", PartSlot.Rack, new(Rockets: .05f, Shield: -.03f), 240, 2, "rack/tubes", "Rockets leave clean and arrive wet."),
        new("rack.hob", "Hob's careful rack", PartSlot.Rack, new(Rockets: .05f, Shield: .05f, Speed: -.015f, Slam: -.03f), 400, 1, "rack/padded", "Every bolt checked twice, and labelled, and apologised to.", "hob"),
        new("rack.none", "Empty bracket", PartSlot.Rack, new(Rockets: -.08f, Speed: .015f, Accel: .05f), 260, 3, "rack/bare", "The lightest rack is an opinion."),
        // Mast and ballast
        new("mast.yard", "Broom-handle mast", PartSlot.Mast, new(), 0, 1, "mast/plain", "Conducts lightning, splinters and blame."),
        new("mast.lead", "Lead ballast", PartSlot.Mast, new(Hull: .07f, Slam: .05f, Accel: -.04f, Speed: -.01f), 200, 1, "mast/lead", "Roof lead. Do not ask which roof."),
        new("mast.whip", "Whip mast", PartSlot.Mast, new(Grip: .04f, Turbo: .03f, Hull: -.06f), 420, 3, "mast/whip", "Bends in the wind so you do not have to."),
        new("mast.quill", "Quill's lightning rod", PartSlot.Mast, new(Shield: .04f, Turbo: .06f, Slam: -.05f, Grip: -.03f), 410, 1, "mast/rod", "Seven brass rings, one for each time he was struck.", "quill"),
    ];
    static readonly Dictionary<string, Part> ById = All.ToDictionary(p => p.Id);
    public static Part? Find(string? id) => id != null && ById.TryGetValue(id, out var p) ? p : null;
    public static Part Get(string id) => ById[id];
    public static readonly Part[] Starters = [.. All.Where(p => p.Essential).OrderBy(p => p.Slot)];
    public static Part Starter(PartSlot s) => Starters[(int)s];
    public static Part Signature(string rival) => Array.Find(All, p => p.Signature == rival)!;

    public static PartMods Sum(IEnumerable<Part> parts)
    {
        var m = new PartMods();
        foreach (var p in parts) { var q = p.Mods; m = new(m.Speed + q.Speed, m.Accel + q.Accel, m.Turbo + q.Turbo, m.Shield + q.Shield, m.Rockets + q.Rockets, m.Grip + q.Grip, m.Hull + q.Hull, m.Slam + q.Slam); }
        return m;
    }
    public static CraftStats Stats(IEnumerable<Part> parts)
    {
        var m = Sum(parts); static float F(float v) => 1 + Math.Clamp(v, -MaxSwing, MaxSwing);
        return new() { Speed = F(m.Speed), Accel = F(m.Accel), Turbo = F(m.Turbo), Shield = F(m.Shield), Rockets = F(m.Rockets), Grip = F(m.Grip), Hull = F(m.Hull), Slam = F(m.Slam) };
    }
    /// <summary>A standard craft reads 2, 3, 3, 2, 3. One step is about 4%. Side stats count for a quarter.</summary>
    public static Bars BarsFor(in CraftStats s)
    {
        // Whole thousandths first, so 1.06f never rounds down by a hair.
        static int B(int mid, float main, float side) => Math.Clamp(mid + (int)Math.Round(Math.Round((main * .75 + side * .25 - 1) * 1000) / 40, MidpointRounding.AwayFromZero), 1, 5);
        return new(B(2, s.Speed, s.Speed), B(3, s.Turbo, s.Turbo), B(3, s.Shield, s.Hull), B(2, s.Rockets, s.Slam), B(3, s.Grip, s.Accel));
    }
    static readonly string[] StatNames = ["Speed", "Pick-up", "Turbo", "Shield", "Rockets", "Grip", "Hull", "Slam"];
    /// <summary>Every effect, nothing hidden: "Speed +6%, Pick-up -6%".</summary>
    public static string Effects(Part p)
    {
        var l = new List<string>();
        for (int i = 0; i < PartMods.Count; i++) if (p.Mods[i] != 0) l.Add($"{StatNames[i]} {(p.Mods[i] > 0 ? "+" : "-")}{MathF.Abs(p.Mods[i]) * 100:0.#}%");
        return l.Count == 0 ? "Standard" : string.Join(", ", l);
    }
}

/// <summary>What each rival bolts on, best loved first. They fit one more part every act.</summary>
public static class RivalLoadouts
{
    static readonly Dictionary<string, string[]> Base = new()
    {
        ["vex"] = ["main.vex", "rack.rail", "second.siren", "fin.split", "nose.needle"],
        ["doc"] = ["coil.doc", "mast.lead", "main.collier", "pod.counter", "fin.split"],
        ["hob"] = ["rack.hob", "main.kettle", "wing.broad", "coil.triple", "second.pump"],
        ["silas"] = ["pod.silas", "main.longbarrel", "wing.clipped", "rack.tube", "fin.vane"],
        ["latch"] = ["second.latch", "nose.plough", "mast.lead", "main.kettle", "coil.bare"],
        ["quill"] = ["mast.quill", "coil.triple", "nose.scoop", "fin.split", "wing.clipped"],
        ["nan"] = ["wing.nan", "pod.reserve", "main.collier", "second.pump", "nose.plough"],
    };
    /// <summary>Full nine-slot loadout. Parts won from Seven go on; parts lost to Seven are gone.</summary>
    public static Part[] For(string rival, int act, IReadOnlyCollection<string>? lost = null, IReadOnlyCollection<string>? won = null)
    {
        var fit = PartList.Starters.ToArray();
        if (Base.TryGetValue(rival, out var b))
            foreach (var id in b.Where(p => lost?.Contains(p) != true).Take(1 + Math.Clamp(act, 1, 4))) { var p = PartList.Get(id); fit[(int)p.Slot] = p; }
        if (won != null) foreach (var id in won) if (PartList.Find(id) is { } p) fit[(int)p.Slot] = p;
        return fit;
    }
    public static IReadOnlyList<string> Wish(string rival) => Base.TryGetValue(rival, out var b) ? b : [];
}
