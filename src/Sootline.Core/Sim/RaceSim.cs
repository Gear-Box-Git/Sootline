using System.Numerics;
namespace Sootline.Core;

/// <summary>
/// The whole race, stepped at a fixed 60 Hz. No engine types, no wall clock, no System.Random: the same seed and
/// inputs always give the same race. Presentation reads Craft/Rockets/Water and drains Events after each Tick.
/// </summary>
public sealed partial class RaceSim
{
    public RaceConfig Config { get; }
    public Course Course { get; }
    public Craft[] Craft { get; }
    public List<Rocket> Rockets { get; } = [];
    public WaterField? Water { get; }
    public float[] PadTimers { get; }
    /// <summary>Events from the most recent Tick only.</summary>
    public List<RaceEvent> Events { get; } = new(64);
    public float Time { get; private set; }
    /// <summary>Race clock. Negative during the countdown.</summary>
    public float Clock => Time - Config.Countdown;
    public bool Started => Clock >= 0;
    public bool Over { get; private set; }
    public int Laps { get; }
    public float TopSpeed { get; }
    public int LeaderLap { get; private set; } = 1;
    public Rng Rng { get; }
    /// <summary>Craft indices, first place first.</summary>
    public int[] Order { get; }
    int _finished, _nextRocket; float _overTimer = -1;
    readonly float _raceLength;

    public RaceSim(RaceConfig cfg)
    {
        Config = cfg; Course = cfg.Course; Rng = new Rng(cfg.Seed);
        Laps = Course.Main.Closed ? (cfg.Laps > 0 ? cfg.Laps : Course.Laps) : 1;
        TopSpeed = Tuning.ClassSpeed[(int)cfg.Class];
        _raceLength = Course.Main.Closed ? Course.LapLength * Laps : Course.LapLength - StartLine - Course.Runoff;
        if (Course.Water != null) { Water = new WaterField(Course.Water); FindLee(); if (!Course.Main.Closed) LayOldSea(); }
        PadTimers = new float[Course.Pads.Length];
        Craft = new Craft[cfg.Entrants.Length]; Order = new int[Craft.Length];
        for (int i = 0; i < Craft.Length; i++) { Craft[i] = OnGrid(i); Order[i] = i; }
        _together = Mode == RaceMode.Elimination && Craft.Count(c => c.Player >= 0) > 1;
    }
    /// <summary>A craft in its grid slot, ready to go.</summary>
    Craft OnGrid(int i)
    {
        var e = Config.Entrants[i]; var g = Course.GridSlot(i);
        var c = new Craft
        {
            Index = i, PilotId = e.PilotId, Stats = e.Stats, Player = e.Player, Team = e.Team, HasMast = e.HasMast && Course.HasStorm,
            Pos = g.pos, Fwd = g.fwd, Up = Course.Main.At(g.s).Up, S = g.s, Lat = g.lat,
            Progress = Course.Main.Closed ? g.s - Course.LapLength : g.s - StartLine, Place = i + 1
        };
        c.TurboTank = c.TurboCapacity * (e.FullTurboStart ? 1f : .5f); c.Hull = c.HullCapacity; c.ShieldTank = c.ShieldCapacity;
        if (Config.Wait?.Craft == i) c.State = CraftState.Waiting;
        return c;
    }
    /// <summary>
    /// Back to the grid with the same objects, so everything that watches this race can stay attached. The result is
    /// the same as a new RaceSim with the same config.
    /// </summary>
    public void Restart()
    {
        Rng.Reset(Config.Seed); Water?.Reset(); Rockets.Clear(); Events.Clear(); Array.Clear(PadTimers);
        Time = 0; Over = false; LeaderLap = 1; _finished = _nextRocket = 0; _overTimer = -1; _outs = 0; _quiet = 0; _drills = 0; _grace = _sinceWinner = 0;
        _strikeWait = FirstStrike; _strikeTarget = -1; _strikeWarn = 0;
        for (int i = 0; i < Craft.Length; i++) { Craft[i].ResetTo(OnGrid(i)); Order[i] = i; }
    }
    /// <summary>Open courses start this far in, so the grid has road under it.</summary>
    public float StartLine => Course.Main.Closed ? 0 : 90f;
    /// <summary>Race distance in metres of main route, line to line.</summary>
    public float RaceLength => _raceLength;

    void Emit(Ev k, int a, int b = -1, float v = 0, Vector3 pos = default, int c = -1) => Events.Add(new(k, a, b, v, pos, c));

    /// <summary>Advances 1/60 s. inputs is indexed by craft.</summary>
    public void Tick(ReadOnlySpan<CraftInput> inputs)
    {
        const float dt = Tuning.Dt;
        Events.Clear();
        float before = Clock; Time += dt;
        for (int b = 3; b >= 1; b--) if (before < -b && Clock >= -b) Emit(Ev.CountdownBeep, -1, v: b);
        if (before < 0 && Clock >= 0) Emit(Ev.Go, -1);
        Water?.Step(dt);
        for (int i = 0; i < Craft.Length; i++) { Craft[i].Input = Started ? Clean(inputs[i]) : default; }
        if (Started)
        {
            foreach (var c in Craft) StepCraft(c, dt);
            Collide();
            for (int i = 0; i < PadTimers.Length; i++) PadTimers[i] = MathF.Max(0, PadTimers[i] - dt);
            if (Config.Weapons) { foreach (var c in Craft) Combat(c, dt); StepRockets(dt); if (Config.Drill >= 0) StepDrill(Craft[Config.Drill], dt); }
            if (Course.HasStorm && Config.Weapons) StepStorm(dt);
            if (Config.Weapons && Course.Vents.Length > 0) StepVents();
        }
        if (Started && Config.Wait is { } w && Craft[w.Craft].State == CraftState.Waiting) StepWait(w);
        Rank();
        if (Mode == RaceMode.Elimination) StepElimination(dt);
        CheckOver(dt);
    }
    RaceMode Mode => Config.Mode;
    /// <summary>Axes back inside their range. A broken pad or driver can send anything, and one NaN would spread through the whole race.</summary>
    static CraftInput Clean(CraftInput i)
    {
        i.Steer = Axis(i.Steer, -1); i.Accel = Axis(i.Accel, 0); i.Brake = Axis(i.Brake, 0); i.AirLeft = Axis(i.AirLeft, 0); i.AirRight = Axis(i.AirRight, 0); return i;
        static float Axis(float v, float low) => float.IsNaN(v) ? 0 : Math.Clamp(v, low, 1);
    }

