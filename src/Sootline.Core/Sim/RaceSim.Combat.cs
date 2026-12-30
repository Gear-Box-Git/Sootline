using System.Numerics;
namespace Sootline.Core;

public sealed partial class RaceSim
{
    void Combat(Craft c, float dt)
    {
        c.FireCd = MathF.Max(0, c.FireCd - dt); c.SlamCd = MathF.Max(0, c.SlamCd - dt); c.SlamAnim = MathF.Max(0, c.SlamAnim - dt);
        c.ChargeImmune = MathF.Max(0, c.ChargeImmune - dt);
        bool fire = c.FireEdge(), slam = c.SlamEdge();
        if (c.State != CraftState.Racing) { c.ShieldUp = false; c.ShieldAge = 99; return; }

        // Pads
        for (int i = 0; i < Course.Pads.Length; i++)
        {
            var p = Course.Pads[i];
            if (PadTimers[i] > 0 || p.Route != c.RouteId || MathF.Abs(c.Lat - p.Lat) > Tuning.PadRadius) continue;
            float d = Course.Main.Closed && p.Route == 0 ? MathX.LoopDelta(p.S, c.S, Course.LapLength) : c.S - p.S;
            if (MathF.Abs(d) > 2.5f || MathF.Abs(c.Height) > 6) continue;
            bool took = true;
            if (p.Kind == PadKind.Turbo) c.TurboTank = MathF.Min(c.TurboCapacity, c.TurboTank + Tuning.TurboPadGain); if (p.Kind == PadKind.Turbo) Push(c, Tuning.SurgePad); else took = !c.Salvage && c.TryLoad(p.Kind);
            if (took) { PadTimers[i] = Tuning.PadRespawn; Emit(Ev.PadTaken, c.Index, v: (int)p.Kind, pos: c.Pos, c: i); }
        }

        // Shield
        if (!c.Input.Shield) c.ShieldLocked = false;
        bool want = c.Input.Shield && !c.ShieldLocked && c.ShieldTank > (c.ShieldUp ? 0 : Tuning.ShieldMinRaise);
        if (want && !c.ShieldUp) { c.ShieldAge = 0; Emit(Ev.ShieldUp, c.Index, pos: c.Pos); }
        c.ShieldUp = want;
        if (want)
        {
            c.ShieldAge += dt; c.ShieldTank -= dt;
            if (c.ShieldTank <= 0) { c.ShieldTank = 0; c.ShieldUp = false; c.ShieldLocked = true; Emit(Ev.ShieldEmpty, c.Index); }
        }
        else { c.ShieldAge = 99; c.ShieldTank = MathF.Min(c.ShieldCapacity, c.ShieldTank + Tuning.ShieldRecharge * c.Stats.Shield * dt); }

        if (fire && !c.ShieldUp)
        {
            if (c.Charged) TryPass(c);
            else if (c.ShotCount > 0 && c.FireCd <= 0) Fire(c);
        }
        if (slam && c.SlamCd <= 0) Slam(c);
    }

