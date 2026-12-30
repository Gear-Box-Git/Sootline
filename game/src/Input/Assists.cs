using System.Numerics;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>
/// Optional driving help for one player. It only edits that player's CraftInput, so the race rules and rivals never know.
/// Help fades as the player steers: with hands off it holds the road, at full lock the player has the last word.
/// </summary>
public sealed class Assists
{
    float _steer, _brake;
    public CraftInput Apply(RaceSim sim, Craft me, CraftInput i, bool steer, bool brake, bool auto)
    {
        if (me.State != CraftState.Racing || !sim.Started) { _steer = _brake = 0; return i; }
        var route = sim.Course.Routes[me.RouteId];
        float p = Math.Clamp(i.Steer, -1, 1), hands = MathF.Abs(p);

        // Slow for the corner ahead. Uses the steering limit of the craft, not a painted line.
        float want = 0;
        if (steer || brake)
        {
            for (float d = 0; d < 30 + me.Speed * 2.2f; d += 14)
            {
                float k = MathF.Abs(Ahead(sim, route, me.S + d).Curvature);
                float safe = SafeSpeed(k, me.Stats.Grip), room = MathF.Max(0, d - me.Speed * .15f);
                float over = me.Speed * me.Speed - safe * safe - 2 * Tuning.BrakeDecel * .55f * room;
                if (over > 0) want = MathF.Max(want, MathX.Clamp01(over / (safe * safe) * 2.2f));
            }
        }
        _brake = MathX.Damp(_brake, brake ? want : 0, want > _brake ? 14 : 6, Tuning.Dt);
        if (auto && i.Brake < .1f) i.Accel = 1;
        if (_brake > .03f) { i.Accel *= 1 - MathX.Clamp01(_brake * 2.5f); i.Brake = MathF.Max(i.Brake, _brake * .85f); if (_brake > .3f) i.Turbo = false; }

        if (steer)
        {
            // Hold the lane the player chose, but keep off the edges, and aim at a buoy gate when one is close.
            float look = 14 + me.Speed * .34f; var f = Ahead(sim, route, me.S + look);
            float lane = Math.Clamp(me.Lat, -(f.Half - 6), f.Half - 6);
            if (route.IsMain && sim.Course.Gates.Length > 0)
            {
                var g = sim.Course.Gates[me.NextGate]; float to = sim.Course.Main.Closed ? MathX.LoopDelta(me.S, g.S, sim.Course.LapLength) : g.S - me.S;
                if (to is > 0 and < 320) { float edge = g.HalfGap * .5f; lane = MathX.Lerp(lane, Math.Clamp(lane, g.Lat - edge, g.Lat + edge), MathX.Clamp01((320 - to) / 160)); }
            }
            var aim = f.Pos + f.Right * lane - me.Pos;
            float ang = MathF.Atan2(Vector3.Dot(aim, me.Right), Vector3.Dot(aim, me.Fwd));
            float line = Math.Clamp(ang * 3.4f, -1, 1);
            // Agreeing with the player costs nothing; disagreeing gives way quickly.
            float k = line * p >= 0 ? 1 - hands * .5f : MathF.Pow(1 - hands, 1.5f);
            // Close to a wall and still heading for it: lean away even against the stick, though never fully.
            var here = route.At(me.S); float side = MathF.Sign(me.Lat), gap = here.Half - Tuning.CraftRadius - MathF.Abs(me.Lat), closing = Vector3.Dot(me.Vel, here.Right) * side;
            float danger = here.Kind == SurfaceKind.Water ? 0 : MathX.Clamp01(1 - gap / MathF.Max(1, closing * .55f)) * (closing > 1 ? 1 : 0);
            _steer = MathX.Damp(_steer, line * k * .9f - side * danger * .55f, 12, Tuning.Dt);
            i.Steer = Math.Clamp(p + _steer, -1, 1);
            float ab = MathX.Clamp01((MathF.Abs(ang) - .13f) * 5f) * MathF.Abs(k);
            if (ang < 0) i.AirLeft = MathF.Max(i.AirLeft, ab); else i.AirRight = MathF.Max(i.AirRight, ab);
        }
        else _steer = 0;
        return i;
    }
    /// <summary>Highest speed at which the craft can still turn this tightly, with a margin.</summary>
    static float SafeSpeed(float curvature, float grip)
    {
        if (curvature < 1e-4f) return 400;
        float v = 60;
        for (int n = 0; n < 4; n++) v = (MathX.Lerp(Tuning.YawLow, Tuning.YawHigh, MathX.Clamp01(v / Tuning.ClassSpeed[3])) * MathF.Sqrt(grip) + Tuning.AirBrakeYaw * .5f) * .6f / curvature;
        return MathF.Max(24, v);
    }
    /// <summary>Course frame ahead, carrying on to the main road where a branch ends.</summary>
    static TrackFrame Ahead(RaceSim sim, Route r, float s) => !r.IsMain && s > r.Length ? sim.Course.Main.At(r.ToMain(r.Length) + s - r.Length) : r.At(s);
}