    // ---------------------------------------------------------------- movement
    void StepCraft(Craft c, float dt)
    {
        if (c.State is CraftState.Eliminated or CraftState.Waiting) return;
        c.StateTime += dt;
        var inp = c.Input;
        if (c.State == CraftState.Wrecked)
        {
            inp = default;
            if (c.StateTime >= Tuning.WreckTime) Rejoin(c, Ev.Rejoined);
        }
        else if (c.State == CraftState.Spinning)
        {
            inp = new CraftInput { Accel = .25f };
            c.SpinAngle += dt * 11f * (1 - c.StateTime / Tuning.ChargeBurstSpin);
            if (c.StateTime >= Tuning.ChargeBurstSpin) { c.State = CraftState.Racing; c.SpinAngle = 0; c.Protect = Tuning.ProtectTime; }
        }
        c.Surge = c.HitSlow > 0 || c.State != CraftState.Racing ? 0 : MathF.Max(0, c.Surge - dt); c.VentRest = MathF.Max(0, c.VentRest - dt);
        c.HitSlow = MathF.Max(0, c.HitSlow - dt); c.Protect = MathF.Max(0, c.Protect - dt); c.WaterSlow = MathF.Max(0, c.WaterSlow - dt);
        c.Wobble = MathX.Damp(c.Wobble, 0, 2.6f, dt); c.ShoveTime = MathF.Max(0, c.ShoveTime - dt);

        var route = Course.Routes[c.RouteId];
        var f = route.At(c.S);
        // Under a gap between two decks at sea there is still the sea.
        bool water = Water != null && (f.Kind == SurfaceKind.Water || f.Kind == SurfaceKind.Gap && f.Zone == Place.Sump);
        float top = TopSpeed * c.Stats.TopSpeed;

        // Steering
        float steerIn = Math.Clamp(inp.Steer, -1, 1);
        c.Steer = MathX.Damp(c.Steer, steerIn, MathF.Abs(steerIn) > MathF.Abs(c.Steer) ? Tuning.SteerRate : Tuning.SteerReturn, dt);
        float ab = MathX.Clamp01(inp.AirRight) - MathX.Clamp01(inp.AirLeft);
        float both = MathF.Min(MathX.Clamp01(inp.AirRight), MathX.Clamp01(inp.AirLeft));
        float yaw = c.Steer * Handling.Yaw(c.Speed) * MathF.Sqrt(c.Stats.Grip) + ab * Tuning.AirBrakeYaw * MathX.Clamp01(c.Speed / 25f);
        if (c.Airborne) yaw *= .55f;
        if (c.Speed < 6) yaw *= c.Speed / 6;
        yaw += c.Wobble * .5f * MathF.Sin(Time * 17f + c.Index * 2);
        c.Fwd = MathX.Rotate(c.Fwd, c.Up, -yaw * dt);

        // Surface under the craft
        Vector3 n; float h;
        if (water) { (h, n) = Water!.Ride(c.Pos, c.Fwd, Time); h = c.Pos.Y - h; }
        else { n = f.Up; h = Vector3.Dot(c.Pos - f.Pos, f.Up); }
        if (f.Kind == SurfaceKind.Gap && !water) h = 99;
        bool grounded = h < (water ? Tuning.WaterRange : Tuning.HoverRange) && h > -4f;

        float vn = Vector3.Dot(c.Vel, n);
        if (grounded)
        {
            float a;
            if (water)
            {
                // Water pushes up but never pulls down, so crests throw the craft.
                a = h < Tuning.HoverHeight ? Tuning.HoverSpring * .8f * (Tuning.HoverHeight - h) - (vn < 0 ? Tuning.HoverDamp * .8f * vn : 5f * vn) : -Tuning.Gravity * .8f;
                // A fast drop starts braking at first touch and never brakes harder than this, so landings are long and soft.
                if (vn < 0 && h >= Tuning.HoverHeight) a = MathF.Max(a, vn * vn / (2 * MathF.Max(.5f, h - .5f)) - Tuning.Gravity);
                a = MathF.Min(a, Tuning.LandingForce);
            }
            else a = MathF.Max(Tuning.HoverSpring * (Tuning.HoverHeight - h) - Tuning.HoverDamp * vn, -Tuning.HoverPull - Tuning.Gravity);
            c.Vel += n * (a * dt);
            if (water && c.Vel.Y > Tuning.MaxLaunch) c.Vel.Y = MathX.Damp(c.Vel.Y, Tuning.MaxLaunch, 14f, dt);
            if (h < .3f) { c.Pos += n * (.3f - h); vn = Vector3.Dot(c.Vel, n); if (vn < 0 && !water) c.Vel -= n * vn; }
            c.Vel += MathX.Flatten(-Vector3.UnitY, n) * (Tuning.Gravity * .3f * dt);
            if (c.Airborne)
            {
                if (c.AirTime > .25f) Emit(Ev.Landed, c.Index, v: c.AirTime, pos: c.Pos);
                c.Airborne = false; c.AirTime = 0;
            }
        }
        else
        {
            c.Vel -= Vector3.UnitY * (Tuning.Gravity * dt);
            c.AirTime += dt;
            if (!c.Airborne && c.AirTime > .1f) { c.Airborne = true; Emit(Ev.Launched, c.Index, pos: c.Pos); }
        }
        c.Height = h;
        c.Up = MathX.SafeNormalize(MathX.Damp(c.Up, grounded ? n : Vector3.UnitY, grounded ? (water ? 7f : 14f) : 1.4f, dt), Vector3.UnitY);
        c.Fwd = MathX.SafeNormalize(MathX.Flatten(c.Fwd, c.Up), f.Fwd);

        // Drive
        var right = Vector3.Cross(c.Fwd, c.Up);
        float vf = Vector3.Dot(c.Vel, c.Fwd), vs = Vector3.Dot(c.Vel, right), vu = Vector3.Dot(c.Vel, c.Up);
        c.TurboOn = false;
        if (inp.Turbo && c.TurboTank > 0 && c.State == CraftState.Racing && c.HitSlow <= 0)
        {
            if (!c.TurboWas) Emit(Ev.TurboOn, c.Index, pos: c.Pos);
            c.TurboOn = true; c.TurboTank -= dt;
            if (c.TurboTank <= 0) { c.TurboTank = 0; Emit(Ev.TurboEmpty, c.Index); }
        }
        c.TurboWas = c.TurboOn;
        c.Draft = MathX.Damp(c.Draft, DraftFor(c), 2.5f, dt);
        float mult = 1 + (c.TurboOn ? Tuning.TurboBoost : c.Surge > 0 ? Tuning.SurgeBoost : 0) + (c.Charged ? Tuning.ChargeBoost : 0) + c.Draft * Tuning.DraftBoost + (c.Airborne && water ? Tuning.AirBoost : 0);
        float cap = top * mult;
        if (c.HitSlow > 0) cap *= Tuning.HitSpeedCap;
        if (c.WaterSlow > 0) cap *= Tuning.MissedGateCap;
        if (c.State == CraftState.Spinning) cap *= .35f;
        float acc = Tuning.Accel * c.Stats.Accel + (c.Boosting ? Tuning.TurboAccel : 0);
        // Open courses have a run-off to stop on; loops just ease away.
        if (c.Finished || c.Salvage && !Course.Main.Closed && c.Progress > _raceLength) cap *= Course.Main.Closed ? .8f : .8f * MathX.Clamp01((Course.LapLength - 40 - c.S) / MathF.Max(1, Course.Runoff - 40));
        if (vf < cap) vf = MathF.Min(cap, vf + acc * MathX.Clamp01(inp.Accel) * Math.Clamp((1 - vf / cap) * 5f, .06f, 1f) * dt);
        else vf = MathX.Damp(vf, cap, c.HitSlow > 0 || c.WaterSlow > 0 ? 3.2f : .9f, dt);
        if (inp.Accel < .1f) vf = MathX.Damp(vf, 0, c.State == CraftState.Wrecked ? .55f : Tuning.CoastDrag, dt);
        if (inp.Brake > .05f) vf = vf > 0 ? MathF.Max(0, vf - Tuning.BrakeDecel * inp.Brake * dt) : MathF.Max(-12, vf - 18 * inp.Brake * dt);
        if (c.Speed > 30) vf -= (MathF.Abs(ab) * Tuning.AirBrakeDrag + both * Tuning.BothAirBrakeDrag) * dt;
        if (water && grounded && vf > 0) vf -= vf * Tuning.WaterDrag * dt * 1.0f;
        float grip = (c.Airborne ? Tuning.GripAir : MathX.Lerp(Tuning.Grip, Tuning.GripAirBrake, MathF.Abs(ab))) * c.Stats.Grip * (water ? .8f : 1f);
        if (c.ShoveTime > 0) grip *= .35f;
        float vs2 = MathX.Damp(vs, 0, grip, dt);
        if (vf > 10 && inp.Accel > .1f) vf += (MathF.Sqrt(vf * vf + (vs * vs - vs2 * vs2)) - vf) * Tuning.GripKeep;
        c.Vel = c.Fwd * vf + right * vs2 + c.Up * vu;
        if (c.Vel.LengthSquared() > 240 * 240) c.Vel = Vector3.Normalize(c.Vel) * 240;
        c.Pos += c.Vel * dt;
        c.ForwardSpeed = vf; c.Speed = c.Vel.Length();

        Locate(c, dt);
        if (water && c.State != CraftState.Eliminated)
        {
            var (phase, set) = Rollers(c.RouteId, c.S, c.Lat, c.Pos);
            if (!c.Airborne && h < 2.4f) Water!.StampWake(c.Pos, c.Vel, phase, dt, set);
            // Rollers are broad and slow, so each craft works on them every fourth tick. The jets press on the water in a leap too, or crests would stop growing as soon as they throw craft.
            var v = new Vector2(c.Vel.X, c.Vel.Z); float sp = v.Length(); int turn = (int)MathF.Round(Time * Tuning.TickRate) + c.Index;
            if (turn % 4 == 0 && sp > 12 && h < 12) Water!.StampRoller(new(c.Pos.X, c.Pos.Z), v / sp, phase, PhasePerMetre(c.RouteId) * MathF.Sign(Vector3.Dot(c.Vel, f.Fwd)), set * Tuning.RollerHeight[Course.Main.Closed ? Water.SwellLevel : ^1], sp * dt * 4, Tuning.RollerTake * MathF.Min(1.25f, sp / 70f));
        }
        if (water) HitWaterWalls(c);
    }

