using System.Globalization;
using System.Text;
using Godot;
using Sootline.Core;
using N = System.Numerics;
namespace Sootline.Game;

/// <summary>
/// Developer switches for judging the game in motion. Use tools/clip.sh, which adds the fixed clock.
/// --clip dir saves one picture per drawn frame. --trace file.csv writes camera and craft numbers per shown frame and works with --headless.
/// --fps pictures a second (30), --hz shown frames a second (60, or 75 and 144 to test the blend between ticks), --secs length (6), --at race clock to start from.
/// Setting: --race, --class, --players, --seed, --laps, --fxdemo name, --solo (nobody else), --nohud.
/// Place: --from metres on the main road puts player one there at racing speed. --branch n drives that alternate route, starting --lead metres (260) before its mouth.
/// --tour photographs every alternate route of the course instead, twelve pictures each.
/// Hand: --hand auto (a rival's driver), keys (the same wish through on/off keys, late), route (centre line), feel, tap, hold, correct, panic, none. idle, gas and eyes go through the driving help of --assist: nothing pressed, throttle only, and good steering that never lifts.
/// </summary>
public partial class ClipStage(LaunchArgs args) : Node
{
    public static bool Wants(LaunchArgs a) => a.Has("clip") || a.Has("trace");
    RaceHost _host = null!; RaceView V => _host.View; readonly StringBuilder _csv = new(); CultureInfo Inv => CultureInfo.InvariantCulture;

    static Course Pan() => new CourseBuilder("pan", "Pan", Place.Stacks, "Flat.").Via(.5f, 0, 300).Corner(-6000, -6000, 1500, 0, 300).Corner(6000, -6000, 1500, 0, 300).Corner(6000, 6000, 1500, 0, 300).Corner(-6000, 6000, 1500, 0, 300).Build();

    public override async void _Ready()
    {
        try { await Go(); } catch (Exception e) { GD.PushError(e.ToString()); GetTree().Quit(1); return; }
        foreach (var c in GetChildren()) c.QueueFree(); GetTree().Root.GetNodeOrNull("Sound")?.QueueFree(); for (int i = 0; i < 20; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); GetTree().Quit();
    }