    void Fire(Craft c)
    {
        var k = c.TakeShot(); Launch(c, k, k == PadKind.Hound ? HoundTarget(c) : SlugTarget(c));
    }
    void Launch(Craft c, PadKind k, int aim)
    {
        c.FireCd = Tuning.FireCooldown;
        float baseSpeed = MathF.Max(c.ForwardSpeed, TopSpeed * .5f);
        var r = new Rocket(Craft.Length)
        {
            Id = _nextRocket++, Kind = k, Owner = c.Index, Pos = c.Pos + c.Fwd * 4.5f, RouteId = c.RouteId, S = c.S, Lat = c.Lat,
            Vel = c.Fwd * (baseSpeed + Tuning.RocketDrop), Top = baseSpeed + (k == PadKind.Slug ? Tuning.SlugSpeed : Tuning.HoundSpeed) * c.Stats.Rockets, Burn = k == PadKind.Slug ? Tuning.SlugBurn : Tuning.HoundBurn
        };
        r.Target = r.Aim = aim;
        Rockets.Add(r); Emit(Ev.Fired, c.Index, r.Target, (int)k, r.Pos, r.Id);
    }
    /// <summary>Nearest rival ahead by race distance on this lap. Public so the HUD can show the lock.</summary>
    public int HoundTarget(Craft c)
    {
        int best = -1; float bd = Tuning.HoundRange; float L = Course.LapLength; float s = Course.Routes[c.RouteId].ToMain(c.S);
        foreach (var o in Craft)
        {
            if (o == c || !o.Fair || SameTeam(c, o)) continue;
            float os = Course.Routes[o.RouteId].ToMain(o.S);
            float d = Course.Main.Closed ? MathX.LoopDelta(s, os, L) : os - s;
            if (d > 4 && d < bd) { bd = d; best = o.Index; }
        }
        return best;
    }
    int SlugTarget(Craft c)
    {
        int best = -1; float bd = 260;
        foreach (var o in Craft)
        {
            if (o == c || !o.Fair) continue;
            var d = o.Pos - c.Pos; float a = Vector3.Dot(d, c.Fwd);
            if (a < 3 || a > bd) continue;
            if (MathF.Abs(Vector3.Dot(d, c.Right)) < 4 + a * .03f) { bd = a; best = o.Index; }
        }
        return best;
    }
    /// <summary>Party payback pays in turbo. The rules layer calls this right after Tick, so races stay deterministic.</summary>
    public void GiftTurbo(int craft, float seconds) { var c = Craft[craft]; if (c.Active) c.TurboTank = MathF.Min(c.TurboCapacity, c.TurboTank + seconds); }
    float _quiet; int _drills;
    /// <summary>
    /// Nobody can learn the shield without a rocket on the way. From lap 2 on, when none has come for a while, the nearest rival behind on a clear road sends a
    /// Hound: it is seen coming and always arrives, so there is time to answer it. It stops once two have been answered.
    /// </summary>
    void StepDrill(Craft me, float dt)
    {
        foreach (var e in Events) if (e.Kind is Ev.RocketReflected || e.Kind == Ev.RocketBlocked && e.Value == 0) if (e.A == me.Index) _drills += 2;
        foreach (var r in Rockets) if (r.Impact[me.Index] < Rocket.Never) { _quiet = 0; return; }
        if (me.Lap < 2 || me.State != CraftState.Racing || me.Protect > 0 || me.HitSlow > 0 || _drills >= Tuning.DrillShots || (_quiet += dt) < Tuning.DrillQuiet) return;
        Craft? by = null; float gap = Tuning.DrillFar;
        foreach (var o in Craft)
        {
            if (o == me || o.State != CraftState.Racing || o.Charged || o.ShieldUp || o.FireCd > 0 || o.RouteId != me.RouteId || SameTeam(o, me)) continue;
            float d = Course.Main.Closed && me.RouteId == 0 ? MathX.LoopDelta(o.S, me.S, Course.LapLength) : me.S - o.S; if (d > Tuning.DrillNear && d < gap && Vector3.Dot(o.Fwd, me.Fwd) > .985f && Vector3.Dot(o.Fwd, Vector3.Normalize(me.Pos - o.Pos)) > .985f && HoundTarget(o) == me.Index) { gap = d; by = o; }
        }
        if (by == null) return;
        _quiet = 0; _drills++; Launch(by, PadKind.Hound, me.Index);
    }
    static bool SameTeam(Craft a, Craft b) => a.Team >= 0 && a.Team == b.Team;