    /// <summary>Place in the roller pattern. A whole number of crests fits a lap, so every lap builds on the last.
    /// Crests lean and bow across the course, and come in sets with calmer water between, so there is time to line up.</summary>
    (float phase, float set) Rollers(int route, float s, float lat, Vector3 pos)
    {
        float L = Course.LapLength, u = MathX.Tau * Course.Routes[route].ToMain(s) / L;
        float phase = u * MathF.Max(1, MathF.Round(L / Tuning.RollerLength)) + 1.1f * MathF.Sin(u * 5) + lat * .02f * MathF.Sin(u * 3 + 1);
        float sets = MathF.Max(1, MathF.Round(L / Tuning.RollerSets)), set = MathX.Lerp(Tuning.RollerCalm, 1, MathX.SmoothStep(.15f, .6f, .5f + .5f * MathF.Sin(u * sets)));
        set *= _bendLee[Math.Clamp((int)(Course.Routes[route].ToMain(s) / Course.Main.SampleStep), 0, _bendLee.Length - 1)];
        foreach (var p in _lee) set *= MathX.SmoothStep(Tuning.LeeFlat, Tuning.LeeFull, Vector2.Distance(p, new(pos.X, pos.Z)));
        foreach (var p in _wreckLee) set *= MathX.Lerp(Tuning.WreckLee, 1, MathX.SmoothStep(Tuning.LeeFlat, Tuning.LeeFull, Vector2.Distance(p, new(pos.X, pos.Z))));
        return (phase, set);
    }
    float PhasePerMetre(int route) { var r = Course.Routes[route]; float L = Course.LapLength; return MathX.Tau * MathF.Max(1, MathF.Round(L / Tuning.RollerLength)) / L * (r.IsMain ? 1 : (r.MainEnd - r.MainStart) / r.Length); }

