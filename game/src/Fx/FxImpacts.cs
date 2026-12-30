using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>Sparks, slams, wrecks, turbo, wind, water and the finish. Also the event switchboard.</summary>
public partial class FxDirector
{
    public void On(in RaceEvent e)
    {
        if (e.Kind == Ev.VentBlow) { OnVent(e); return; }
        if (e.A < 0 && e.B < 0) return;
        switch (e.Kind)
        {
            case Ev.Fired: OnFired(e); break;
            case Ev.RocketHit: OnRocketHit(e); break;
            case Ev.RocketBlocked: OnBlocked(e); break;
            case Ev.RocketReflected: OnReflected(e); break;
            case Ev.RocketCovered: OnCovered(e); break;
            case Ev.RocketExpired: OnExpired(e); break;
            case Ev.WallHit: OnWall(e); break;
            case Ev.Bump: OnBump(e); break;
            case Ev.Slammed: OnSlam(_sim.Craft[e.A]); break;
            case Ev.SlamHit: { var c = _sim.Craft[e.B]; Ground(c); var n = (c.Pos - _sim.Craft[e.A].Pos).G().Normalized(); Scatter(c.Pos.G() - n * 2.2f, c.Vel.G(), n, 34, 1); Flecks(e.B, c.Pos.G() - n * 2, c.Vel.G(), 14); break; }
            case Ev.Wrecked: OnWreck(e); break;
            case Ev.Rejoined or Ev.Reset: OnRejoin(e); break;
            case Ev.TurboOn or Ev.Surge: OnTurbo(e); break;
            case Ev.VentHit: { var c = _sim.Craft[e.B]; Ground(c); var v = c.Vel.G(); for (int i = N(26); i > 0; i--) Spark(c.Pos.G() + Dir() * 1.5f, v * R(.5f, .9f) + Dir() * 12 + Vector3.Up * 6, R(.3f, .8f), .05f, .05f, Hot); for (int i = N(8); i > 0; i--) Smoke(c.Pos.G() + Dir(), v * R(.4f, .8f) + Dir() * 4, R(.7f, 1.3f), 1, 1.8f, A(Soot, .6f), .4f); break; }
            case Ev.StrikeWarn: OnStrikeWarn(e); break;
            case Ev.Strike: OnStrike(e); break;
            case Ev.ChargePassed: OnPassed(e); break;
            case Ev.ChargeGrounded: OnGrounded(e); break;
            case Ev.ChargeBurst: OnBurst(e); break;
            case Ev.WaterWall: OnWaterWall(_sim.Craft[e.A]); break;
            case Ev.WaterWallHit: { var c = _sim.Craft[e.B]; Ground(c); Splash(c, 1.5f); Flecks(e.B, c.Pos.G(), c.Vel.G(), 10); break; }
            case Ev.Launched: _cs[e.A].DripUntil = _sim.Time + .9f; OffCrest(_sim.Craft[e.A]); break;
            case Ev.Landed: OnLanded(e); break;
            case Ev.Finished: OnFinish(e); break;
            case Ev.Eliminated: { var c = _sim.Craft[e.A]; Ground(c); Explode(c.Pos.G(), Vector3.Zero, .8f, true, .3f); break; }
        }
    }
    /// <summary>Called once after every simulation tick, so effects survive a fast-forward and never depend on frame rate.</summary>
    public void Tick()
    {
        _quality = Settings.Quality switch { 0 => .45f, 1 => .75f, _ => 1f };
        TickShields(); TickRockets(); TickStorm(); TickWater(); TickVents();
        foreach (var c in _sim.Craft) if (c.State is not (CraftState.Eliminated or CraftState.Waiting) && Near(c.Pos.G(), 360)) TickCraft(c);
    }

