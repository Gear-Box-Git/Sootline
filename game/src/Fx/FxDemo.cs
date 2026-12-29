using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>
/// Developer switch --fxdemo name: holds two or three craft in formation on a plain test course, then stages one effect at
/// 6 s of simulation time. Extra switches: --stage x,y,z watches from a fixed offset in craft space, --calm turns on reduced flash and shake.
/// This is the only presentation code that touches the simulation, and only runs from the switch.
/// </summary>
public sealed class FxDemo(string name, LaunchArgs args)
{
    public const float Trigger = 6;
    public const string Names = "slug hound slughit houndhit nearmiss shield block reflect cover drain wall bump slam strike charge pass ground burst sky wreck rejoin turbo draft lowhull finish wake leap waterwall wavehit lookback none";
    readonly string _name = name; float _last = -1;

    public static Course CourseFor(string name)
    {
        bool storm = name is "strike" or "charge" or "pass" or "ground" or "burst" or "sky", water = name is "wake" or "leap" or "waterwall" or "wavehit";
        var b = new CourseBuilder("fxdemo", "Test loop", storm ? Place.Works : water ? Place.Sump : Place.Stacks, "")
            .Node3(0, 4, 600).Node3(0, 4, 0).Node3(0, 4, -600).Node3(250, 6, -900).Node3(600, 8, -600).Node3(600, 6, 0).Node3(600, 4, 600).Node3(300, 4, 850);
        if (storm) b.Storm(); if (water) b.WithWater(new WaterSpec { Centre = new(300, 0), BaseY = 3 });
        return b.Build();
    }
    /// <summary>Gives the test course some dusk and bloom when the real scenery has not set its own.</summary>
    public void Dress(RaceView race)
    {
        if (args.Has("calm")) Settings.ReducedFlash = Settings.ReducedShake = true;
        if (args.Has("stage")) { var v = args.Get("stage", "0,3,8").Split(',').Select(s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); foreach (var p in race.Panes) p.Camera.Stage = new(v[0], v[1], v[2]); }
        foreach (var n in race.World.FindChildren("*", "WorldEnvironment", true, false))
        {
            var e = ((WorldEnvironment)n).Environment; if (e.GlowEnabled || e.FogEnabled) continue;
            var sky = race.Sim.Course.Place switch { Place.Works => new Color("3c463c"), Place.Sump => new Color("8f978a"), _ => new Color("5d5242") };
            e.BackgroundColor = sky; e.AmbientLightColor = sky; e.AmbientLightEnergy = .7f; e.TonemapMode = Godot.Environment.ToneMapper.Aces; e.GlowEnabled = true; e.GlowIntensity = .7f; e.GlowBloom = .04f; e.GlowHdrThreshold = 1.1f; e.FogEnabled = true; e.FogLightColor = sky; e.FogDensity = .002f;
        }
        foreach (var n in race.World.FindChildren("*", "DirectionalLight3D", true, false)) ((DirectionalLight3D)n).LightEnergy = .45f;
    }

    static void Hold(RaceSim sim, Craft c, Craft by, float ahead, float lat, float speed)
    {
        var r = sim.Course.Main; float s = MathX.Wrap(by.S + ahead, r.Length); var f = r.At(s); bool wet = sim.Water != null;
        c.RouteId = 0; c.S = s; c.Lat = lat; c.Pos = f.Pos + f.Right * lat + f.Up * Tuning.HoverHeight; if (wet) c.Pos.Y = sim.Water!.Height(c.Pos.X, c.Pos.Z, sim.Time) + Tuning.HoverHeight;
        c.Fwd = f.Fwd; c.Up = f.Up; c.Vel = f.Fwd * speed; c.State = CraftState.Racing; c.Progress = by.Progress + ahead; c.Lap = 1;
    }