    /// <summary>Where a road begins or ends at the water. A hill of water there would hide the ramp or throw craft at it.</summary>
    readonly List<Vector2> _lee = [];
    /// <summary>The last stretch before each long wreck. Lower hills there leave time to land and steer round its bow.</summary>
    readonly List<Vector2> _wreckLee = []; float _seaFrom;
    /// <summary>For each sample of the main route, the share of a roller's height its bend leaves. A craft in the air cannot turn, so tight bends have lower hills.</summary>
    float[] _bendLee = [];
    void FindLee()
    {
        var m = Course.Main; int n = m.Samples.Length, reach = (int)(80 / m.SampleStep); _bendLee = new float[n];
        for (int i = 0; i < n; i++)
        {
            float bend = 0; for (int j = -reach; j <= reach; j++) bend += MathF.Abs(m.Samples[m.Closed ? (i + j + n) % n : Math.Clamp(i + j, 0, n - 1)].Curvature);
            _bendLee[i] = MathX.Lerp(1, Tuning.BendLee, MathX.SmoothStep(.0032f, .0068f, bend / (2 * reach + 1)));
        }
        foreach (var r in Course.Routes) for (int i = 1; i < r.Samples.Length; i++)
                if (r.Samples[i].Kind != r.Samples[i - 1].Kind && (r.Samples[i].Kind, r.Samples[i - 1].Kind) is (SurfaceKind.Road, SurfaceKind.Water) or (SurfaceKind.Water, SurfaceKind.Road)) _lee.Add(new(r.Samples[i].Pos.X, r.Samples[i].Pos.Z));
        for (int k = 0; k < Course.Obstacles.Length; k++)
        {
            var o = Course.Obstacles[k]; if (o.Look != "hull" || k > 0 && Course.Obstacles[k - 1] is { Look: "hull" } q && Vector3.Distance(q.Pos, o.Pos) < 40) continue;
            var f = Course.Main.At(Course.Main.ProjectGlobal(o.Pos) - 75); _wreckLee.Add(new(f.Pos.X, f.Pos.Z));
        }
    }
    /// <summary>A course without laps is driven once, so its sea starts with what earlier races left: nearly flat at the slipway and full-grown at the finish.</summary>
    void LayOldSea()
    {
        const float step = Tuning.RollerBlur * .7f; var m = Course.Main; float from = -1;
        for (int i = 0; i < m.Samples.Length && from < 0; i++) if (m.Samples[i].Kind == SurfaceKind.Water) from = i * m.SampleStep;
        if (from < 0) return;
        _seaFrom = from;
        for (float s = from; s < m.Length; s += step)
        {
            var f = m.At(s); if (f.Kind != SurfaceKind.Water) continue; float grown = MathX.Lerp(.1f, .85f, MathX.Clamp01((s - from) / (m.Length - from) * 1.25f)), side = MathF.Max(0, f.Half - Tuning.RollerWide);
            for (float lat = -side; lat <= side + .1f; lat += MathF.Max(8, side)) { var p = f.Pos + f.Right * lat; var (phase, set) = Rollers(0, s, lat, p); Water!.StampRoller(new(p.X, p.Z), Vector2.Normalize(new(f.Fwd.X, f.Fwd.Z)), phase, PhasePerMetre(0), set * grown * Tuning.RollerHeight[^1], step, 1.2f); }
        }
        Water!.Lay();
    }

    float DraftFor(Craft c)
    {
        float best = 0;
        if (c.Speed < 40) return 0;
        foreach (var o in Craft)
        {
            if (o == c || !o.Active || o.Speed < 40) continue;
            var d = o.Pos - c.Pos; float a = Vector3.Dot(d, c.Fwd);
            if (a < 5 || a > Tuning.DraftLength) continue;
            float side = (d - c.Fwd * a).Length();
            if (side < 3.5f) best = MathF.Max(best, 1 - a / Tuning.DraftLength * .5f);
        }
        return best;
    }