    void StepRockets(float dt)
    {
        for (int i = Rockets.Count - 1; i >= 0; i--)
        {
            var r = Rockets[i]; r.Age += dt;
            var route = Course.Routes[r.RouteId];
            float speed = r.Vel.Length(); var dir = r.Vel / speed;
            Craft? t = r.Aim >= 0 ? Craft[r.Aim] : null;
            if (t != null && !t.Fair) { r.Aim = -1; t = null; }
            r.Target = r.Kind == PadKind.Hound ? r.Aim : -1; r.TimeToTarget = 99; if (r.Kind == PadKind.Hound && t != null) r.Top = MathF.Max(r.Top, t.Speed + Tuning.HoundSpeed * .75f);
            if (r.Burn <= 0) speed = MathF.Max(speed, r.Top); else speed = MathF.Max(speed, MathF.Min(r.Top, speed + r.Burn * dt));
            if (t != null)
            {
                var to = t.Pos - r.Pos; float dist = to.Length();
                float closing = Vector3.Dot(r.Vel - t.Vel, to / MathF.Max(.1f, dist));
                float gain = MathF.Max(0, r.Top - speed); if (closing + gain > 5 && r.Kind == PadKind.Hound) r.TimeToTarget = Flight.Time(dist - 2.5f, MathF.Max(0, closing), MathF.Max(0, closing) + gain, r.Burn);
                if (r.Kind == PadKind.Hound)
                {
                    Vector3 want;
                    if (dist < 70) want = MathX.SafeNormalize(to + t.Vel * MathF.Min(.4f, dist / speed), dir);
                    else
                    {
                        // Follow the road toward the target instead of cutting through buildings.
                        float ahead = r.Reflected && Vector3.Dot(to, route.At(r.S).Fwd) < 0 ? -30 : 30;
                        var g = Ahead(r, t, ahead); want = Vector3.Normalize(g.Pos + g.Right * MathX.Lerp(r.Lat, t.Lat, .5f) + g.Up * 1.4f - r.Pos);
                    }
                    float maxTurn = Tuning.HoundTurn * dt * (dist < 110 ? 1.6f : 2.5f), ang = MathF.Acos(Math.Clamp(Vector3.Dot(dir, want), -1, 1));
                    if (ang > 1e-4f) dir = ang <= maxTurn ? want : MathX.SafeNormalize(Vector3.Lerp(dir, want, maxTurn / ang), want);
                }
            }
            FindThreatened(r, dir, speed);
            // Hug the surface
            r.S = route.Project(r.Pos, r.S);
            var f = route.At(r.S); r.Lat = Vector3.Dot(r.Pos - f.Pos, f.Right);
            if (f.Kind == SurfaceKind.Water && Water != null)
            {
                float wy = Water.Height(r.Pos.X, r.Pos.Z, Time) + 1.4f;
                dir = MathX.SafeNormalize(new Vector3(dir.X, Math.Clamp((wy - r.Pos.Y) * 3f / speed * 4f, -.35f, .35f), dir.Z), dir);
            }
            else if (f.Kind == SurfaceKind.Road && t is not { Airborne: true })
            {
                float h = Vector3.Dot(r.Pos - f.Pos, f.Up);
                dir = MathX.Flatten(dir, f.Up) + f.Up * Math.Clamp((1.4f - h) * 9f / speed, -.3f, .3f);
                dir = Vector3.Normalize(dir);
            }
            r.Vel = dir * speed;
            var prev = r.Pos; r.Pos += r.Vel * dt;

            if (HitScan(r, prev)) { Rockets.RemoveAt(i); continue; }
            bool wall = MathF.Abs(r.Lat) > f.Half + 1 && f.Kind == SurfaceKind.Road && !RocketOnOther(r);
            if (wall || r.Age > Tuning.RocketLife) { r.Dead = true; Emit(Ev.RocketExpired, r.Owner, v: wall ? 1 : 0, pos: r.Pos, c: r.Id); Rockets.RemoveAt(i); }
        }
    }
    /// <summary>
    /// Works out who this rocket can really meet and warns each of them, whoever it was meant for. Every craft is carried forward along its own road to the
    /// moment the rocket draws level. Those whose gap could be small enough are in its path, up to the first one it cannot miss: that one stops it.
    /// </summary>
    void FindThreatened(Rocket r, Vector3 dir, float speed)
    {
        bool hound = r.Kind == PadKind.Hound; float stop = hound ? MathF.Min(r.TimeToTarget, Tuning.HoundLook) : Tuning.SlugLook, likely = 1e9f; int best = r.Target;
        for (int i = 0; i < r.Impact.Length; i++)
        {
            var o = Craft[i]; float before = r.Impact[i]; r.Impact[i] = Rocket.Never;
            if (i == r.Owner || i == r.Aim && hound || !o.Fair || SameTeam(Craft[r.Owner], o)) continue;
            var to = o.Pos - r.Pos; float ahead = Vector3.Dot(to, dir), u = speed - Vector3.Dot(o.Vel, dir), top = u + MathF.Max(0, r.Top - speed);
            if (ahead < -Tuning.RocketHitRadius || top < 5) continue;
            float t = Flight.Time(ahead - 2.5f, MathF.Max(1, u), MathF.Max(5, top), r.Burn); if (t >= (hound ? stop : Tuning.SlugLook)) continue;
            // Where it will be then: that much farther along its road, and as far across as its sideways speed takes it.
            var road = Course.Routes[o.RouteId]; var f = road.At(o.S); float v = Vector3.Dot(o.Vel, f.Fwd), side = Vector3.Dot(o.Vel, f.Right), far = o.S + v * t;
            var g = road.Closed || far < road.Length ? road.At(far) : f; var there = (road.Closed || far < road.Length ? g.Pos + g.Right * o.Lat : o.Pos + f.Fwd * (v * t)) + g.Right * (side * t) - r.Pos;
            // Rockets hug the surface, so only the sideways gap counts.
            float miss = MathF.Abs(Vector3.Dot(there, MathX.SafeNormalize(Vector3.Cross(dir, f.Up), f.Right)));
            // The farther off, the less sure, so the net is wider then. Whoever was in it stays a little longer, or the ring would flicker.
            if (miss > Tuning.RocketHitRadius + Tuning.ThreatSpread * t + (before < Rocket.Never ? 1 : 0)) continue;
            r.Impact[i] = t; if (miss < Tuning.RocketHitRadius - 1 && t < stop) stop = t;
            // The likeliest victim: soon and square on.
            if (!hound && t + miss * .15f < likely) { likely = t + miss * .15f; best = i; }
        }
        // Whoever is beyond a sure hit is safe behind it.
        for (int i = 0; i < r.Impact.Length; i++) if (r.Impact[i] > stop) { r.Impact[i] = Rocket.Never; if (best == i) best = -1; }
        if (!hound) { r.Target = -1; for (int i = 0; i < r.Impact.Length; i++) if (r.Impact[i] == stop) best = i; if (best >= 0) { r.Target = best; r.TimeToTarget = r.Impact[best]; } }
        else if (r.Target >= 0) r.Impact[r.Target] = r.TimeToTarget;
        for (int i = 0; i < r.Impact.Length; i++)
            if (r.Impact[i] < Tuning.WarnTime && (r.Told & 1 << i) == 0) { r.Told |= 1 << i; Emit(Ev.Warning, r.Owner, i, (int)r.Kind, Craft[i].Pos, r.Id); }
    }
    /// <summary>The road some metres on from a rocket. Where the target has taken a side road, that is the side road.</summary>
    TrackFrame Ahead(Rocket r, Craft t, float ahead)
    {
        var road = Course.Routes[r.RouteId]; var side = Course.Routes[t.RouteId];
        if (!road.IsMain || side.IsMain || ahead < 0) return road.At(r.S + ahead);
        float past = (Course.Main.Closed ? MathX.LoopDelta(side.MainStart, r.S, Course.LapLength) : r.S - side.MainStart) + ahead;
        return past < 0 || past > side.MainEnd - side.MainStart ? road.At(r.S + ahead) : side.At(side.FromMain(side.MainStart + past));
    }
    bool RocketOnOther(Rocket r)
    {
        float ms = Course.Routes[r.RouteId].ToMain(r.S);
        foreach (var o in Course.Routes)
        {
            if (o.Id == r.RouteId) continue;
            float hint = o.IsMain ? ms : Course.Main.Closed ? MathX.LoopDelta(o.MainStart, ms, Course.LapLength) : ms - o.MainStart;
            if (!o.IsMain && (hint < 0 || hint > o.MainEnd - o.MainStart)) continue;
            float s = o.Project(r.Pos, hint); var f = o.At(s); var d = r.Pos - f.Pos;
            if (MathF.Abs(Vector3.Dot(d, f.Right)) < f.Half && MathF.Abs(Vector3.Dot(d, f.Up)) < 7) { r.RouteId = o.Id; r.S = s; return true; }
        }
        return false;
    }