    // ---------------------------------------------------------------- metal on metal
    /// <summary>Long streaks thrown back along the direction of travel, fanning out from the contact along n.</summary>
    void Scatter(Vector3 p, Vector3 v, Vector3 n, float count, float force)
    {
        float sp = v.Length(); var f = sp > 1 ? v / sp : n;
        for (int i = N(count); i > 0; i--)
        {
            float u = R(); // a few fly fast and far; most stream low and long
            var vel = v * R(.42f, .97f) + n * R(.5f, 9 + 9 * u) * force + Vector3.Up * R(-1, 4 + 9 * u * u) + Dir() * 2.6f - f * R(0, 8);
            Spark(p + f * R(-1.2f, .8f) + Dir() * .25f, vel, R(.22f, .75f), R(.022f, .05f), R(.035f, .08f), Mul(Hot, R(.7f, 1.35f)), 15, .5f);
        }
    }
    void OnWall(in RaceEvent e)
    {
        var c = _sim.Craft[e.A]; if (!Near(c.Pos.G())) return;
        Ground(c); var n = (c.Pos.G() - e.Pos.G()); n = n.LengthSquared() > .01f ? n.Normalized() : c.Up.G(); var v = c.Vel.G(); float k = Mathf.Clamp(e.Value, .05f, 1); var p = e.Pos.G() + n * .25f; ref var s = ref _cs[e.A];
        bool fresh = _sim.Time > s.ScrapeUntil; s.ScrapeUntil = _sim.Time + .16f + .2f * k; s.ScrapeValue = Mathf.Max(k, fresh ? 0 : s.ScrapeValue * .9f); s.ScrapeSide = Mathf.Sign(c.Lat);
        Scatter(p, v, n, (fresh ? 20 : 4) + 85 * k, 1);
        if (fresh) { AddCard(6, e.A, new(Basis.Identity, new((e.Pos.G() - c.Pos.G()).Dot(c.Right.G()), 0, 0)), .7f + 1.6f * k, 1 + 2.4f * k, .12f, A(Mul(Amber, 2.6f), .8f)); Light(e.A, new(s.ScrapeSide * 2.2f, .5f, 0), new(1, .78f, .4f), 3 + 7 * k, 14, .25f); }
        if (k > .25f) { Flecks(e.A, p, v, 14 * k); for (int i = N(7 * k); i > 0; i--) Smoke(p, v * R(.4f, .8f) + n * 4 + Dir() * 2, R(.5f, 1.1f), R(.5f, .9f), 1.8f, A(Grey, .55f), .3f); }
    }
    void OnBump(in RaceEvent e)
    {
        Craft a = _sim.Craft[e.A], b = _sim.Craft[e.B]; var p = e.Pos.G(); if (!Near(p)) return;
        Ground(a); var v = (a.Vel.G() + b.Vel.G()) * .5f; var n = (b.Pos.G() - a.Pos.G()).Normalized(); float k = e.Value;
        Scatter(p, v, n, 18 + 70 * k, .55f); Scatter(p, v, -n, 18 + 70 * k, .55f); Flecks(e.A, p, v, 3 + 9 * k); Flecks(e.B, p, v, 3 + 9 * k);
        AddCard(6, e.A, new(Basis.Identity, new((p - a.Pos.G()).Dot(a.Right.G()), .1f, 0)), .8f + 1.5f * k, 1.2f + 2.2f * k, .12f, A(Mul(Amber, 2.6f), .8f)); Light(-1, p + v * .08f, new(1, .78f, .4f), 4 + 8 * k, 14, .22f);
    }
    void OnSlam(Craft c)
    {
        Ground(c); var v = c.Vel.G(); float r = Tuning.SlamRadius * Mathf.Sqrt(c.Stats.Slam);
        if (_water) { Splash(c, 1.1f); return; }
        // The ring is drawn at the true reach of the slam.
        AddDecal(0, _gp + (c.Pos.G() - _gp) - _gn * c.Height + v * .06f, _gn, r * 1.06f, .5f, A(new(1.5f, 1.15f, .75f), 1)); AddDecal(2, c.Pos.G() - _gn * c.Height, _gn, 3.4f, 3, new(1, 1, 1, .6f));
        for (int i = N(38); i > 0; i--)
        { float a = R(0, Mathf.Tau); var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Smoke(c.Pos.G() - _gn * (c.Height - .3f) + d * 2.4f, v * .75f + d * R(12, 24) + Vector3.Up * R(.5f, 3), R(.5f, 1.1f), R(.7f, 1.2f), 1.7f, A(new(.62f, .54f, .44f), .6f), 0, 0, .4f); }
        for (int i = N(26); i > 0; i--) { var d = Dir(); d.Y = Mathf.Abs(d.Y) * .45f; Spark(c.Pos.G() - _gn * (c.Height - .2f), v * .85f + d * R(12, 30), R(.25f, .6f), .05f, .05f, Hot); }
        for (int i = N(9); i > 0; i--) { var d = Dir(); d.Y = Mathf.Abs(d.Y); Shard(c.Pos.G() - _gn * (c.Height - .2f), v * .8f + d * R(6, 14), R(.6f, 1.2f), R(.1f, .28f), new(.12f, .11f, .1f), 0); }
        Light(c.Index, Vector3.Down * .5f, new(1, .8f, .55f), 7, 16, .25f);
    }