    /// <summary>Works out where the craft is, applies walls, switches routes and counts laps.</summary>
    void Locate(Craft c, float dt)
    {
        var main = Course.Main; float L = Course.LapLength;
        var r = Course.Routes[c.RouteId];
        c.S = r.Project(c.Pos, c.S);
        var f = r.At(c.S);
        c.Lat = Vector3.Dot(c.Pos - f.Pos, f.Right);
        float limit = f.Half - Tuning.CraftRadius; bool far = false;

        if (!r.IsMain && (c.S >= r.Length - 1 || c.S <= 0))
        {
            float s = main.Project(c.Pos, r.ToMain(c.S)); c.RouteId = 0; c.S = s; r = main; f = main.At(s);
            c.Lat = Vector3.Dot(c.Pos - f.Pos, f.Right); limit = f.Half - Tuning.CraftRadius;
        }
        if (MathF.Abs(c.Lat) > limit && TrySwitchRoute(c)) { r = Course.Routes[c.RouteId]; f = r.At(c.S); c.Lat = Vector3.Dot(c.Pos - f.Pos, f.Right); limit = f.Half - Tuning.CraftRadius; }
        if (MathF.Abs(c.Lat) > limit)
        {
            float side = MathF.Sign(c.Lat);
            if (f.Kind == SurfaceKind.Water)
            {
                // Open water has no wall: weed and wreckage drag you until you turn back.
                float over = MathF.Abs(c.Lat) - limit; far = over > Tuning.OffCourseSea && Vector3.Dot(c.Vel, f.Right) * side > -3; // coming back by itself is not lost
                c.Vel -= f.Right * (side * MathF.Min(60, 12 + over * 3f) * dt);
                c.WaterSlow = MathF.Max(c.WaterSlow, .15f);
                if (over > 40) { c.Pos -= f.Right * (side * (over - 40)); }
            }
            else
            {
                c.Pos -= f.Right * (c.Lat - side * limit); c.Lat = side * limit;
                float into = Vector3.Dot(c.Vel, f.Right) * side;
                // Over a gap there is no wall to see. The craft is held in line for the landing, at no cost.
                if (into > 0 && f.Kind == SurfaceKind.Gap) c.Vel -= f.Right * (side * into);
                else if (into > 0)
                {
                    c.Vel -= f.Right * (side * into * (1 + Tuning.WallBounce));
                    float scrub = MathX.Clamp01(into / 45f);
                    var fw = f.Fwd * Vector3.Dot(c.Vel, f.Fwd);
                    c.Vel -= fw * (scrub * Tuning.WallScrub + Tuning.WallGrind * dt);
                    // Glance off: nose swings back along the wall so contact is never sticky.
                    float want = Vector3.Dot(c.Fwd, f.Right) * side;
                    if (want > 0) c.Fwd = MathX.SafeNormalize(c.Fwd - f.Right * (side * want * .5f), f.Fwd);
                    if (into > 1.5f) Emit(Ev.WallHit, c.Index, v: MathX.Clamp01(into / 30f), pos: c.Pos + f.Right * (side * Tuning.CraftRadius));
                    IntoWall(c, into);
                }
            }
        }
        for (int k = 0; k < Course.Obstacles.Length; k++)
        {
            var o = Course.Obstacles[k]; var at = o.Pos;
            // A row of hull sections is one straight-sided wreck, not a string of drums: measure from the line that joins them.
            if (k > 0 && o.Look == "hull" && Course.Obstacles[k - 1] is { Look: "hull" } q && Vector3.DistanceSquared(q.Pos, o.Pos) < o.Radius * o.Radius * 4.84f)
            { var ab = q.Pos - o.Pos; at += ab * MathX.Clamp01(((c.Pos.X - o.Pos.X) * ab.X + (c.Pos.Z - o.Pos.Z) * ab.Z) / MathF.Max(.01f, ab.X * ab.X + ab.Z * ab.Z)); }
            float dx = c.Pos.X - at.X, dz = c.Pos.Z - at.Z, rr = o.Radius + Tuning.CraftRadius;
            float d2 = dx * dx + dz * dz;
            if (d2 > rr * rr || d2 < 1e-4f || c.Pos.Y > o.Pos.Y + o.Height || c.Pos.Y < o.Pos.Y - 12) continue;
            float d = MathF.Sqrt(d2); var nn = new Vector3(dx / d, 0, dz / d);
            c.Pos += nn * (rr - d); float into = -Vector3.Dot(c.Vel, nn);
            if (into > 0)
            {
                c.Vel += nn * (into * 1.3f); c.Vel *= 1 - .5f * MathX.Clamp01(into / 60f);
                Emit(Ev.WallHit, c.Index, v: MathX.Clamp01(into / 40f), pos: c.Pos - nn * Tuning.CraftRadius); IntoWall(c, into);
            }
        }

        // Progress
        float now = r.ToMain(c.S);
        float delta;
        if (main.Closed) delta = MathX.LoopDelta(MathX.Wrap((float)c.Progress, L), now, L);
        else delta = now - StartLine - (float)c.Progress;
        double prev = c.Progress;
        c.Progress += delta;
        if (!c.Finished && !c.Out)
        {
            if (main.Closed)
            {
                int lap = c.Progress < 0 ? 0 : (int)(c.Progress / L) + 1;
                while (lap > c.Lap)
                {
                    // Sub-tick crossing time keeps close finishes honest.
                    double line = c.Lap * (double)L;
                    float at = Clock - (delta > 1e-4f ? (float)((c.Progress - line) / delta) * Tuning.Dt : 0);
                    c.Lap++;
                    if (c.Lap > 1)
                    {
                        c.LastLap = at - c.LapStart; c.BestLap = MathF.Min(c.BestLap, c.LastLap);
                        Emit(Ev.LapDone, c.Index, v: c.LastLap, pos: c.Pos);
                    }
                    c.LapStart = at;
                    if (c.Lap > Laps) { c.Lap = Laps; Finish(c, at); break; }
                    if (c.Lap > 1) c.TurboTank = c.TurboCapacity;
                    if (c.Lap == Laps && Laps > 1) Emit(Ev.FinalLap, c.Index);
                }
            }
            else
            {
                if (c.Lap == 0 && c.Progress >= 0) { c.Lap = 1; c.LapStart = Clock; }
                // Long courses refill turbo at every quarter, standing in for laps.
                if (c.Lap >= 1)
                {
                    int q = (int)(c.Progress / (_raceLength / 4)), pq = (int)(Math.Max(0, prev) / (_raceLength / 4));
                    if (q > pq && q is > 0 and < 4 && q > c.Quarter) { c.Quarter = q; c.TurboTank = c.TurboCapacity; Emit(Ev.LapDone, c.Index, v: Clock, pos: c.Pos); }
                }
                if (c.Progress >= _raceLength) Finish(c, Clock - (delta > 1e-4f ? (float)((c.Progress - _raceLength) / delta) * Tuning.Dt : 0));
            }
        }

        // Buoy gates
        if (Course.Gates.Length > 0 && c.RouteId == 0 && delta > 0 && delta < 20)
            for (int i = 0; i < Course.Gates.Length; i++)
            {
                var g = Course.Gates[i];
                float d = main.Closed ? MathX.LoopDelta(g.S, now, L) : now - g.S;
                if (d < 0 || d >= delta) continue;
                // Gates level with each other are a choice of lines: going through any of them counts, and only one event is sent.
                int last = i; bool through = MathF.Abs(c.Lat - g.Lat) <= g.HalfGap;
                while (last + 1 < Course.Gates.Length && Course.Gates[last + 1].S - g.S < 1)
                {
                    var o = Course.Gates[++last];
                    if (!through && MathF.Abs(c.Lat - o.Lat) <= o.HalfGap) { through = true; i = last; }
                }
                c.NextGate = (last + 1) % Course.Gates.Length;
                if (through) Emit(Ev.GatePassed, c.Index, v: i, pos: c.Pos);
                else if (!c.Finished && !c.Salvage) { c.GatesMissed++; c.WaterSlow = Tuning.MissedGateSlow; Emit(Ev.GateMissed, c.Index, v: i, pos: c.Pos); }
                i = last;
            }

        // Rescue
        bool lost = c.Pos.Y < f.Pos.Y - Tuning.OffCourseDrop || !float.IsFinite(c.Pos.X + c.Pos.Y + c.Pos.Z) || (f.Kind == SurfaceKind.Road && c.Height < -4f);
        bool wrongWay = Vector3.Dot(c.Fwd, f.Fwd) < -.3f;
        bool trying = c.State == CraftState.Racing && (far || c.Input.Accel > .3f && (c.Speed < 7 || wrongWay && (c.Speed < 30 || Vector3.Dot(c.Vel, f.Fwd) < 0)));
        c.StuckTime = trying ? c.StuckTime + dt : MathF.Max(0, c.StuckTime - dt * 2);
        if (lost || c.StuckTime > Tuning.ResetTime)
        {
            // A wreck or a spin runs its full time, also when it ends at the bottom of a jump.
            if (c.State is CraftState.Wrecked or CraftState.Spinning) { SetDown(c, 0); Emit(Ev.Reset, c.Index, pos: c.Pos); } else Rejoin(c, Ev.Reset);
        }
    }