    bool HitScan(Rocket r, Vector3 prev)
    {
        var seg = r.Pos - prev; float len2 = MathF.Max(1e-6f, seg.LengthSquared());
        foreach (var c in Craft)
        {
            if (c.Index == r.Owner || !c.Fair) continue; // rockets pass salvage by, so it can neither soak them up nor waste them
            // Sweep against the craft's own motion so fast rockets never tunnel.
            float t = MathX.Clamp01(Vector3.Dot(c.Pos - prev, seg) / len2);
            if (Vector3.Distance(prev + seg * t, c.Pos) > Tuning.RocketHitRadius) continue;
            var owner = Craft[r.Owner];
            if (SameTeam(owner, c) || r.Age < Tuning.RocketArm && c.Index != r.Aim) continue;
            if (c.ShieldUp)
            {
                if (c.ShieldAge <= Tuning.PerfectWindow)
                {
                    Emit(Ev.RocketReflected, c.Index, r.Owner, pos: c.Pos, c: r.Id);
                    // It leaves gently and burns up to speed, so the shooter gets a fair look at their own rocket coming home.
                    var home = MathX.SafeNormalize(owner.Pos - c.Pos, -c.Fwd); float back = MathF.Max(25, Vector3.Dot(c.Vel, home) + 25);
                    Rockets.Add(new Rocket(Craft.Length) { Top = MathF.Max(90, r.Vel.Length() * .8f), Burn = Tuning.ReflectBurn, Id = _nextRocket++, Kind = PadKind.Hound, Owner = c.Index, Target = r.Owner, Aim = r.Owner, Reflected = true, Pos = c.Pos + home * 5, Vel = home * back, RouteId = c.RouteId, S = c.S, Lat = c.Lat });
                    c.ShieldTank = MathF.Min(c.ShieldCapacity, c.ShieldTank + .4f);
                    return true;
                }
                Emit(Ev.RocketBlocked, c.Index, r.Owner, pos: c.Pos, c: r.Id); Drain(c, Tuning.ShieldRocketCost / c.Stats.Shield);
                return true;
            }
            if (!c.CanBeHit) { Emit(Ev.RocketExpired, r.Owner, c.Index, 2, c.Pos, r.Id); return true; }
            foreach (var g in Craft)
            {
                if (g == c || g.Index == r.Owner || !g.ShieldUp || g.State != CraftState.Racing || Vector3.Distance(g.Pos, c.Pos) > Tuning.CoverRadius) continue;
                Emit(Ev.RocketCovered, g.Index, c.Index, pos: c.Pos, c: r.Owner); Drain(g, Tuning.ShieldRocketCost / g.Stats.Shield);
                return true;
            }
            if (r.Owner != c.Index) Push(Craft[r.Owner], Tuning.SurgeHit);
            Emit(Ev.RocketHit, r.Owner, c.Index, r.Reflected ? 1 : 0, c.Pos, r.Id);
            Hit(c, r.Owner, Tuning.HitDamage);
            c.Vel += Vector3.Normalize(r.Vel) * 6;
            return true;
        }
        return false;
    }

