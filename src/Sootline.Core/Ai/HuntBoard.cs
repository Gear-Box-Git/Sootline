using System.Numerics;
namespace Sootline.Core;

/// <summary>What an attentive pilot saw of another craft a moment ago.</summary>
public struct Sighting
{
    public Vector3 Pos, Vel;
    public float S, Lat, Speed, LatSpeed;
    public double Progress;
    public short Route;
    public bool Shield, Charged, Down, Shaken, Out, Airborne;
}

/// <summary>
/// One per race, shared by all its rivals. It keeps a short memory of where everyone was, so reactions can lag, and
/// it enforces the fairness rule: at most two rivals hunt one craft, and a craft that was just hit is left alone.
/// </summary>
public sealed class HuntBoard
{
    public const int MaxHunters = 2;
    const int Memory = 64;
    readonly RaceSim _sim; readonly Sighting[] _seen; readonly int _n; int _head = -1, _filled; float _at = -1;
    // Each rival has at most one quarry.
    readonly int[] _quarry; readonly float[] _until; readonly float[] _calm;
    readonly float _breather;
    /// <summary>Running totals per craft, so pilots notice hits without keeping event lists.</summary>
    public int[] HitCount { get; } public int[] LastHitBy { get; }
    /// <summary>Rockets each craft has thrown back.</summary>
    public int[] Backs { get; }
    /// <summary>Hits landed by [attacker * n + victim].</summary>
    public int[] Landed { get; }

    public HuntBoard(RaceSim sim, Difficulty difficulty = Difficulty.Normal)
    {
        _sim = sim; _n = sim.Craft.Length; _seen = new Sighting[_n * Memory];
        _quarry = new int[_n]; Array.Fill(_quarry, -1); _until = new float[_n]; _calm = new float[_n];
        HitCount = new int[_n]; LastHitBy = new int[_n]; Landed = new int[_n * _n]; Backs = new int[_n];
        _breather = difficulty switch { Difficulty.Easy => 9f, Difficulty.Normal => 5f, _ => 4f };
    }

    /// <summary>Called by every rival; does its work once per tick.</summary>
    public void Refresh()
    {
        if (_sim.Time == _at) return;
        _at = _sim.Time; float now = _at;
        foreach (var e in _sim.Events)
        {
            if (e.Kind == Ev.RocketReflected) Backs[e.A]++;
            int victim = e.Kind switch
            {
                Ev.RocketHit or Ev.SlamHit or Ev.WaterWallHit or Ev.ChargeBurst or Ev.Wrecked => e.B,
                _ => -1
            };
            if (victim < 0) continue;
            _calm[victim] = MathF.Max(_calm[victim], now + _breather);
            // Everyone breaks off once the blow has landed.
            for (int i = 0; i < _n; i++) if (_quarry[i] == victim) _until[i] = MathF.Min(_until[i], now);
            if (e.Kind == Ev.Wrecked) continue;
            HitCount[victim]++; LastHitBy[victim] = e.A;
            if (e.A >= 0) Landed[e.A * _n + victim]++;
        }
        for (int i = 0; i < _n; i++) if (_quarry[i] >= 0 && _until[i] <= now) _quarry[i] = -1;
        // A shot in the air is still a hunt.
        foreach (var r in _sim.Rockets)
            if (!r.Reflected && r.Aim >= 0) { if (_quarry[r.Owner] != r.Aim) Claim(r.Owner, r.Aim); _until[r.Owner] = MathF.Max(_until[r.Owner], now + .1f); }

        _head = (_head + 1) % Memory; _filled = Math.Min(_filled + 1, Memory);
        int at = _head * _n;
        for (int i = 0; i < _n; i++)
        {
            var c = _sim.Craft[i]; ref var s = ref _seen[at + i];
            s.Pos = c.Pos; s.Vel = c.Vel; s.S = c.S; s.Lat = c.Lat; s.Speed = c.Speed; s.Progress = c.Progress; s.Route = (short)c.RouteId;
            var smp = _sim.Course.Routes[c.RouteId].Samples; int k = Math.Clamp((int)(c.S / _sim.Course.Routes[c.RouteId].SampleStep), 0, smp.Length - 1);
            s.LatSpeed = Vector3.Dot(c.Vel, smp[k].Right);
            s.Shield = c.ShieldUp; s.Charged = c.Charged; s.Airborne = c.Airborne;
            s.Down = c.State is CraftState.Wrecked or CraftState.Spinning; s.Out = c.State is CraftState.Finished or CraftState.Eliminated or CraftState.Waiting;
            s.Shaken = c.HitSlow > 0 || c.Protect > 0;
        }
    }

    /// <summary>A shot can go to someone else than was meant, when they slip into the sights as it leaves. It counts at once, and whoever is one too many and has nothing in the air lets go.</summary>
    void Claim(int hunter, int target)
    {
        _quarry[hunter] = target; _until[hunter] = 0;
        for (int i = 0; i < _n && Hunters(target) > MaxHunters; i++) if (i != hunter && _quarry[i] == target && !Shooting(i, target)) _quarry[i] = -1;
    }
    bool Shooting(int hunter, int target) { foreach (var r in _sim.Rockets) if (r.Owner == hunter && r.Aim == target && !r.Reflected) return true; return false; }

    /// <summary>Craft i as it looked some ticks ago.</summary>
    public ref readonly Sighting See(int i, int ticksAgo)
    {
        ticksAgo = Math.Clamp(ticksAgo, 0, _filled - 1);
        return ref _seen[(_head - ticksAgo + Memory) % Memory * _n + i];
    }

    public int Quarry(int hunter) => _quarry[hunter];
    /// <summary>Rivals now hunting this craft.</summary>
    public int Hunters(int target) { int k = 0; for (int i = 0; i < _n; i++) if (_quarry[i] == target) k++; return k; }
    public bool Resting(int target) => _calm[target] > _sim.Time;
    public bool Open(int hunter, int target) => _quarry[hunter] == target || (!Resting(target) && Hunters(target) < MaxHunters);
    /// <summary>Takes or renews a hunt. False if the craft has its two hunters, is being given a breather, or a shot at someone else is still flying.</summary>
    public bool Hunt(int hunter, int target, float seconds)
    {
        if (_quarry[hunter] != target)
        {
            if (!Open(hunter, target)) return false;
            foreach (var r in _sim.Rockets) if (r.Owner == hunter && !r.Reflected && r.Aim >= 0 && r.Aim != target) return false;
            _quarry[hunter] = target; _until[hunter] = 0;
        }
        _until[hunter] = MathF.Max(_until[hunter], _sim.Time + seconds);
        return true;
    }
    public void Drop(int hunter) => _quarry[hunter] = -1;
}