    // ---------------------------------------------------------------- wreck and return
    void OnWreck(in RaceEvent e)
    { var c = _sim.Craft[e.B]; Ground(c); var v = c.Vel.G(); Explode(c.Pos.G(), v, 1.45f, true, Flash(c.Pos.G())); Flecks(e.B, c.Pos.G(), v, 46); if (_water) Splash(c, 1.2f); }
    void OnRejoin(in RaceEvent e)
    {
        var c = _sim.Craft[e.A]; Ground(c); var v = c.Vel.G(); ref var s = ref _cs[e.A]; s.ScrapeUntil = -9; var col = A(Mul(Bone, 1.3f), .9f);
        // Three hoops run nose to tail over the craft, like a scanner reading it back in.
        for (int i = 0; i < 3; i++) AddCard(2, e.A, Hoop(2.6f - i * 2.6f), 3.6f, 3.0f, .55f, col, i * .13f);
        for (int i = N(44); i > 0; i--) { var p = c.Pos.G() + c.Right.G() * R(-3, 3) + c.Fwd.G() * R(-3.5f, 3.5f) - _gn * R(0, 1); Emit(_streak, p, v * R(.93f, 1) + Vector3.Up * R(2, 7), R(.5f, 1.2f), .06f, 0, 0, A(Mul(Bone, 1.4f), .9f), 1, .05f, 0, R(0, .4f)); }
        AddDecal(1, _gp, _gn, 9, .8f, A(Mul(Bone, 1.2f), .6f));
    }

    // ---------------------------------------------------------------- speed
    void OnTurbo(in RaceEvent e)
    {
        var c = _sim.Craft[e.A]; Ground(c); var fl = _cs[e.A].Flame; var hot = Mul(fl, 2.2f);
        // The driver looks through their own hoops, so those are smaller and thinner than the ones rivals wear.
        float mine = c.Player >= 0 ? .42f : .85f, wide = c.Player >= 0 ? .72f : 1;
        AddCard(0, e.A, Hoop(3.4f, .8f), .8f, 3.1f * wide, .34f, A(hot, mine)); AddCard(0, e.A, Hoop(4.6f, .7f), .5f, 2.3f * wide, .34f, A(Mul(fl, 1.5f), .9f * mine), .07f); AddCard(6, e.A, Off(0, .2f, 3.8f), 2.0f, 3.0f * wide, .16f, A(hot, .65f * mine)); Light(e.A, new(0, .5f, 4.5f), fl, 9, 18, .35f);
        AddDecal(1, _gp, _gn, 11, .35f, A(hot, .5f)); for (int i = N(24); i > 0; i--) Spark(c.Pos.G() - c.Fwd.G() * 3.4f, c.Vel.G() * R(.35f, .8f) + Dir() * 9, R(.2f, .5f), .05f, .05f, hot);
    }