    /// <summary>Takes from a raised shield. One that runs dry drops, and stays down until the button is let go, or holding on would earn a fresh perfect window.</summary>
    void Drain(Craft c, float cost)
    {
        c.ShieldTank -= cost; if (c.ShieldTank > 0) return;
        c.ShieldTank = 0; c.ShieldUp = false; c.ShieldLocked = true; Emit(Ev.ShieldEmpty, c.Index);
    }

    /// <summary>A proper hit: slows, damages, then protects and gives a little turbo back.</summary>
    void Hit(Craft c, int by, float dmg)
    {
        c.HitSlow = Tuning.HitSlowTime; c.Protect = Tuning.HitSlowTime + Tuning.ProtectTime; c.Wobble = 1; c.HitsTaken++;
        c.TurboTank = MathF.Min(c.TurboCapacity, c.TurboTank + Tuning.HitTurboGift);
        if (by >= 0 && by != c.Index) Craft[by].HitsLanded++;
        Damage(c, dmg, by);
    }
    void Damage(Craft c, float dmg, int by)
    {
        if (!c.Fair) return;
        c.Hull -= dmg;
        if (c.Hull > 0) return;
        c.Hull = 0; c.State = CraftState.Wrecked; c.StateTime = 0; c.Wrecks++; c.SpinAngle = 0; c.DropShots(); c.ShieldUp = false;
        if (c.Charged) Ground(c, 1);
        Emit(Ev.Wrecked, by, c.Index, pos: c.Pos);
    }