    async System.Threading.Tasks.Task Go()
    {
        args.Comfort(); string demo = args.Get("fxdemo", ""), id = args.Get("race", "stacks1"); var cls = Enum.Parse<SpeedClass>(args.Get("class", "Rated"), true); int players = (int)args.Num("players", 1);
        var course = demo != "" && !args.Has("race") ? FxDemo.CourseFor(demo) : id == "pan" ? Pan() : CourseLibrary.Get(id); string[] who = ["seven", "vex", "doc", "hob"];
        // The demos hold craft 0 and count on it being the player.
        var cfg = demo != "" ? new RaceConfig { Course = course, Class = cls, Entrants = [.. ((string[])["seven", "vex", "doc", "hob", "silas", "latch", "quill", "nan"]).Select((p, i) => new Entrant { PilotId = p, Player = i < players ? i : -1 })] }
            : args.Has("solo") ? Modes.Practice(course, cls, new CraftStats()) : Modes.Quick(course, cls, RaceMode.Race, who[..players], (ulong)args.Num("seed", 7), 8, (int)args.Num("laps", 0));
        _host = new RaceHost(new() { Config = cfg, Intro = false }) { Auto = true, Manual = true }; AddChild(_host); V.Manual = true;
        if (demo != "") { V.Demo = new FxDemo(demo, args); V.Demo.Dress(V); }
        if (args.Has("nohud")) foreach (var p in V.Panes) p.Hud.Visible = false;
        for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        if (args.Has("tour")) { await Tour(course); return; }
        var sim = V.Sim; float at = args.Num("at", demo != "" ? 2 : 0) + cfg.Countdown; int branch = (int)args.Num("branch", 0);
        if (args.Has("from") || branch > 0) at = MathF.Max(at, cfg.Countdown + .1f);
        V.FastForward(MathF.Max(0, at - 1)); V.Advance(MathF.Min(1, at));
        if (args.Has("from") || branch > 0) { PutAt(sim, branch > 0 ? course.Routes[branch].MainStart - args.Num("lead", 260) : args.Num("from", 0)); foreach (var v in V.Visuals) v.BeginTick(); foreach (var p in V.Panes) p.Camera.On(new RaceEvent(Ev.Reset, p.Craft.Index, -1, 0, default)); }
        string hand = args.Get("hand", branch > 0 ? "route" : "auto"); int hero = V.Panes[0].Craft.Index; if (hand != "auto") V.Hand = Hand(hand, branch, sim.Time, hero);
        string dir = args.Get("clip", ""), trace = args.Get("trace", ""); double fps = args.Num("fps", 30), hz = args.Num("hz", 60), secs = args.Num("secs", 6); int frames = (int)Math.Round(secs * fps), per = Math.Max(1, (int)Math.Round(hz / fps));
        if (dir == "") { frames = (int)(secs * hz); per = 1; }
        _csv.AppendLine("t,cx,cy,cz,yaw,pitch,roll,fov,speed,sx,sy,sw,lat,s,route,steer,air,h,vis_roll,craft_yaw,place,hull,clear,events"); var log = new List<string>();
        V.Ticked += s => { foreach (var e in s.Events) if ((e.A == hero || e.B == hero) && e.Kind is not (Ev.ChargeTick or Ev.Overtake)) log.Add($"{e.Kind}{(e.A == hero ? "" : "!")}{(e.Kind is Ev.WallHit or Ev.Landed or Ev.Bump ? ":" + e.Value.ToString("0.00", Inv) : "")}"); };
        for (int n = 0; n < frames; n++)
        {
            for (int k = 0; k < per; k++) { V.Run(1 / hz); if (trace != "") Row(sim, log); }
            if (dir == "") { if (n % 600 == 0) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); continue; }
            if (n == 0) for (int i = 0; i < 6; i++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng($"{dir}/f{n:0000}.png");
        }
        if (trace != "") File.WriteAllText(trace, _csv.ToString()); GD.Print($"STATS clip {frames} frames, clock {sim.Clock:0.00}");
    }

