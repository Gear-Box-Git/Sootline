using Sootline.Core;
namespace Sootline.Game;

/// <summary>
/// Teaches the event's lessons. A prompt waits until its situation comes up, stays until the player has done the thing, and is
/// never shown again once done. Doing it unprompted counts too.
/// </summary>
public sealed class LessonDesk
{
    sealed class Item { public required Lesson L; public int Count; public float Shown; public bool Done; }
    /// <summary>For tests: every prompt put up, with the race clock.</summary>
    public static Action<string, float>? Told;
    readonly Hud _hud; readonly Core.Craft _me; readonly Campaign? _c; readonly List<Item> _items; Item? _now; float _rest = 1, _seen;
    public LessonDesk(Hud hud, Core.Craft me, IEnumerable<Lesson> lessons, Campaign? campaign)
    { _hud = hud; _me = me; _c = campaign; _items = [.. lessons.Where(l => campaign?.Knows(l.Skill) != true).Select(l => new Item { L = l })]; }

    public void Tick(RaceSim sim)
    {
        if (_items.Count == 0) return;
        foreach (var e in sim.Events)
            foreach (var i in _items)
            {
                if (i.Done || e.Kind != i.L.DoneOn) continue;
                // A strike happens to you; everybody sees somebody go out; all else you do yourself.
                bool mine = i.L.DoneOn == Ev.Strike ? e.B == _me.Index : i.L.DoneOn is Ev.Eliminated or Ev.Go || e.A == _me.Index;
                if (mine && ++i.Count >= i.L.Times && !Telling(i.L.Skill)) Finish(i);
            }
        if (_me.Finished || !_me.Active) { if (_now != null) { _hud.ShowPrompt(""); _now = null; } return; }
        const float dt = Tuning.Dt; _rest -= dt;
        if (_now is { } n)
        {
            n.Shown += dt; _seen += dt; float life = Telling(n.L.Skill) ? 6 : n.L.Seconds;
            if (n.Done || n.Shown >= life) { if (Telling(n.L.Skill)) Finish(n); n.Done = true; Clear(); }
            // The moment has passed: put it away and bring it back next time.
            else if (_seen > 3 && !Arises(n.L.Skill, sim, true)) Clear();
            return;
        }
        if (_rest > 0 || !sim.Started) return;
        foreach (var i in _items) if (!i.Done && Arises(i.L.Skill, sim, false)) { _now = i; _seen = 0; _hud.ShowPrompt(i.L.Prompt, 90); Told?.Invoke(i.L.Prompt, sim.Clock); return; }
    }
    void Clear() { _now = null; _rest = 1.2f; _hud.ShowPrompt(""); }
    void Finish(Item i) { i.Done = true; _c?.Learn(i.L.Skill); }
    /// <summary>Facts to read rather than things to do. They count as learnt once they have been up for six seconds.</summary>
    static bool Telling(Skill s) => s is Skill.Elimination or Skill.Strike or Skill.Teams or Skill.DoubleCharge or Skill.Wake or Skill.Everything or Skill.LongHaul or Skill.Duel;

    /// <summary>Is now the time for this one? stay is true while it is already up, and is easier to meet.</summary>
    bool Arises(Skill k, RaceSim sim, bool stay)
    {
        var me = _me; var route = sim.Course.Routes[me.RouteId]; float t = sim.Clock;
        switch (k)
        {
            case Skill.Steer: return t > .4f;
            case Skill.AirBrake: return Bend(route, me.S + me.Speed * .4f, me.Speed * 1.6f) > .0042f;
            case Skill.Turbo: return me.TurboTank > .4f && Bend(route, me.S, me.Speed * 1.6f + 40) < .0022f && me.Speed > 30;
            case Skill.Rockets: return me.ShotCount > 0 || PadNear(sim, stay ? 400 : 260);
            case Skill.Shield: return Hunted(sim) || t > 25;
            case Skill.Reflect: return Hunted(sim) || t > 45 && Near(sim, 60, false);
            case Skill.Slam: return me.SlamCd <= 0 && Near(sim, stay ? 22 : 13, false);
            case Skill.Strike: return me.Charged || sim.PendingStrike.craft == me.Index;
            case Skill.PassCharge: return me.Charged && Taught(Skill.Strike);
            case Skill.DoubleCharge: return me.Charged || t > 30;
            case Skill.GroundCharge: return me.Charged && me.ChargeLeft < 5 && sim.PassTarget(me) < 0;
            case Skill.Cover: return Near(sim, stay ? 26 : 16, true);
            case Skill.Swell: return Wet(route, me) && me.Speed > 30;
            case Skill.Gates: return sim.Course.Gates.Length > 0 && Wet(route, me) && t > 1;
            case Skill.WaterWall: return Wet(route, me) && me.SlamCd <= 0 && Behind(sim, 45);
            case Skill.Wake: return me.Lap >= 2;
            default: return t > 1.2f;
        }
    }
    bool Taught(Skill s) { foreach (var i in _items) if (i.L.Skill == s) return i.Done || i.Shown > 0 && i != _now; return true; }
    static float Bend(Route r, float s, float ahead) { float m = 0; for (float d = 0; d < ahead; d += 16) m = MathF.Max(m, MathF.Abs(r.At(s + d).Curvature)); return m; }
    static bool Wet(Route r, Core.Craft me) => r.At(me.S).Kind == SurfaceKind.Water;
    bool PadNear(RaceSim sim, float ahead)
    {
        foreach (var p in sim.Course.Pads) { if (p.Kind == PadKind.Turbo || p.Route != _me.RouteId) continue; float d = sim.Course.Main.Closed && p.Route == 0 ? MathX.LoopDelta(_me.S, p.S, sim.Course.LapLength) : p.S - _me.S; if (d > 0 && d < ahead) return true; }
        return false;
    }
    bool Hunted(RaceSim sim) { foreach (var r in sim.Rockets) if (r.Target == _me.Index && r.Owner != _me.Index && !r.Dead) return true; return false; }
    bool Near(RaceSim sim, float reach, bool partner)
    { foreach (var o in sim.Craft) if (o != _me && o.Active && (o.Team >= 0 && o.Team == _me.Team) == partner && System.Numerics.Vector3.DistanceSquared(o.Pos, _me.Pos) < reach * reach) return true; return false; }
    bool Behind(RaceSim sim, float reach) { foreach (var o in sim.Craft) if (o != _me && o.Active && _me.Progress - o.Progress is > 4 and var d && d < reach) return true; return false; }
}