    void Slam(Craft c)
    {
        c.SlamCd = (c.Salvage ? Tuning.SalvageSlam : Tuning.SlamCooldown) / c.Stats.Slam; c.SlamAnim = .5f; c.Vel *= Tuning.SlamSelfSlow;
        Emit(Ev.Slammed, c.Index, pos: c.Pos);
        var kind = Course.Routes[c.RouteId].At(c.S).Kind;
        if (kind == SurfaceKind.Water && Water != null && !c.Salvage) { Water.AddWall(c.Pos, c.Fwd, c.Index); Emit(Ev.WaterWall, c.Index, pos: c.Pos); }
        if (c.Airborne) c.Vel -= Vector3.UnitY * 22;
        if (c.Charged) Ground(c);
        foreach (var o in Craft)
        {
            if (o == c || !o.CanBeHit || SameTeam(c, o)) continue;
            var d = o.Pos - c.Pos; float l = d.Length();
            if (l > Tuning.SlamRadius * MathF.Sqrt(c.Stats.Slam)) continue;
            if (o.ShieldUp) { Emit(Ev.RocketBlocked, o.Index, c.Index, 1, o.Pos); Drain(o, Tuning.ShieldSlamCost); continue; }
            var fr = Course.Routes[o.RouteId].At(o.S);
            float side = Vector3.Dot(d, fr.Right); side = MathF.Abs(side) < .4f ? ((o.Index + c.Index) % 2 == 0 ? 1 : -1) : MathF.Sign(side);
            o.Vel += fr.Right * (side * Tuning.SlamShove * MathX.Lerp(1.1f, .7f, l / Tuning.SlamRadius)) - o.Fwd * 7f;
            o.ShoveTime = .9f; o.ShoveBy = c.Salvage ? -1 : c.Index; o.Wobble = .7f; o.HitsTaken++; c.HitsLanded++;
            Push(c, Tuning.SurgeHit);
            Emit(Ev.SlamHit, c.Index, o.Index, pos: o.Pos);
            // Salvage can push, but it cannot wreck anyone who still has a race to win.
            if (!c.Salvage) Damage(o, Tuning.SlamDamage * c.Stats.Slam, c.Index);
            if (o.State == CraftState.Racing) o.Protect = MathF.Max(o.Protect, .6f);
        }
    }

    /// <summary>Someone shoved a moment ago has met something hard at this sideways speed. That hurts more than the slam did.</summary>
    void IntoWall(Craft c, float into)
    {
        if (c.ShoveTime <= 0 || c.ShoveBy < 0 || into <= Tuning.WallSlamSpeed || !c.Active) return;
        c.ShoveTime = 0; Emit(Ev.WallSlam, c.ShoveBy, c.Index, Tuning.WallSlamDamage, c.Pos); Damage(c, Tuning.WallSlamDamage, c.ShoveBy);
    }

