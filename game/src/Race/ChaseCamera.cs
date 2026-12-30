using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>
/// One player's camera. Holds the craft in the lower centre at about a third of the pane, looks into the bend ahead,
/// and turns hits, turbo and flight into movement without copying every bump of the road or water. Everything it reads is blended between ticks,
/// and its springs are solved exactly, so it moves the same at 30, 60, 75 and 144 frames a second.
/// </summary>
public partial class ChaseCamera : Camera3D
{
    /// <summary>Width of a craft across its engines and pod, used to hold its size on screen.</summary>
    const float CraftWidth = 3.9f;
    /// <summary>Developer view: a fixed offset in craft space, looking at the craft.</summary>
    public Vector3? Stage;
    CraftVisual _v = null!; RaceSim? _sim;
    Vector3 _fwd, _up = Vector3.Up, _last, _kick, _kickVel; float _y, _yVel, _pitch, _roll, _fov = 60, _dist = 8, _lift, _turbo, _air, _trauma, _time, _wreck, _finish = -1, _side = 1, _punch, _slide, _slideV, _surge, _surgeV, _speed, _pull, _hill, _sea; bool _first = true;

    public void Setup(CraftVisual v, RaceSim? sim = null) { _v = v; _sim = sim; Far = 4000; Near = .25f; _side = v.Craft.Index % 2 == 0 ? 1 : -1; }

    public void On(in RaceEvent e)
    {
        var c = _v.Craft; int me = c.Index;
        if (e.B == me) switch (e.Kind)
            {
                case Ev.RocketHit: Hit(.75f, Push(e.A, 9), 6); break;
                case Ev.SlamHit: Hit(.55f, Push(e.A, 8), 3); break;
                case Ev.WallSlam: Hit(.6f, Push(e.A, 7), 4); break;
                case Ev.WaterWallHit: Hit(.7f, c.Up.G() * 7, 5); break;
                case Ev.ChargeBurst: Hit(.9f, c.Up.G() * 6); break;
                case Ev.Strike: Hit(.45f, -c.Up.G() * 5); break;
                case Ev.Wrecked: Hit(1, c.Up.G() * 8); break;
                case Ev.Bump: Hit(.12f + .3f * e.Value, Push(e.A, 5 * e.Value)); break;
                case Ev.ChargePassed: Hit(.3f, default); break;
                case Ev.VentHit: Hit(.6f, c.Up.G() * 8, 4); break;
            }
        if (e.A == me) switch (e.Kind)
            {
                case Ev.WallHit: if (e.Value > .08f) Hit(.10f + .5f * e.Value, (c.Pos.G() - e.Pos.G()) * 3.2f * e.Value); break;
                case Ev.Bump: Hit(.12f + .3f * e.Value, Push(e.B, 5 * e.Value)); break;
                case Ev.Slammed: Hit(.35f, -c.Up.G() * 8); break;
                case Ev.Landed: Hit(.12f + .25f * Mathf.Min(1, e.Value), -c.Up.G() * Mathf.Min(9, 5 * e.Value)); break;
                case Ev.Fired: Hit(.10f, -c.Fwd.G() * 3); break;
                case Ev.RocketBlocked: Hit(.35f, Push(e.B, 5), 2); break;
                case Ev.RocketReflected: Hit(.22f, Push(e.B, 6), -5); break; // draws in instead of rocking: a clean answer, not a blow
                case Ev.TurboOn: Hit(.2f, -c.Fwd.G() * 9, 5); break;
                case Ev.Surge: Hit(.18f, -c.Fwd.G() * 8, 4); break;
                case Ev.Rejoined or Ev.Reset: _first = true; _trauma = _punch = 0; break;
            }
        Vector3 Push(int from, float k) { if (_sim == null || from < 0) return default; var d = (c.Pos - _sim.Craft[from].Pos).G(); return d.LengthSquared() > .1f ? d.Normalized() * k : default; }
    }
    /// <summary>Something passed within a hand's breadth: a shove of air away from it, no damage.</summary>
    public void Buffet(Vector3 away) => Hit(.28f, away * 5, 1.5f);
    /// <summary>punch opens the lens by some degrees for a moment, or closes it when negative.</summary>
    void Hit(float trauma, Vector3 kick, float punch = 0) { float k = Settings.ReducedShake ? .2f : 1; _trauma = Mathf.Min(1, _trauma + trauma * k); _kickVel += kick * k; if (punch != 0) _punch = punch * k; }