    bool TrySwitchRoute(Craft c)
    {
        var cur = Course.Routes[c.RouteId]; float mainS = cur.ToMain(c.S);
        foreach (var r in Course.Routes)
        {
            if (r == cur || Config.Class < r.MinClass) continue;
            float hint;
            if (r.IsMain) hint = mainS;
            else
            {
                float rel = Course.Main.Closed ? MathX.LoopDelta(r.MainStart, mainS, Course.LapLength) : mainS - r.MainStart;
                if (rel < -5 || rel > r.MainEnd - r.MainStart + 5) continue;
                hint = r.FromMain(r.MainStart + rel);
            }
            float s = r.Project(c.Pos, hint);
            if (!r.IsMain && (s <= 0 || s >= r.Length - 2)) continue;
            var f = r.At(s); var d = c.Pos - f.Pos;
            float h = Vector3.Dot(d, f.Up);
            if (MathF.Abs(Vector3.Dot(d, f.Right)) > f.Half - Tuning.CraftRadius * .5f || h < -3.5f || h > (r.IsMain ? 40 : 14)) continue;
            c.RouteId = r.Id; c.S = s; return true;
        }
        return false;
    }

    /// <summary>Back on the main road where its progress says, facing the right way at this share of top speed.</summary>
    void SetDown(Craft c, float speed)
    {
        float L = Course.LapLength;
        float s = Course.Main.Closed ? MathX.Wrap((float)c.Progress, L) : MathF.Max(5, (float)c.Progress + StartLine);
        // Never put someone back over a jump, nor so close before one that they cannot clear it.
        for (int k = 0; k < 60 && GapWithin(s, Tuning.JumpRunUp); k++) s -= 6;
        var f = Course.Main.At(s);
        c.RouteId = 0; c.S = s; c.Lat = 0; c.Pos = f.Pos + f.Up * Tuning.HoverHeight; c.Fwd = f.Fwd; c.Up = f.Up;
        if (f.Kind == SurfaceKind.Water && Water != null)
        {
            // Rejoin inside the nearest gate line rather than on top of an obstacle.
            c.Pos.Y = Water.Height(c.Pos.X, c.Pos.Z, Time) + Tuning.HoverHeight;
        }
        foreach (var o in Course.Obstacles)
            if (Vector2.Distance(new(o.Pos.X, o.Pos.Z), new(c.Pos.X, c.Pos.Z)) < o.Radius + 6) c.Pos += f.Right * (o.Radius + 8);
        c.Vel = f.Fwd * TopSpeed * speed; c.StuckTime = 0; c.Airborne = false; c.AirTime = 0; c.ShoveTime = 0; c.WaterSlow = 0;
    }
    bool GapWithin(float s, float ahead) { for (float d = 0; d <= ahead; d += Route.Step) if (Course.Main.At(s + d).Kind == SurfaceKind.Gap) return true; return false; }

    void Rejoin(Craft c, Ev why)
    {
        SetDown(c, .55f);
        c.State = c.Finished ? CraftState.Finished : CraftState.Racing; c.StateTime = 0; c.SpinAngle = 0; c.Protect = Tuning.ProtectTime; c.HitSlow = 0;
        if (c.Hull <= 0) c.Hull = c.HullCapacity;
        Emit(why, c.Index, pos: c.Pos);
    }

    /// <summary>Lets the craft that was held back join in once its quarry has come far enough. It takes the emptiest stretch near the lead asked for.</summary>
    void StepWait(HoldBack w)
    {
        var q = Craft[w.Quarry]; if (q.Finished || q.Progress < w.AppearAt * _raceLength) return;
        var c = Craft[w.Craft]; if (!DropIn(c, q, w.Lead)) return; // Only road over a jump ahead: try again next tick.
        double gone = c.Progress; c.Lap = Course.Main.Closed ? (int)(gone / Course.LapLength) + 1 : 1; c.Quarter = Course.Main.Closed ? 0 : (int)(gone / (_raceLength / 4));
        c.LapStart = Clock; c.TurboTank = c.TurboCapacity;
        for (int i = 0; i < Course.Gates.Length; i++) if (Course.Gates[i].S > c.S) { c.NextGate = i; break; }
        for (int i = 0; i < w.Shots; i++) c.TryLoad(i == 0 ? PadKind.Hound : PadKind.Slug);
        Emit(Ev.Arrived, c.Index, w.Quarry, pos: c.Pos);
    }
    /// <summary>Sets a craft down rolling and protected on the emptiest stretch near lead metres ahead of another. False if there is only a jump there.</summary>
    bool DropIn(Craft c, Craft q, float lead)
    {
        float from = MathX.Wrap((float)q.Progress + StartLine, Course.LapLength), best = -1; TrackFrame at = default;
        for (int k = 0; k < 5 && best < 14; k++)
            for (int j = 0; j < 5; j++)
            {
                float s = from + lead + k * 12; s = Course.Main.Closed ? MathX.Wrap(s, Course.LapLength) : MathF.Min(s, StartLine + _raceLength - 60);
                var f = Course.Main.At(s); if (f.Kind == SurfaceKind.Gap) continue;
                // Middle first, then further out on either side.
                float lat = (j + 1) / 2 * (j % 2 == 0 ? -1 : 1) * MathF.Min(6, f.Half * .3f), room = 999; var p = f.Pos + f.Right * lat;
                foreach (var o in Craft) if (o != c && o.State is not (CraftState.Waiting or CraftState.Eliminated)) room = MathF.Min(room, Vector3.Distance(o.Pos, p));
                foreach (var o in Course.Obstacles) room = MathF.Min(room, Vector2.Distance(new(o.Pos.X, o.Pos.Z), new(p.X, p.Z)) - o.Radius);
                if (room > best + .1f) { best = room; at = f; c.S = s; c.Lat = lat; c.Pos = p + f.Up * Tuning.HoverHeight; }
            }
        if (best < 0) return false;
        if (at.Kind == SurfaceKind.Water && Water != null) c.Pos.Y = Water.Height(c.Pos.X, c.Pos.Z, Time) + Tuning.HoverHeight;
        c.State = CraftState.Racing; c.StateTime = 0; c.RouteId = 0; c.Fwd = at.Fwd; c.Up = at.Up; c.Vel = at.Fwd * TopSpeed * .92f; c.Speed = c.ForwardSpeed = TopSpeed * .92f;
        c.Progress = Course.Main.Closed ? q.Progress + MathX.LoopDelta(from, c.S, Course.LapLength) : c.S - StartLine; c.Protect = Tuning.ProtectTime; return true;
    }