    void HitWaterWalls(Craft c)
    {
        if (!c.CanBeHit || c.Salvage) return;
        for (int i = 0; i < Water!.Walls.Count; i++)
        {
            var w = Water.Walls[i];
            if (w.Owner == c.Index || w.Spent || SameTeam(Craft[w.Owner], c) || w.Age < .1f || WaterField.WallAmp(w) < 2.2f) continue;
            float dx = c.Pos.X - w.Pos.X, dz = c.Pos.Z - w.Pos.Y;
            float along = dx * w.Dir.X + dz * w.Dir.Y, across = dx * -w.Dir.Y + dz * w.Dir.X;
            // Contact starts at the foot of the wall, before the slope can throw the craft over it.
            if (along is < -6.5f or > 4 || MathF.Abs(across) > Tuning.WallHalfWidth || c.Height > 3f || c.Airborne) continue;
            // The first rival is stopped; the wall then sags into a ramp for the next.
            w.Spent = true; Water.Walls[i] = w;
            if (c.ShieldUp) { Emit(Ev.RocketBlocked, c.Index, w.Owner, 2, c.Pos); Drain(c, Tuning.ShieldWallCost); return; }
            Emit(Ev.WaterWallHit, w.Owner, c.Index, pos: c.Pos);
            c.Vel *= Tuning.WallStop; Hit(c, w.Owner, Tuning.SlamDamage);
            return;
        }
    }

    /// <summary>A short push that costs nothing. A longer one already running is kept.</summary>
    void Push(Craft c, float time)
    {
        if (c.State != CraftState.Racing || c.HitSlow > 0 || c.Finished || c.Surge >= time) return;
        if (c.Surge <= 0) Emit(Ev.Surge, c.Index, v: time, pos: c.Pos);
        c.Surge = time;
    }

    // ---------------------------------------------------------------- vents
    /// <summary>Seconds until a vent next blows. Zero or less while it is blowing. It runs on the race clock alone, so everyone can learn it and every view agrees.</summary>
    public float VentIn(int i, float later = 0)
    {
        float at = MathX.Wrap(Clock + later + Course.Vents[i].Phase * Tuning.VentPeriod, Tuning.VentPeriod);
        return at < Tuning.VentBlow ? -at : Tuning.VentPeriod - at;
    }
    void StepVents()
    {
        for (int i = 0; i < Course.Vents.Length; i++)
        {
            float left = VentIn(i); if (left > 0) continue;
            var v = Course.Vents[i]; if (left > -Tuning.Dt) { var f = Course.Main.At(v.S); Emit(Ev.VentBlow, -1, -1, pos: f.Pos + f.Right * v.Lat, c: i); }
            foreach (var c in Craft)
            {
                if (c.RouteId != 0 || c.State != CraftState.Racing || c.Finished || c.VentRest > 0 || c.Height > 6) continue;
                float d = Course.Main.Closed ? MathX.LoopDelta(v.S, c.S, Course.LapLength) : c.S - v.S, side = MathF.Abs(c.Lat - v.Lat);
                if (MathF.Abs(d) > Tuning.VentReach || side > Tuning.VentNear) continue;
                c.VentRest = Tuning.VentAgain;
                if (side > Tuning.VentRadius) { Push(c, Tuning.SurgeVent); continue; }
                if (c.Protect > 0) continue;
                // A raised shield takes the heat. Fire from the road slows and tosses, but it breaks nothing and nobody is to blame.
                if (c.ShieldUp) { Drain(c, Tuning.ShieldSlamCost); continue; }
                c.HitSlow = Tuning.VentSlow; c.Surge = 0; c.Protect = Tuning.VentSlow + .6f; c.Wobble = .8f; c.Vel += c.Up * Tuning.VentKick;
                Emit(Ev.VentHit, -1, c.Index, pos: c.Pos, c: i);
            }
        }
    }

    // ---------------------------------------------------------------- storm
    const float FirstStrike = 4f; float _strikeWait = FirstStrike; int _strikeTarget = -1; float _strikeWarn;
    /// <summary>Craft about to be struck, or -1, and seconds until the strike.</summary>
    public (int craft, float time) PendingStrike => (_strikeTarget, _strikeWarn);