    void TickCraft(Craft c)
    {
        ref var s = ref _cs[c.Index]; var p = c.Pos.G(); var v = c.Vel.G(); var f = c.Fwd.G(); var r = c.Right.G(); var u = c.Up.G(); float sp = c.Speed / Tuning.ClassSpeed[0]; Ground(c);
        // A scrape keeps streaming between contacts, so holding a wall reads as one long spray.
        if (_sim.Time < s.ScrapeUntil && !_water)
        {
            float half = _sim.Course.Routes[c.RouteId].At(c.S).Half;
            if (half - Tuning.CraftRadius - Mathf.Abs(c.Lat) < .9f)
            {
                var n = -r * s.ScrapeSide; Scatter(p - n * 2.2f, v, n, 5 + 9 * s.ScrapeValue, .8f);
                if (R() < .35f) Smoke(p - n * 2.2f, v * .6f + n * 3, .8f, .5f, 2.2f, A(Grey, .4f), .2f);
            }
        }
        if (c.Boosting)
        {
            // Heat streaks stream off the nozzles and past the hull.
            for (int i = 0; i < 2; i++) { var o = r * R(-2.6f, 2.6f) + u * R(-.6f, 1.2f); Line(p + o - f * R(3, 5), v * .62f, R(2.5f, 6), .26f, .05f, A(Mul(s.Flame, 1.5f), .75f)); }
            if (R() < .35f) { var o = (r * R(-1, 1) + u * R(-.3f, 1)).Normalized() * R(3, 4.5f); Line(p + o + f * R(2, 14), v * .35f, R(2, 4.5f), .2f, .025f, A(Mul(Amber, .9f), .30f)); }
        }
        if (c.Draft > .35f && c.State == CraftState.Racing)
        {
            // Air drawn along a tunnel between the craft and whoever is ahead.
            float k = Mathf.Clamp((c.Draft - .35f) * 2, 0, 1);
            for (int i = N(.4f + .8f * k); i > 0; i--) { float a = R(0, Mathf.Tau), q = R(2.4f, 3.6f); var o = r * Mathf.Cos(a) * q * 1.25f + u * (Mathf.Sin(a) * q * .75f + .8f); Line(p + o + f * R(8, 24), v * .5f - o * .5f, R(2, 4.5f), .3f, .022f, A(Mul(Bone, .8f), .14f + .22f * k)); }
        }
        float hull = c.Hull / c.HullCapacity;
        if (c.State == CraftState.Wrecked)
        {
            float k = 1 - c.StateTime / Tuning.WreckTime; var q = p + u * .5f + Dir() * .8f;
            for (int i = N(2.2f); i > 0; i--) Smoke(q, v * .55f + Vector3.Up * R(2, 5) + Dir() * 2, R(1.2f, 2.2f), R(.9f, 1.4f), 2.3f, A(Soot * 1.3f, .9f), .9f * k, 0, 4);
            if (R() < .85f * k + .15f) Fire(q, v * .92f + Vector3.Up * 3 + Dir() * 2, R(.25f, .5f), R(.8f, 1.3f), .8f, Colors.White);
            if (R() < .45f) Spark(q, v * .8f + Dir() * 14, R(.3f, .8f), .05f, .05f, Hot);
        }
        else if (hull < .5f && c.State is CraftState.Racing or CraftState.Spinning)
        {
            // The big engine fails first: thin grey, then a black plume with fire licking back over the cowl. The amount is the damage read-out rivals can see.
            float k = 1 - hull * 2; var nz = _race.Visuals[c.Index].Nozzles[0]; var top = p + r * nz.X + u * (nz.Y + nz.W * .8f) - f * (nz.Z - 1.1f);
            // Little drag, so the plume hangs behind the engine and rises past the view instead of being torn away at once.
            for (int i = N(.7f + 1.3f * k); i > 0; i--) Emit(_puff, top - f * R(0, 1.2f), v * R(.95f, 1.01f) + u * R(3, 8) + r * Mathf.Sign(nz.X) * R(.5f, 4), R(.5f, .9f), R(.40f, .55f) + .4f * k, .9f, -5, A(k > .5f ? Soot * 1.1f : Grey, .8f + .2f * k), 0, 2.6f, k > .5f ? .3f : 0);
            if (k > .45f) for (int i = N(.3f + .5f * k); i > 0; i--) Fire(top - f * R(-.5f, .9f) + r * R(-.35f, .35f), v * R(.86f, .93f) + u * R(.5f, 2.5f), R(.10f, .2f), R(.16f, .30f), 1.3f, Colors.White);
            if (R() < .07f * k) for (int i = N(9); i > 0; i--) Spark(top, v * R(.78f, .9f) + Dir() * 8 + u * 3, R(.3f, .6f), .045f, .05f, Hot);
        }
        if (c.Finished && _sim.Clock - c.FinishTime < s.Salute) Salute(c, ref s, .016f);
        if (c.HitSlow > 0 && R() < .5f) Smoke(p - f * 1.5f + Dir(), v * .75f + Vector3.Up * 2, R(.6f, 1.1f), .6f, 2, A(Soot * 2, .6f), .5f);
        if (_water) Wake(c, ref s, sp, p, v, f, r);
        else if (c.Airborne == false && sp > .5f && R() < .28f * sp) // rain lifted off the road
            Spray(p - f * 2.6f + r * R(-1.6f, 1.6f) - u * (c.Height - .1f), v * .55f + Vector3.Up * R(1.5f, 4) + Dir() * 2, R(.3f, .55f), R(.6f, .9f), 1.6f, A(Mist, .16f), 1, 8);
    }