    /// <summary>--tour: drives every alternate route of the course and takes twelve pictures of each: three before the mouth, the mouth, the middle, the way back.</summary>
    async System.Threading.Tasks.Task Tour(Course course)
    {
        var sim = V.Sim; int n = 0; string dir = args.Get("clip", "."); var me = V.Panes[0].Craft; float t0 = 0; V.Advance(sim.Config.Countdown + .1f);
        foreach (var b in course.Routes) if (!b.IsMain && b.MinClass <= sim.Config.Class)
            {
                float off = course.Main.Closed ? 0 : sim.StartLine; PutAt(sim, b.MainStart - 330); V.Hand = Hand("route", b.Id, t0, me.Index); foreach (var p in V.Panes) p.Camera.On(new RaceEvent(Ev.Reset, me.Index, -1, 0, default)); foreach (var v in V.Visuals) v.BeginTick();
                float[] at = [-170, -100, -50, 0, b.JoinIn * .6f, b.JoinIn + 25, b.Length * .4f, b.Length * .52f, b.Length * .7f, b.JoinOut - 45, b.JoinOut + 20, b.Length + 40]; int k = 0; string said = "";
                for (int tick = 0; tick < 60 * 30 && k < at.Length; tick++)
                {
                    V.Run(1 / 60.0); float d = me.RouteId == b.Id ? me.S : (float)me.Progress + off - b.MainStart is var r && r > b.MainEnd - b.MainStart - 5 ? b.Length + r - (b.MainEnd - b.MainStart) : r; if (me.RouteId == 0 && k < 7 && d > b.JoinIn + 30) { said = " NOT TAKEN"; break; }
                    if (d < at[k]) continue; k++; for (int i = 0; i < (n == 0 ? 6 : 2); i++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng($"{dir}/f{n++:0000}.png");
                }
                GD.Print($"STATS {b.Name}: pictures {n - k} to {n - 1}{said}"); while (n % 12 != 0) { GetViewport().GetTexture().GetImage().SavePng($"{dir}/f{n++:0000}.png"); }
            }
    }

    /// <summary>Sets player one down on the main road at racing speed.</summary>
    void PutAt(RaceSim sim, float s)
    {
        var c = V.Panes[0].Craft; var m = sim.Course.Main; if (m.Closed) s = MathX.Wrap(s, m.Length); var f = m.At(s); float lat = args.Num("lat", 0);
        c.RouteId = 0; c.S = s; c.Lat = lat; c.Pos = f.Pos + f.Right * lat + f.Up * Tuning.HoverHeight; if (f.Kind == SurfaceKind.Water) c.Pos.Y = sim.Water!.Height(c.Pos.X, c.Pos.Z, sim.Time) + Tuning.HoverHeight;
        c.Fwd = f.Fwd; c.Up = f.Up; c.Vel = f.Fwd * sim.TopSpeed * .97f; c.Speed = c.ForwardSpeed = sim.TopSpeed * .97f; c.Progress = s - (m.Closed ? 0 : sim.StartLine); c.Lap = 1; c.Airborne = false; c.AirTime = 0;
        int g = Array.FindIndex(sim.Course.Gates, g => g.S > s); c.NextGate = Math.Max(0, g); if (args.Has("turbo")) c.TurboTank = c.TurboCapacity;
    }

    Func<RaceSim, Craft, CraftInput?> Hand(string name, int branch, float t0, int hero)
    {
        var route = new RoutePilot(branch); var late = new Queue<CraftInput>(); float held = 0; int key = 0;
        CraftInput Keys(CraftInput w)
        {
            // Seven ticks late, all or nothing, with a wide band where nothing is pressed: roughly a person on a keyboard.
            late.Enqueue(w); if (late.Count > 7) w = late.Dequeue(); int want = MathF.Abs(w.Steer) > (key == 0 ? .30f : .12f) ? MathF.Sign(w.Steer) : 0;
            if (want != key) { key = want; held = .55f; } else held = MathF.Min(1, held + Tuning.Dt * 3); return w with { Steer = key * held, AirLeft = w.AirLeft > .5f ? 1 : 0, AirRight = w.AirRight > .5f ? 1 : 0, Accel = 1 };
        }
        return (sim, c) =>
        {
            if (c.Index != hero) return null; float t = sim.Time - t0; bool In(float a, float b) => t >= a && t < b;
            if (args.Has("fire") && t >= args.Num("fire", 1) && t < args.Num("fire", 1) + .1f) { if (c.ShotCount == 0) c.TryLoad(PadKind.Slug); return V.Pilot(c.Index).Think(sim, c) with { Fire = true }; }
            switch (name)
            {
                case "route": return route.Think(sim, c) with { Turbo = args.Has("turbo") };
                case "keys": return Keys(V.Pilot(c.Index).Think(sim, c));
                case "none": return new CraftInput { Accel = 1 }; case "idle": return PlayerInput.Helped(sim, c, default); case "gas": return PlayerInput.Helped(sim, c, new CraftInput { Accel = 1 });
                case "eyes": return PlayerInput.Helped(sim, c, V.Pilot(c.Index).Think(sim, c) with { Accel = 1, Brake = 0, AirLeft = 0, AirRight = 0 }); // steers well, never lifts
                case "tap": return new CraftInput { Accel = 1, Steer = In(.5f, .6f) ? 1 : In(1.5f, 1.6f) ? -1 : In(2.5f, 2.7f) ? 1 : In(3.5f, 3.7f) ? -1 : 0 };
                case "hold": return new CraftInput { Accel = 1, Steer = In(.5f, 2) ? 1 : 0 };
                case "correct": return new CraftInput { Accel = 1, Steer = t < .5f ? 0 : .35f * MathF.Sign(MathF.Sin(t * 9)) };
                case "panic": return new CraftInput { Accel = 1, Steer = t < .5f ? 0 : MathF.Sign(MathF.Sin(t * 13)), AirLeft = MathF.Sin(t * 13) < -.3f ? 1 : 0, AirRight = MathF.Sin(t * 13) > .3f ? 1 : 0 };
                case "feel": // tap, hold, release, air brake, reverse, correct, panic, brake, turbo
                    {
                        var i = new CraftInput { Accel = 1 }; if (In(.5f, .62f)) i.Steer = 1; if (In(1.5f, 1.62f)) i.Steer = -1; if (In(2.5f, 3.7f)) i.Steer = 1; if (In(4.7f, 5.9f)) { i.Steer = -1; i.AirLeft = 1; }
                        if (In(7, 8.4f)) i.Steer = .4f * MathF.Sign(MathF.Sin((t - 7) * 9)); if (In(9, 10.5f)) { i.Steer = MathF.Sign(MathF.Sin((t - 9) * 13)); if (i.Steer > 0) i.AirRight = 1; else i.AirLeft = 1; }
                        if (In(11.5f, 12.3f)) { i.Accel = 0; i.Brake = 1; } if (In(13.5f, 15)) { if (c.TurboTank < .5f) c.TurboTank = c.TurboCapacity; i.Turbo = true; } if (In(16, 16.1f)) i.Slam = true; return i;
                    }
                default: return null;
            }
        };
    }

    void Row(RaceSim sim, List<string> log)
    {
        var pane = V.Panes[0]; var c = pane.Craft; var cam = pane.Camera; var v = V.Visuals[c.Index]; var b = cam.GlobalBasis; var o = cam.GlobalPosition; var size = cam.GetViewport().GetVisibleRect().Size; var p = v.GlobalPosition;
        Vector2 q = default; float w = 0; if (!cam.IsPositionBehind(p)) { q = cam.UnprojectPosition(p); w = cam.UnprojectPosition(p + b.X * 1.95f).DistanceTo(cam.UnprojectPosition(p - b.X * 1.95f)); }
        var f = -b.Z; float yaw = Mathf.RadToDeg(Mathf.Atan2(-f.X, -f.Z)), pitch = Mathf.RadToDeg(Mathf.Asin(f.Y)), roll = Mathf.RadToDeg(Mathf.Atan2(b.X.Y, b.Y.Y)); var vb = v.GlobalBasis; float vroll = Mathf.RadToDeg(Mathf.Atan2(vb.X.Y, vb.Y.Y)), cyaw = Mathf.RadToDeg(Mathf.Atan2(-c.Fwd.X, -c.Fwd.Z));
        // Room between the lens and the road or sea, and between the lens and the nearest solid thing on the course.
        var r = sim.Course.Routes[c.RouteId]; var fr = r.At(r.Project(o.N(), c.S)); var d = o.N() - fr.Pos; float clear = fr.Kind == SurfaceKind.Water && sim.Water != null ? o.Y - sim.Water.Height(o.X, o.Z, sim.Time) : N.Vector3.Dot(d, fr.Up);
        foreach (var k in sim.Course.Obstacles) { float a = new Vector2(k.Pos.X - o.X, k.Pos.Z - o.Z).Length() - k.Radius; if (o.Y < k.Pos.Y + k.Height) clear = MathF.Min(clear, a); }
        _csv.AppendLine(string.Format(Inv, "{0:F4},{1:F4},{2:F4},{3:F4},{4:F4},{5:F4},{6:F4},{7:F3},{8:F3},{9:F5},{10:F5},{11:F5},{12:F2},{13:F1},{14},{15:F3},{16},{17:F3},{18:F3},{19:F4},{20},{21:F0},{22:F2},{23}", V.ShownClock, o.X, o.Y, o.Z, yaw, pitch, roll, cam.Fov, c.Speed, q.X / size.X, q.Y / size.Y, w / size.X, c.Lat, c.S, c.RouteId, c.Steer, c.Airborne ? 1 : 0, c.Height, vroll, cyaw, c.Place, c.Hull, clear, string.Join(' ', log))); log.Clear();
    }
}