    static float Ease(float rate, float dt) => 1 - Mathf.Exp(-rate * dt);
    /// <summary>Turns one direction toward another. Vector3.Slerp throws when the two almost agree, so close ones are blended straight.</summary>
    static Vector3 Turn(Vector3 a, Vector3 b, float k) { a = a.Normalized(); b = b.Normalized(); return (a.Dot(b) is > .999f or < -.999f ? a.Lerp(b, k) : a.Slerp(b, k)).Normalized(); }
    /// <summary>Critically damped spring, solved exactly: steady at any frame rate and never overshoots.</summary>
    static void Follow(ref float x, ref float v, float to, float w, float dt) { float d = x - to, k = (v + w * d) * dt, e = Mathf.Exp(-w * dt); v = (v - w * k) * e; x = to + (d + k) * e; }
    static float Smooth(float x) { x = Mathf.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }

    public void Present(float dt)
    {
        var c = _v.Craft; var p = _v.Shown.Origin; var f = -_v.Shown.Basis.Z; var u = _v.Shown.Basis.Y; _time += dt;
        bool water = false; TrackFrame fr = default;
        if (_sim != null) { fr = _sim.Course.Routes[c.RouteId].At(c.S); water = fr.Kind == SurfaceKind.Water; }
        if (!_first && _last.DistanceSquaredTo(p) > 900) _first = true;
        _last = p;

        // --- where the craft is heading: nose, a little real drift, and the bend ahead
        float sp = Mathf.Clamp(c.Speed / Tuning.ClassSpeed[3], 0, 1.3f); var want = f;
        // The view follows the path more than the nose, so the craft is seen to turn before the world does and quick corrections do not swing the horizon.
        if (c.Speed > 15 && c.State != CraftState.Spinning) want = (want * .8f + c.Vel.G() / c.Speed * Mathf.Clamp((c.Speed - 15) / 20, 0, 1)).Normalized();
        if (_sim != null && c.State != CraftState.Wrecked)
        {
            var ahead = _sim.Course.Routes[c.RouteId].At(c.S - (c.Pos.G() - p).Dot(f) + 12 + c.Speed * .55f); var to = ahead.Pos.G() + ahead.Right.G() * c.Lat * .6f - p; if (water) to.Y = 0;
            if (to.LengthSquared() > 1 && to.Normalized().Dot(f) > .35f) want = Turn(want, to.Normalized(), .34f);
        }
        // Water tips the hull with every swell. The view keeps to the horizon and lets the craft do the moving.
        var level = water ? Vector3.Up : Turn(u, Vector3.Up, .3f); if (water || c.Airborne) { want.Y *= water ? .15f : .55f; want = want.Normalized(); }
        if (_first) { _fwd = want; _up = level; _y = p.Y; _yVel = c.Vel.Y; _kick = _kickVel = default; _slide = _slideV = _surge = _surgeV = _pull = 0; _speed = c.Speed; }
        _fwd = Turn(_fwd, want, Ease(c.State == CraftState.Spinning ? 2 : 6.5f, dt)); _up = _up.Lerp(level, Ease(4.5f, dt)).Normalized();

        // At sea the eye sits low and leans with the hill by part of its slope, so faces rise in front and troughs open below.
        _sea = _first ? (water ? 1 : 0) : Mathf.MoveToward(_sea, water ? 1 : 0, dt * .8f); float slope = 0;
        if (water && _sim!.Water is { } sea && c.State != CraftState.Spinning)
        {
            var d = new Vector3(_fwd.X, 0, _fwd.Z).Normalized(); const float reach = 16; float t = _sim.Time;
            slope = Mathf.Clamp((sea.Roll(p.X + d.X * reach * 1.6f, p.Z + d.Z * reach * 1.6f, t) - sea.Roll(p.X - d.X * reach * .4f, p.Z - d.Z * reach * .4f, t)) / (2 * reach), -.3f, .3f) * (Settings.ReducedShake ? .2f : .5f);
        }
        _hill = _first ? slope : Mathf.Lerp(_hill, slope, Ease(5, dt));

        // --- height: a critically damped follow on water and in the air, tight on road
        // On road it also knows the slope, so long climbs and drops do not leave it behind.
        float w = water ? 4.2f : c.Airborne ? 9 : 22, vy0 = water ? 0 : c.Airborne ? c.Vel.Y * .5f : fr.Fwd.Y * c.ForwardSpeed, off = _y - (p.Y - vy0 * dt), offV = _yVel - vy0;
        Follow(ref off, ref offV, 0, w, dt); _y = p.Y + off; _yVel = offV + vy0;
        float slack = 1.2f + (c.Airborne ? 1.1f : .5f) * _sea; if (Mathf.Abs(p.Y - _y) > slack) { _y = p.Y - Mathf.Sign(p.Y - _y) * slack; }
        var anchor = new Vector3(p.X, _y, p.Z);

        // --- lens. Narrow panes open the vertical angle so the road ahead is as wide as in a full view.
        var size = GetViewport().GetVisibleRect().Size; float aspect = Mathf.Clamp(size.X / Mathf.Max(1, size.Y), .4f, 4);
        _turbo = Mathf.Lerp(_turbo, c.TurboOn ? 1 : c.Surge > 0 ? .75f : 0, Ease(c.Boosting ? 8 : 2.5f, dt)); _air = Mathf.Lerp(_air, c.Airborne ? Mathf.Clamp(c.AirTime * 1.6f, 0, 1) : 0, Ease(c.Airborne ? 3.5f : 6, dt));
        float fov = 53 + 19 * Mathf.Min(sp, 1.1f) + 11 * _turbo + 2 * _air; float least = Mathf.RadToDeg(2 * Mathf.Atan(Mathf.Tan(Mathf.DegToRad(38 + 3 * sp + 3 * _turbo)) / aspect)); fov = Mathf.Clamp(Mathf.Max(fov, least), 40, 96);
        _fov = _first ? fov : Mathf.Lerp(_fov, fov, Ease(5, dt));
        float tanX = Mathf.Tan(Mathf.DegToRad(_fov * .5f)) * aspect, share = .335f - .03f * sp - .02f * _turbo, dist = Mathf.Clamp(CraftWidth / (2 * share * Mathf.Min(tanX, 1.25f)) + 2.4f, 7.2f, 11f) + 1.6f * _air;
        _dist = _first ? dist : Mathf.Lerp(_dist, dist, Ease(4, dt));

        // --- weight: the craft leans out of the middle toward the side it is steered to, runs ahead under power and comes back at the lens when it is slowed.
        if (dt > 1e-5f)
        {
            float push = Mathf.Clamp((c.Speed - _speed) / Mathf.Max(dt, .008f), -160, 80); _speed = c.Speed; _pull = Mathf.Lerp(_pull, c.State == CraftState.Wrecked ? 0 : push, Ease(9, dt));
            float side = c.State is CraftState.Racing or CraftState.Finished ? c.Steer * (.5f + .62f * sp) + (c.Input.AirRight - c.Input.AirLeft) * .4f : 0;
            Follow(ref _slide, ref _slideV, side, 6, dt); Follow(ref _surge, ref _surgeV, Mathf.Clamp(_pull * (_pull > 0 ? .045f : .022f), -1.9f, 1.5f), 9, dt);
        }

        // --- flight: rise and tip down until the landing point is in the picture
        float drop = 0;
        if (_air > .02f && _sim != null)
        {
            float vy = c.Vel.Y, h = Mathf.Max(0, c.Height < 50 ? c.Height : 8), t = (vy + Mathf.Sqrt(vy * vy + 2 * Tuning.Gravity * h)) / Tuning.Gravity; float run = Mathf.Max(20, c.Speed * t);
            drop = Mathf.Clamp(Mathf.Atan2(h + 3, run), .02f, .32f) * _air * (1 - .75f * _sea);
        }
        float lift = 2.35f + _dist * .055f - .75f * _sea + 1.3f * _air * (1 - _sea); _lift = _first ? lift : Mathf.Lerp(_lift, lift, Ease(5, dt));
        // Horizon sits a little above the middle: a pitch of about a tenth of the lens.
        float pitch = Mathf.DegToRad(_fov) * .075f + drop - _hill; _pitch = _first ? pitch : Mathf.Lerp(_pitch, pitch, Ease(4, dt));

        // --- roll into the turn
        float roll = -c.Steer * (.045f + .02f * sp) - (_sim != null && !water ? Mathf.Clamp(fr.Curvature * 6, -.03f, .03f) : 0); if (Settings.ReducedShake) roll *= .3f;
        _roll = Mathf.Lerp(_roll, roll, Ease(4, dt));

        bool back = c.Input.LookBack && c.State == CraftState.Racing; var dir = back ? -_fwd : _fwd;
        var right = dir.Cross(_up).Normalized(); var up = right.Cross(dir);
        float calm = Settings.ReducedShake ? .5f : 1; var pos = anchor - dir * (_dist + _surge * calm) - right * (back ? -_slide : _slide) * calm + up * _lift; var basis = Basis.LookingAt((dir * Mathf.Cos(_pitch) - up * Mathf.Sin(_pitch)).Normalized(), up);

        // --- special views blend over the chase
        _wreck = Mathf.MoveToward(_wreck, c.State == CraftState.Wrecked ? 1 : 0, dt * (c.State == CraftState.Wrecked ? 1.6f : 4)); if (_first && c.State != CraftState.Wrecked) _wreck = 0;
        if (_wreck > 0) { float a = .5f * _side + c.StateTime * .28f * _side; Orbit(p, _fwd, a, 11.5f, 4.4f, 58, Smooth(_wreck), ref pos, ref basis); }
        if (c.Finished) { if (_finish < 0) { _finish = 0; if (_sim != null) _side = c.Lat > 0 ? -1 : 1; } /* swings round on the open side, or the barrier smears across the lens */ _finish += dt; float k = Smooth(_finish / 3.2f); Orbit(p, _fwd, _side * (k * 2.55f + _finish * .05f), Mathf.Lerp(_dist, 8.6f, k), Mathf.Lerp(3.2f, 1.7f, k), 52, Smooth(_finish / 1.2f), ref pos, ref basis); }
        else _finish = -1;
        if (_sim != null && _sim.Clock < 0)
        {
            // Grid: start low off the nose, swing round and over the tail, settle before the lights go out.
            float k = Mathf.Clamp(1 + _sim.Clock / Mathf.Max(.5f, _sim.Config.Countdown), 0, 1), s = Smooth(k / .82f); float a = _side * Mathf.Lerp(2.45f, 0, s), hump = Mathf.Sin(s * Mathf.Pi);
            Orbit(p, f, a, Mathf.Lerp(6.4f, _dist, s) + 1.5f * hump, Mathf.Lerp(.7f, _lift, s) + 1.9f * hump, Mathf.Lerp(48, _fov, s), 1 - Smooth((k - .62f) / .2f), ref pos, ref basis);
        }
        if (Stage is { } st) { pos = p + f.Cross(u).Normalized() * st.X + u * st.Y - f * st.Z; basis = Basis.LookingAt(p + Vector3.Up * .5f - pos, Vector3.Up); }

        // --- kicks: a sprung shove plus smooth noise that dies away with the square of the hit
        _kickVel += (-_kick * 150 - _kickVel * 17) * dt; _kick += _kickVel * dt; if (_kick.LengthSquared() > 1.4f) _kick = _kick.Normalized() * 1.18f;
        _trauma = Mathf.MoveToward(_trauma, 0, dt * 1.7f); float q = _trauma * _trauma;
        pos += _kick * (Stage == null ? 1 : 0);
        basis *= new Basis(Vector3.Back, _roll * (back ? -1 : 1) * (1 - Mathf.Max(_wreck, c.Finished ? 1 : 0)) + q * .05f * Wob(1)) * new Basis(Vector3.Right, q * .035f * Wob(2)) * new Basis(Vector3.Up, q * .035f * Wob(3));
        GlobalTransform = new(basis.Orthonormalized(), Stage == null ? Keep(pos, c, water) : pos); _punch *= Mathf.Exp(-6.5f * dt); Fov = _shotFov > 0 ? _shotFov : _fov + _punch; _shotFov = 0; _first = false;
    }
    float _shotFov;
    /// <summary>Blends toward a view circling the craft. a = 0 is behind, pi is in front.</summary>
    void Orbit(Vector3 p, Vector3 f, float a, float dist, float height, float fov, float blend, ref Vector3 pos, ref Basis basis)
    {
        f = new Vector3(f.X, 0, f.Z).Normalized().Rotated(Vector3.Up, a); var o = p - f * dist + Vector3.Up * height; var look = Basis.LookingAt(p + Vector3.Up * (.5f + 1.2f * Mathf.Cos(a * .5f)) + f * 2 * Mathf.Max(0, Mathf.Cos(a)) - o, Vector3.Up);
        pos = pos.Lerp(o, blend); basis = new Basis(basis.GetRotationQuaternion().Slerp(look.GetRotationQuaternion(), blend)); _shotFov = Mathf.Lerp(_shotFov > 0 ? _shotFov : _fov, fov, blend);
    }
    float Wob(int n) { float t = _time * (8.5f + n * 1.3f); return Mathf.Sin(t + n * 2) * .6f + Mathf.Sin(t * 1.83f + n * 5) * .4f; }

    /// <summary>Keeps the eye above road and water and inside the barriers.</summary>
    Vector3 Keep(Vector3 pos, Craft c, bool water)
    {
        if (_sim == null) return pos;
        if (_sim.Water != null && (water || c.Airborne && _sim.Course.Main.At(_sim.Course.Routes[c.RouteId].ToMain(c.S)).Kind == SurfaceKind.Water)) { float y = _sim.Water.Height(pos.X, pos.Z, _sim.Time) + 1.3f; return pos.Y < y ? new(pos.X, y, pos.Z) : pos; }
        var route = _sim.Course.Routes[c.RouteId]; var f = route.At(route.Project(pos.N(), c.S)); if (f.Kind == SurfaceKind.Gap) return pos;
        var d = pos - f.Pos.G(); float h = d.Dot(f.Up.G()), lat = d.Dot(f.Right.G()), lim = f.Half - (c.Finished ? 2.2f : .7f);
        if (h < 1) pos += f.Up.G() * (1 - h);
        // Low cameras stay on the road side of the barrier.
        if (Mathf.Abs(lat) > lim && Mathf.Abs(lat) < lim + 8) pos -= f.Right.G() * ((Mathf.Abs(lat) - lim) * Mathf.Sign(lat));
        return pos;
    }
}