    // ---------------------------------------------------------------- water
    void Wake(Craft c, ref CraftFx s, float sp, Vector3 p, Vector3 v, Vector3 f, Vector3 r)
    {
        float h = p.Y - _gp.Y; var flat = new Vector3(p.X, _gp.Y + .1f, p.Z);
        if (!c.Airborne && h < 2.6f && sp > .15f)
        {
            float k = Mathf.Min(sp, 1.2f) * (1 + .6f * Mathf.Abs(c.Steer));
            for (int side = -1; side <= 1; side += 2)
            {
                float turn = 1 + side * -c.Steer * .5f; // the outside skid digs in
                for (int i = N(.6f * k * turn); i > 0; i--) Spray(flat + r * side * R(1.2f, 1.9f) - f * R(0, 3), v * R(.35f, .6f) + r * side * R(4, 9) + Vector3.Up * R(4, 9.5f) * k, R(.45f, .85f), R(.35f, .7f), 1.4f, A(Foam, .30f), R(0, .3f));
                for (int i = N(.9f * k * turn); i > 0; i--) Drop(flat + r * side * 1.6f - f * R(-1, 2), v * R(.5f, .8f) + r * side * R(5, 13) + Vector3.Up * R(4, 11), R(.4f, .8f), .05f, A(new(.55f, .6f, .56f), .7f));
            }
            // rooster tail
            for (int i = N(.45f * k + (c.TurboOn ? .7f : 0)); i > 0; i--) Spray(flat - f * R(3, 4.5f) + r * R(-.7f, .7f), v * R(.45f, .65f) + Vector3.Up * R(6, 13) * k, R(.6f, 1.0f), R(.5f, .9f), 1.6f, A(Foam, .22f), R(.1f, .6f));
        }
        if (_sim.Time < s.DripUntil && c.Airborne)
            for (int i = N(2.4f); i > 0; i--) Drop(p + r * R(-1.7f, 1.7f) - f * R(-2.5f, 2.8f) - Vector3.Up * .8f, v * R(.86f, .96f) + Dir() * 1.5f, R(.5f, 1), .05f, A(new(.6f, .66f, .62f), .8f));
    }
    /// <summary>A crown of water: beads outward, a white column, mist after.</summary>
    void Splash(Craft c, float k)
    {
        var v = c.Vel.G(); var p = new Vector3(c.Pos.X, _gp.Y + .1f, c.Pos.Z);
        for (int i = N(30 * k); i > 0; i--) { float a = R(0, Mathf.Tau); var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Spray(p + d * R(1.4f, 2.6f), v * R(.45f, .75f) + d * R(6, 13) * k + Vector3.Up * R(7, 15) * Mathf.Sqrt(k), R(.6f, 1.15f), R(.8f, 1.5f), 1.5f, A(Foam, .9f), R(0, .35f)); }
        for (int i = N(9 * k); i > 0; i--) Spray(p + Dir(), v * .5f + Dir() * 4 + Vector3.Up * 5, R(1.0f, 1.7f), R(1.6f, 2.4f), 1.8f, A(Mist, .4f), 1, 5);
        for (int i = N(34 * k); i > 0; i--) { var d = Dir(); d.Y = Mathf.Abs(d.Y) + .4f; Drop(p + d, v * R(.5f, .85f) + d * R(7, 18) * Mathf.Sqrt(k), R(.6f, 1.2f), .055f, A(new(.6f, .66f, .62f), .85f)); }
    }
    /// <summary>The top of the hill torn off as a craft leaves it: two fans of spray to the sides and beads thrown on ahead. Taller water throws more.</summary>
    void OffCrest(Craft c)
    {
        if (!Near(c.Pos.G())) return; Ground(c); if (!_water) return;
        float k = Mathf.Clamp((_gp.Y - _sim.Water!.BaseY) * .3f, 0, 1.2f); if (k < .2f) return; var v = c.Vel.G(); var r = c.Right.G(); var p = new Vector3(c.Pos.X, _gp.Y + .1f, c.Pos.Z);
        for (int i = N(26 * k); i > 0; i--) { float side = R() < .5f ? -1 : 1; Spray(p + r * side * R(1.2f, 3.2f) - c.Fwd.G() * R(0, 4), v * R(.5f, .8f) + r * side * R(3, 12) + Vector3.Up * R(4, 11) * k, R(.6f, 1.1f), R(.6f, 1.2f), 1.5f, A(Foam, .7f), R(0, .35f)); }
        for (int i = N(24 * k); i > 0; i--) Drop(p + r * R(-2, 2), v * R(.75f, 1.02f) + r * R(-6, 6) + Vector3.Up * R(3, 11) * k, R(.5f, 1), .055f, A(new(.6f, .66f, .62f), .85f));
    }
    void OnLanded(in RaceEvent e)
    {
        var c = _sim.Craft[e.A]; Ground(c); float k = Mathf.Clamp(e.Value / 1.3f, .15f, 1.3f); if (_water) { Splash(c, k); return; }
        var v = c.Vel.G(); var p = c.Pos.G() - c.Up.G() * (c.Height - .2f); AddDecal(0, p + v * .05f, _gn, 6 * k + 2, .4f, A(new(1, .85f, .65f), .6f));
        Scatter(p, v, Vector3.Up, 34 * k, .5f); for (int i = N(20 * k); i > 0; i--) { var d = Dir(); d.Y = .1f; Smoke(p + d * 1.5f, v * .7f + d * R(6, 14), R(.4f, .9f), R(.6f, 1), 1.7f, A(new(.6f, .53f, .44f), .55f), 0, 0, .3f); }
    }
    void OnWaterWall(Craft c)
    {
        // The sheet goes up along the whole line of the wall, 9 m behind the craft.
        Ground(c); var f = new Vector3(c.Fwd.X, 0, c.Fwd.Z).Normalized(); var r = f.Cross(Vector3.Up); var o = c.Pos.G() - f * 8;
        for (int i = N(80); i > 0; i--)
        { float x = R(-1, 1); var p = o + r * x * Tuning.WallHalfWidth; p.Y = _gp.Y; float up = R(9, 20) * (1 - .45f * x * x); Spray(p, f * R(-3, 6) + r * x * 4 + Vector3.Up * up, R(.7f, 1.4f), R(1.1f, 2.1f), 1.4f, A(Foam, .9f), R(0, .4f)); }
        for (int i = N(70); i > 0; i--) { float x = R(-1, 1); var p = o + r * x * Tuning.WallHalfWidth; p.Y = _gp.Y; Drop(p, f * R(-6, 6) + Vector3.Up * R(10, 24), R(.8f, 1.5f), .07f, A(new(.62f, .68f, .64f), .85f)); }
    }
    /// <summary>Beads thrown off a wall's crest. The mist there belongs to WallSpray.</summary>
    void TickWater()
    {
        if (_sim.Water == null) return;
        foreach (var w in _sim.Water.Walls)
        {
            float amp = WaterField.WallAmp(w); if (amp < 1) continue;
            var r = new Vector3(-w.Dir.Y, 0, w.Dir.X); var f = new Vector3(w.Dir.X, 0, w.Dir.Y); if (!Near(new(w.Pos.X, _sim.Water.BaseY, w.Pos.Y))) continue;
            for (int i = N(2.4f * amp / Tuning.WallHeight); i > 0; i--)
            {
                float x = R(-1, 1) * Tuning.WallHalfWidth * 1.05f; var p = new Vector3(w.Pos.X, 0, w.Pos.Y) + r * x + f * R(-.8f, .8f); p.Y = _sim.Water.Height(p.X, p.Z, _sim.Time); _gn = Vector3.Up; _gp = new(p.X, p.Y - amp, p.Z);
                Drop(p, f * R(-9, 0) + Vector3.Up * R(3, 9), R(.5f, 1), .06f, A(new(.6f, .66f, .62f), .8f));
            }
        }
    }