    /// <summary>Runs before each tick.</summary>
    public void Drive(RaceSim sim, CraftInput[] input)
    {
        var c = sim.Craft; var me = c[0]; float t = sim.Time - Trigger; if (!sim.Started) return;
        var other = c[1]; var third = c[2]; float cruise = 70;
        bool At(float when) => t >= when && _last < when;
        for (int i = 0; i < c.Length; i++) { input[i] = new() { Accel = .8f, Steer = Steer(sim, c[i], i == 0 ? 0 : i == 1 ? 5 : -5) }; c[i].DropShots(); if (c[i].Active && t < 0) { c[i].Hull = c[i].HullCapacity; c[i].Charged = false; c[i].TurboTank = 0; } }
        // Everyone not on stage waits half a lap away.
        for (int i = 3; i < c.Length; i++) if (t < 0) Hold(sim, c[i], me, 1500 + i * 30, 0, cruise);
        (float a1, float l1, float a2, float l2) = _name switch
        {
            "slug" or "hound" or "slughit" or "houndhit" => (38f, 0f, 70f, -5f), "nearmiss" => (-45, 0, 60, 5), "block" or "reflect" => (45, 2, 90, 0), "cover" => (6, 6, 60, 0),
            "bump" => (.5f, 5.2f, 60, 0), "pass" => (13, 2.5f, 45, -4), "slam" => (4, 6, 5, -6), "draft" => (15, 0, 60, 4), "strike" or "charge" or "burst" => (28, 5, 40, -6), "waterwall" => (-26, 3, 60, 0), _ => (30f, 6f, 55f, -6f),
        };
        if (t < 0) { if (me.Speed > 5) me.Vel = me.Fwd * cruise; Hold(sim, other, me, a1, l1, cruise); Hold(sim, third, me, a2, l2, cruise); }
        ref var mine = ref input[0]; ref var his = ref input[1];
        switch (_name)
        {
            case "slug" or "slughit": if (_name == "slug") { other.Pos.Y = 60; } if (At(0)) { me.TryLoad(PadKind.Slug); mine.Fire = true; } break;
            case "hound" or "houndhit": if (_name == "hound" && t >= 0) other.Protect = 1; if (At(0)) { me.TryLoad(PadKind.Hound); mine.Fire = true; } break;
            case "nearmiss": if (At(0)) Shoot(sim, other, me, PadKind.Slug, me.Right * 6f); break;
            case "shield": mine.Shield = t >= 0 && t < 1.2f; break;
            case "drain": mine.Shield = t >= 0; if (At(0)) me.ShieldTank = 1.4f; break;
            case "block": mine.Shield = t >= 0; if (At(.25f)) Shoot(sim, other, me, PadKind.Hound, default); break;
            case "reflect": if (At(0)) Shoot(sim, other, me, PadKind.Hound, default); mine.Shield = Shielding(sim, me); break;
            case "cover": his.Shield = t >= -.1f; if (At(.2f)) Shoot(sim, third, me, PadKind.Hound, default); break;
            case "wall": if (At(0)) { var f = sim.Course.Main.At(me.S); me.Pos += f.Right * (f.Half - Tuning.CraftRadius - .8f - me.Lat); me.Vel += f.Right * args.Num("into", 14); } if (t > 0) mine.Steer = .3f; break;
            case "bump": if (t is > 0 and < .16f) { Hold(sim, other, me, .5f, me.Lat + 5.8f - t * 8, me.Speed); other.Vel -= other.Right * args.Num("into", 12); } break;
            case "slam" or "waterwall": mine.Slam = At(0); break;
            case "wavehit": his.Slam = At(0); break;
            case "strike": for (int i = 1; i < c.Length; i++) c[i].ChargeImmune = 5; if (me.Lap < 1) me.Lap = 1; break; // the storm itself picks the moment, about 8.7 s
            case "charge": if (At(0)) { me.Charged = true; me.ChargeLeft = args.Num("left", 9); } break;
            case "pass" or "ground": if (At(-.02f)) { me.Charged = true; me.ChargeLeft = 5; } if (_name == "pass") { mine.Fire = At(.4f); other.Protect = 0; } else mine.Slam = At(.4f); break;
            case "burst": if (At(0)) { me.Charged = true; me.ChargeLeft = .5f; } break;
            case "wreck" or "rejoin": if (At(0)) { me.Hull = 1; Shoot(sim, other, me, PadKind.Slug, default); } if (_name == "rejoin" && me.State == CraftState.Wrecked && me.StateTime < 2.5f) me.StateTime = 2.5f; break;
            case "turbo": if (At(0)) me.TurboTank = 2.5f; mine.Turbo = t >= 0; break;
            case "lookback": mine.LookBack = t >= 0; Hold(sim, other, me, -16, 3, me.Speed); break;
            case "draft": if (t > 0) Hold(sim, other, me, 13, me.Lat, me.Speed); break;
            case "lowhull": if (t > 0) me.Hull = args.Num("hull", 18); break;
            case "finish": if (At(0)) { me.Progress = sim.Course.LapLength * sim.Laps - 12; me.Lap = sim.Laps; } break;
            case "leap": if (At(0)) { me.Vel += System.Numerics.Vector3.UnitY * 21; } break;
        }
        _last = t;
    }
    static bool Shielding(RaceSim sim, Craft me) { foreach (var r in sim.Rockets) if (r.Impact[me.Index] < Rocket.Never && !r.Reflected && (r.Pos - me.Pos).Length() < 22) return true; return false; }
    static float Steer(RaceSim sim, Craft c, float lat)
    { var f = sim.Course.Routes[c.RouteId].At(c.S + 30); var to = f.Pos + f.Right * lat - c.Pos; return Math.Clamp(System.Numerics.Vector3.Dot(System.Numerics.Vector3.Normalize(to), c.Right) * 5, -1, 1); }
    static void Shoot(RaceSim sim, Craft from, Craft at, PadKind k, System.Numerics.Vector3 miss)
    {
        var p = from.Pos + System.Numerics.Vector3.Normalize(at.Pos - from.Pos) * 6 + miss; var d = System.Numerics.Vector3.Normalize(at.Pos + miss - p); bool ahead = System.Numerics.Vector3.Dot(d, at.Fwd) < 0;
        sim.Rockets.Add(new Rocket(sim.Craft.Length) { Id = 900 + sim.Rockets.Count, Kind = k, Owner = from.Index, Aim = miss == default ? at.Index : -1, Pos = p, Vel = ahead ? d * 60 : d * (at.Speed + 100), RouteId = at.RouteId, S = from.S, Lat = from.Lat });
    }
}
