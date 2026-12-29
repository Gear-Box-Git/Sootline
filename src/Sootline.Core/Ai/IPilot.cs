namespace Sootline.Core;

/// <summary>Anything that turns race state into input. Rivals use only this, so they obey player rules.</summary>
public interface IPilot { CraftInput Think(RaceSim sim, Craft me); }

/// <summary>Plain centre-line driver for tests and tuning. Not a rival.</summary>
public sealed class CruisePilot : IPilot
{
    public CraftInput Think(RaceSim sim, Craft me)
    {
        var r = sim.Course.Routes[me.RouteId]; float look = 12 + me.Speed * .32f;
        float s = me.S + look; float lane = (me.Index % 3 - 1) * 3.5f;
        if (!r.IsMain && s > r.Length) { s = r.ToMain(r.Length) + s - r.Length; r = sim.Course.Main; }
        var f = r.At(s);
        var to = f.Pos + f.Right * lane - me.Pos;
        float ang = MathF.Atan2(System.Numerics.Vector3.Dot(to, me.Right), System.Numerics.Vector3.Dot(to, me.Fwd));
        // Tightest bend within braking distance, not just at one point ahead.
        float curv = 0; for (int i = 0; i < 6; i++) curv = MathF.Max(curv, MathF.Abs(r.At(me.S + me.Speed * i * .24f).Curvature));
        float safe = MathF.Sqrt(120f / MathF.Max(1e-4f, curv));
        float ab = MathX.Clamp01((MathF.Abs(ang) - .16f) * 5);
        return new CraftInput { Accel = me.Speed > safe * 1.06f ? 0 : 1, Brake = me.Speed > safe * 1.12f ? .7f : 0, Steer = Math.Clamp(ang * 3.6f, -1, 1), AirLeft = ang < 0 ? ab : 0, AirRight = ang > 0 ? ab : 0, Turbo = MathF.Abs(curv) < .002f && me.TurboTank > .5f };
    }
}
