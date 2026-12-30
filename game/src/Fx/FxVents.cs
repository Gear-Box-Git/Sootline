using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>Burning vents in the road: a glow and hissing smoke that grow while they load, then a column of flame. The glow grows smoothly and never flashes.</summary>
public partial class FxDirector
{
    void VentAt(int i, out Vector3 p, out Vector3 up) { var v = _sim.Course.Vents[i]; var f = _sim.Course.Main.At(v.S); p = (f.Pos + f.Right * v.Lat).G(); up = f.Up.G(); _gp = f.Pos.G(); _gn = up; _water = false; }
    void OnVent(in RaceEvent e)
    {
        VentAt(e.C, out var p, out var up); if (!Near(p, 300)) return;
        Light(-1, p + up * 3, new(1, .55f, .22f), Settings.ReducedFlash ? 2 : 4, 26, Tuning.VentBlow);
        AddDecal(2, p, up, 4.2f, 4, new(1, 1, 1, .8f));
        for (int i = N(20); i > 0; i--) Spark(p + Dir() * 1.5f, up * R(14, 34) + Dir() * 7, R(.4f, 1.1f), .05f, .05f, Hot);
    }
    void TickVents()
    {
        if (!_sim.Config.Weapons || !_sim.Started) return;
        for (int i = 0; i < _sim.Course.Vents.Length; i++)
        {
            float left = _sim.VentIn(i); if (left > Tuning.VentWarn) continue;
            VentAt(i, out var p, out var up); if (!Near(p, 300)) continue;
            if (left > 0)
            {
                float k = 1 - left / Tuning.VentWarn;
                for (int n = N(.25f + .7f * k); n > 0; n--) Smoke(p + new Vector3(R(-2.6f, 2.6f), .2f, R(-2.6f, 2.6f)), up * R(5, 11) * (.5f + k), R(.4f, .8f), R(.4f, .8f), 1.8f, A(Grey, .5f), k);
                if (R() < .5f * k) Spark(p + new Vector3(R(-2, 2), .2f, R(-2, 2)), up * R(5, 12) + Dir() * 2, R(.2f, .5f), .04f, .04f, Hot);
                continue;
            }
            for (int n = N(2.6f); n > 0; n--) Fire(p + new Vector3(R(-2.3f, 2.3f), R(0, 1.5f), R(-2.3f, 2.3f)), up * R(16, 32) + Dir() * 2, R(.28f, .55f), R(1.1f, 2.0f), 1.5f, Mul(Colors.White, Settings.ReducedFlash ? .5f : .9f));
            if (R() < .3f) Smoke(p + up * R(7, 11), up * R(5, 9) + Dir() * 2, R(.8f, 1.5f), R(1.5f, 2.4f), 1.8f, A(Soot, .5f), .3f);
        }
    }
    /// <summary>The grate glows before it blows, so it can be read from far off, before any smoke is close enough to see.</summary>
    void PresentVents()
    {
        if (!_sim.Config.Weapons || !_sim.Started) return;
        for (int i = 0; i < _sim.Course.Vents.Length; i++)
        {
            float left = _sim.VentIn(i); if (left > Tuning.VentWarn) continue;
            VentAt(i, out var p, out var up); if (!Near(p, 420)) continue;
            float k = left > 0 ? 1 - left / Tuning.VentWarn : 1; Pool(p, up, 5.5f, A(new(2.4f, .75f, .16f), .25f + .75f * k), 2); Halo(p + up * (.6f + 2.4f * k), 2 + 3 * k, A(new(1.8f, .7f, .2f), .5f * k));
            if (left > 0) continue;
            // A standing column, so the flame reads as a wall from far off and does not depend on how many particles the quality allows.
            float rise = Mathf.Clamp(-left * 7, 0, 1) * Mathf.Clamp((Tuning.VentBlow + left) * 5, 0, 1), dim = Settings.ReducedFlash ? .25f : .45f;
            for (int n = 0; n < 6; n++) Halo(p + up * (1 + 1.9f * n) * rise, (5.6f - .45f * n) * (.92f + .08f * Mathf.Sin(_now * 9 + n * 2 + i)), A(new(2.2f, .85f - .06f * n, .2f), dim * rise * (1 - .11f * n)));
        }
    }
}