    // ---------------------------------------------------------------- finish
    void OnFinish(in RaceEvent e)
    {
        var c = _sim.Craft[e.A]; if (!Near(c.Pos.G())) return;
        Ground(c); ref var s = ref _cs[e.A]; s.Salute = c.Player >= 0 || c.Place == 1 ? 2.4f : .5f; Salute(c, ref s, .16f);
    }
    /// <summary>
    /// Scrapyard confetti: cutting-torch fountains along both barriers, with chips of the winner's paint.
    /// They run along beside the craft, so the finish orbit has them in view the whole way round.
    /// </summary>
    void Salute(Craft c, ref CraftFx s, float dt)
    {
        var route = _sim.Course.Routes[c.RouteId]; var v = c.Vel.G();
        for (int side = -1; side <= 1; side += 2)
        {
            var fr = route.At(c.S + R(-14, 30)); var r = fr.Right.G(); var up = fr.Up.G(); var b = fr.Pos.G() + r * side * Mathf.Min(fr.Half - 1, 11);
            for (int i = N(210 * dt); i > 0; i--)
            {
                float q = R(); var col = q < .55f ? Hot : q < .8f ? Mul(Bone, 2.4f) : new Color(3.4f, .55f, .3f);
                Emit(_streak, b, v * R(.55f, .95f) - r * side * R(1, 11) + up * R(9, 23) + Dir() * 3, R(.8f, 1.8f), R(.04f, .07f), .3f, 13, col, 0, .04f, 0);
            }
            for (int i = N(60 * dt); i > 0; i--) { float q = R(); Emit(_shard, b, v * R(.6f, .92f) - r * side * R(1, 9) + up * R(9, 18) + Dir() * 3, R(1.6f, 2.8f), R(.10f, .22f), .4f, 9, q < .4f ? s.Paint : q < .7f ? s.Trim : q < .85f ? Bone : Amber, 0, .8f, 0); }
        }
    }
}