    void Collide()
    {
        for (int i = 0; i < Craft.Length; i++) for (int j = i + 1; j < Craft.Length; j++)
            {
                Craft a = Craft[i], b = Craft[j];
                if (a.Finished || b.Finished || a.State is CraftState.Eliminated or CraftState.Wrecked or CraftState.Waiting || b.State is CraftState.Eliminated or CraftState.Wrecked or CraftState.Waiting) continue;
                var d = b.Pos - a.Pos; float rr = Tuning.CraftRadius * 2, l2 = d.LengthSquared();
                if (l2 > rr * rr || l2 < 1e-6f) continue;
                float l = MathF.Sqrt(l2); var n = d / l; float pen = rr - l;
                // Salvage gives way: it cannot block or push a craft that is still in the running, only slam it.
                float ma = a.Salvage == b.Salvage ? .5f : a.Salvage ? 1 : 0, mb = 1 - ma;
                a.Pos -= n * pen * ma; b.Pos += n * pen * mb;
                float rel = Vector3.Dot(b.Vel - a.Vel, n);
                if (rel < 0)
                {
                    var imp = n * (rel * Tuning.CraftMassPush * 2.3f); a.Vel += imp * ma; b.Vel -= imp * mb;
                    if (rel < -2) Emit(Ev.Bump, i, j, MathX.Clamp01(-rel / 25f), (a.Pos + b.Pos) * .5f);
                }
            }
    }

    // ---------------------------------------------------------------- order and results
    void Finish(Craft c, float at)
    {
        c.Finished = true; c.State = CraftState.Finished; c.FinishTime = at; c.FinishedCharged = c.Charged; c.Charged = false; c.TurboOn = false; c.ShieldUp = false; c.SpinAngle = 0;
        _finished++; Emit(Ev.Finished, c.Index, v: at, pos: c.Pos);
    }

    void Rank()
    {
        for (int i = 1; i < Order.Length; i++)
            for (int j = i; j > 0 && Ahead(Craft[Order[j]], Craft[Order[j - 1]]); j--) (Order[j], Order[j - 1]) = (Order[j - 1], Order[j]);
        for (int i = 0; i < Order.Length; i++)
        {
            var c = Craft[Order[i]];
            if (c.Place > i + 1 && Started && Clock > 2 && c.Player >= 0) Emit(Ev.Overtake, c.Index, i + 1 < Order.Length ? Order[i + 1] : -1);
            c.Place = i + 1;
        }
        int lap = Math.Max(1, Craft[Order[0]].Lap);
        if (!Course.Main.Closed) lap = 1 + Craft[Order[0]].Quarter * 2 / 3;
        LeaderLap = lap;
        // Without laps the sea grows with the way the leader has come over it.
        if (Water != null) Water.SetLeaderLap(Course.Main.Closed ? lap : 1 + (int)(2.99f * MathX.Clamp01(((float)Craft[Order[0]].Progress + StartLine - _seaFrom) / (_raceLength + StartLine - _seaFrom) * 1.4f)));
    }
    static bool Ahead(Craft a, Craft b)
    {
        if (a.Finished != b.Finished) return a.Finished;
        if (a.Finished) return a.FinishTime < b.FinishTime;
        bool ae = a.Out, be = b.Out;
        if (ae != be) return be;
        if (ae) return a.OutTime > b.OutTime;
        return a.Progress > b.Progress;
    }

    int _outs;
    /// <summary>True when friends share a knockout race. Then the rhythm is quicker, and a player who goes out comes back as salvage.</summary>
    bool _together;
    /// <summary>How far the leader must be for the next craft to go out. Every lap for one player alone, three times a lap after the first when friends share the race. A single lap or run goes by shares of the distance.</summary>
    float OutMark(int k)
    {
        float at = Course.Main.Closed && Laps > 1 ? Course.LapLength * (_together ? 1 + k / 3f : k + 1) : _raceLength * (_together ? (k + 1) / 8f : k < 2 ? .5f + k * .25f : 1);
        return at < _raceLength - 1 ? at : float.PositiveInfinity;
    }
    /// <summary>Who goes out next as things stand, or -1, and how many metres the leader has left until then.</summary>
    public (int craft, float metres) NextOut
    {
        get
        {
            if (Mode != RaceMode.Elimination || _finished > 0 || float.IsInfinity(OutMark(_outs))) return (-1, 0);
            int last = LastIn(); return last < 0 ? (-1, 0) : (last, MathF.Max(0, OutMark(_outs) - (float)Craft[Order[0]].Progress));
        }
    }
    /// <summary>The last craft still in the running, or -1 when nobody is behind the leader.</summary>
    int LastIn() { for (int i = Order.Length - 1; i > 0; i--) if (Craft[Order[i]] is { Out: false, Finished: false }) return Order[i]; return -1; }