    void StepStorm(float dt)
    {
        int live = _strikeTarget >= 0 ? 1 : 0;
        foreach (var c in Craft) if (c.Charged) live++;
        int allowed = Course.Main.Closed ? Math.Clamp(LeaderLap, 1, 3) : 2;
        if (_strikeTarget >= 0)
        {
            var c = Craft[_strikeTarget]; _strikeWarn -= dt;
            if (!CanTakeCharge(c)) _strikeTarget = -1;
            else if (_strikeWarn <= 0) { Give(c, -1, Tuning.ChargeTime); Emit(Ev.Strike, -1, c.Index, pos: c.Pos); _strikeTarget = -1; _strikeWait = Tuning.StrikeGap / allowed; }
        }
        else if (live < allowed)
        {
            _strikeWait -= dt;
            if (_strikeWait <= 0)
            {
                int n = 0, pick = -1;
                foreach (var c in Craft) if (CanTakeCharge(c) && Rng.Int(++n) == 0) pick = c.Index;
                _strikeWait = 1f;
                if (pick >= 0) { _strikeTarget = pick; _strikeWarn = Tuning.StrikeWarn; Emit(Ev.StrikeWarn, -1, pick, pos: Craft[pick].Pos); }
            }
        }
        foreach (var c in Craft)
        {
            if (!c.Charged) continue;
            float was = c.ChargeLeft; c.ChargeLeft -= dt;
            if ((int)MathF.Ceiling(was) != (int)MathF.Ceiling(c.ChargeLeft)) Emit(Ev.ChargeTick, c.Index, v: c.ChargeLeft);
            if (c.ChargeLeft > 0) continue;
            int from = c.ChargeFrom; c.Charged = false; c.ChargeFrom = -1; c.ChargeImmune = 4;
            Emit(Ev.ChargeBurst, from, c.Index, pos: c.Pos);
            c.State = CraftState.Spinning; c.StateTime = 0; c.ShieldUp = false; c.TurboOn = false; c.HitsTaken++; c.Protect = Tuning.ChargeBurstSpin + Tuning.ProtectTime;
            if (from >= 0) Craft[from].HitsLanded++;
            Damage(c, Tuning.HitDamage, from);
        }
    }
    bool CanTakeCharge(Craft c) => c.State == CraftState.Racing && !c.Salvage && c.HasMast && !c.Charged && c.Protect <= 0 && c.ChargeImmune <= 0 && c.Lap >= 1 && Course.Routes[c.RouteId].At(c.S).Zone == Place.Works;
    static void Give(Craft c, int from, float time) { c.Charged = true; c.ChargeFrom = from; c.ChargeLeft = time; }
    /// <summary>how is 0 for a slam and 1 when the holder was wrecked or sent out.</summary>
    void Ground(Craft c, int how = 0) { c.Charged = false; c.ChargeFrom = -1; c.ChargeImmune = 2; Emit(Ev.ChargeGrounded, c.Index, v: how, pos: c.Pos); }

    /// <summary>Craft a charge would jump to right now, or -1. Masts align when a rival is nearly in line ahead or behind.</summary>
    public int PassTarget(Craft c)
    {
        int best = -1; float bd = Tuning.ChargePassRange;
        foreach (var o in Craft)
        {
            if (o == c || !o.HasMast || o.Charged || o.State != CraftState.Racing || o.Salvage || o.ChargeImmune > 0 || o.Protect > 0) continue;
            var d = o.Pos - c.Pos; float l = d.Length();
            if (l < bd && MathF.Abs(Vector3.Dot(d, c.Right)) < Tuning.ChargePassLat) { bd = l; best = o.Index; }
        }
        return best;
    }
    void TryPass(Craft c)
    {
        int t = PassTarget(c); if (t < 0) return;
        var o = Craft[t];
        // The receiver always gets at least two seconds to deal with it.
        Give(o, c.Index, MathF.Max(c.ChargeLeft, Tuning.ChargePassMin));
        c.Charged = false; c.ChargeFrom = -1; c.ChargeImmune = Tuning.ChargePassImmunity;
        Emit(Ev.ChargePassed, c.Index, t, o.ChargeLeft, o.Pos);
    }
}