    /// <summary>
    /// Each time the leader passes a mark, whoever is last goes out. The race ends when one craft is left. With friends in it, it also ends once one
    /// player at most is left and the field is down to the last few, so nobody has to drive on alone.
    /// </summary>
    void StepElimination(float dt)
    {
        if (_overTimer >= 0 || Over) return;
        if (_finished == 0 && Craft[Order[0]].Progress >= OutMark(_outs))
        {
            _outs++;
            if (LastIn() is >= 0 and var i)
            {
                var c = Craft[i]; if (c.Charged) Ground(c, 1);
                c.State = CraftState.Eliminated; c.StateTime = 0; c.OutTime = Clock; c.Vel = default; c.Speed = c.ForwardSpeed = 0; c.TurboOn = c.ShieldUp = false; c.SpinAngle = 0; c.Salvage = _together && c.Player >= 0; Emit(Ev.Eliminated, i, pos: c.Pos);
                Rank();
            }
        }
        int left = 0, people = 0; foreach (var c in Craft) if (!c.Out) { left++; if (c.Player >= 0) people++; }
        // Outlasting everyone else is winning: the last craft left need not drive the remaining laps alone.
        if (_finished == 0 && _outs > 0 && (left == 1 || _together && (people == 0 || people == 1 && left <= Tuning.LastFew)))
        {
            Finish(Craft[Order[0]], Clock); if (_together) _overTimer = 1.6f; return;
        }
        if (_together) foreach (var c in Craft) if (c.Salvage) StepSalvage(c, left, dt);
    }
    /// <summary>Puts a knocked out player among the field after a moment to take it in, and again whenever they have lost it, so there is always somebody near.</summary>
    void StepSalvage(Craft c, int left, float dt)
    {
        bool first = c.State == CraftState.Eliminated;
        if (first) { c.StateTime += dt; if (c.StateTime < Tuning.SalvageWait) return; }
        else
        {
            float near = 1e9f, s = Course.Routes[c.RouteId].ToMain(c.S), L = Course.LapLength;
            foreach (var o in Craft) if (!o.Out) near = MathF.Min(near, MathF.Abs(Course.Main.Closed ? MathX.LoopDelta(s, Course.Routes[o.RouteId].ToMain(o.S), L) : Course.Routes[o.RouteId].ToMain(o.S) - s));
            c.Astray = near > Tuning.SalvageRange ? c.Astray + dt : 0; if (c.Astray < Tuning.SalvageLost) return;
        }
        var q = Craft[Order[left / 2]]; if (!DropIn(c, q, Tuning.SalvageLead)) return;
        c.Astray = 0; c.HitSlow = c.WaterSlow = c.Wobble = c.ShoveTime = c.StuckTime = 0; c.Airborne = false; c.AirTime = 0; c.DropShots(); c.Hull = c.HullCapacity; if (first) { c.TurboTank = c.TurboCapacity; c.ShieldTank = c.ShieldCapacity; c.SlamCd = 0; }
        Emit(Ev.Salvaged, c.Index, q.Index, first ? 0 : 1, c.Pos);
    }

    void CheckOver(float dt)
    {
        if (Over) return;
        if (_overTimer >= 0) { _overTimer -= dt; if (_overTimer < 0) { Over = true; Emit(Ev.RaceOver, -1); } return; }
        int humans = 0, humansDone = 0, running = 0;
        foreach (var c in Craft)
        {
            bool done = c.Finished || c.Out;
            if (c.Player >= 0 && !c.Salvage) { humans++; if (done) humansDone++; }
            if (!done) running++;
        }
        if (Mode == RaceMode.Practice) return;
        // One player home starts a clock for the other players, so nobody waits long. Salvage does not count: it is still driving.
        if (humans > 0 && humansDone > 0) _grace += dt;
        if (_finished > 0) _sinceWinner += dt;
        bool enough = humans > 0 ? humansDone == humans || _grace > Tuning.WaitHome : running == 0;
        if (Mode == RaceMode.Duel && _finished > 0) enough = true;
        if (enough || _sinceWinner > Tuning.WaitWinner || Clock > 900) _overTimer = humans > 0 ? 1.6f : 0f;
    }
    float _grace, _sinceWinner;
    /// <summary>Seconds until the race stops for those still driving, or infinity while no clock runs.</summary>
    public float EndsIn => Over || _overTimer >= 0 ? 0 : MathF.Min(_grace > 0 ? Tuning.WaitHome - _grace : float.PositiveInfinity, _finished > 0 ? Tuning.WaitWinner - _sinceWinner : float.PositiveInfinity);

    public static readonly int[] PlacePoints = [15, 12, 10, 8, 6, 4, 2, 1];
    /// <summary>Final table. Unfinished craft get an estimated time from their pace. Dead heats share place and points.</summary>
    public ResultRow[] Results()
    {
        var rows = new List<ResultRow>();
        var list = Order.Select(i => Craft[i]).Select(c => (c, t: c.Finished ? c.FinishTime : Estimate(c))).ToList();
        int place = 1;
        for (int i = 0; i < list.Count; i++)
        {
            var (c, t) = list[i];
            // An estimate never contradicts the order: whoever was behind at the flag is not given a better time.
            if (rows.Count > 0) t = MathF.Max(t, rows[^1].Time);
            bool tie = i > 0 && c.Finished && list[i - 1].c.Finished && MathF.Abs(t - list[i - 1].t) < .001f;
            if (!tie) place = i + 1;
            int pts = place <= PlacePoints.Length ? PlacePoints[place - 1] : 0;
            if (c.FinishedCharged) pts *= 2;
            rows.Add(new(c.Index, c.PilotId, c.Player, place, t, c.BestLap, pts, c.FinishedCharged, c.Finished, c.HitsLanded, c.Wrecks));
        }
        return [.. rows];
        float Estimate(Craft c)
        {
            if (c.Out) return float.PositiveInfinity;
            float pace = Math.Clamp((float)(c.Progress / Math.Max(1, Clock)), TopSpeed * .4f, TopSpeed * 1.1f);
            return Clock + (float)Math.Max(0, _raceLength - c.Progress) / pace;
        }
    }
}
