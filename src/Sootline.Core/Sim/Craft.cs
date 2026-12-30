using System.Numerics;
using System.Reflection;
namespace Sootline.Core;

/// <summary>One tick of pilot intent. Players and rivals both drive only through this.</summary>
public struct CraftInput
{
    /// <summary>-1 left .. 1 right.</summary>
    public float Steer;
    public float Accel, Brake, AirLeft, AirRight;
    public bool Turbo, Fire, Shield, Slam, LookBack;
}

public enum CraftState : byte { Racing, Spinning, Wrecked, Resetting, Finished, Eliminated,
    /// <summary>Held back by RaceConfig.Wait: not on the course, cannot touch or be touched.</summary>
    Waiting }

/// <summary>Full simulation state of one craft. Presentation reads it and never writes it.</summary>
public sealed class Craft
{
    public required int Index { get; init; }
    /// <summary>Pilot id such as "seven" or "vex".</summary>
    public required string PilotId { get; init; }
    public required CraftStats Stats { get; init; }
    /// <summary>Local player number 0-3, or -1 for a computer pilot.</summary>
    public int Player { get; init; } = -1;
    public int Team { get; init; } = -1;
    public bool HasMast { get; init; }

    public Vector3 Pos, Vel, Fwd = -Vector3.UnitZ, Up = Vector3.UnitY;
    public Vector3 Right => Vector3.Cross(Fwd, Up);
    public CraftInput Input;
    /// <summary>Smoothed steer, also used for visual roll.</summary>
    public float Steer;
    public float Speed;
    public float ForwardSpeed;
    public CraftState State;
    public float StateTime;

    // Course position
    public int RouteId; public float S, Lat, Height;
    /// <summary>Unwrapped main-route distance since the start line. Negative on the grid.</summary>
    public double Progress;
    /// <summary>1-based lap. 0 before first crossing the line.</summary>
    public int Lap; public float LapStart; public float LastLap, BestLap = float.PositiveInfinity;
    public int Place = 1; public float FinishTime = float.PositiveInfinity; public int NextGate; public int GatesMissed;
    public bool Airborne; public float AirTime;

    // Systems
    public float TurboTank = Tuning.TurboTank, ShieldTank = Tuning.ShieldTank, Hull = Tuning.Hull;
    /// <summary>Seconds left of a free push, and seconds until a vent can touch this craft again.</summary>
    public float Surge, VentRest;
    public bool Boosting => TurboOn || Surge > 0;
    public bool TurboOn, ShieldUp; public float ShieldAge = 99;
    /// <summary>True after the shield runs dry, until the button is released.</summary>
    public bool ShieldLocked;
    readonly PadKind[] _shots = new PadKind[Tuning.MaxShots];
    public int ShotCount { get; private set; }
    public PadKind Shot(int i) => _shots[i];
    public float FireCd, SlamCd, SlamAnim, HitSlow, Protect, WaterSlow, Draft;
    public float StuckTime; public int Wrecks, HitsTaken, HitsLanded;
    /// <summary>Drives reduced control after a hit. 0..1.</summary>
    public float Wobble;
    public float SpinAngle;
    /// <summary>Counts down after a slam lands. Hitting a wall while shoved hurts more.</summary>
    public float ShoveTime; public int ShoveBy = -1;
    public bool Finished; public float OutTime;
    /// <summary>Knocked out of a race with more than one player in it. Such a player comes back to drive on with shield and slam, but has no place to win.</summary>
    public bool Salvage; internal float Astray;
    /// <summary>Out of the running, whether gone from the road or back as salvage.</summary>
    public bool Out => Salvage || State == CraftState.Eliminated;
    public int Quarter;
    internal bool TurboWas;
    bool _firePrev, _slamPrev;

    // Storm charge
    public bool Charged; public float ChargeLeft, ChargeImmune; public int ChargeFrom = -1; public bool FinishedCharged;

    public bool Active => State is CraftState.Racing or CraftState.Spinning;
    /// <summary>On the road and still in the running: worth a rocket or a charge.</summary>
    public bool Fair => Active && !Salvage;
    public bool CanBeHit => State == CraftState.Racing && Protect <= 0;
    public float TurboCapacity => Tuning.TurboTank * Stats.Turbo;
    public float ShieldCapacity => Tuning.ShieldTank * Stats.Shield;
    public float HullCapacity => Tuning.Hull * Stats.Hull;
    public bool TryLoad(PadKind k) { if (ShotCount >= Tuning.MaxShots) return false; _shots[ShotCount++] = k; return true; }
    public PadKind TakeShot() { var k = _shots[0]; for (int i = 1; i < ShotCount; i++) _shots[i - 1] = _shots[i]; ShotCount--; return k; }
    public void DropShots() => ShotCount = 0;
    /// <summary>Takes over every changing value of a newly made craft, so nothing can be forgotten when a field is added. Restart only: it is slow.</summary>
    internal void ResetTo(Craft fresh) { foreach (var f in typeof(Craft).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)) f.SetValue(this, f.GetValue(fresh)); }
    internal bool FireEdge() { bool e = Input.Fire && !_firePrev; _firePrev = Input.Fire; return e; }
    internal bool SlamEdge() { bool e = Input.Slam && !_slamPrev; _slamPrev = Input.Slam; return e; }
}

public sealed class Rocket(int craft)
{
    public int Id; public PadKind Kind; public int Owner; public bool Reflected;
    /// <summary>The craft it is likeliest to meet, or -1. It can change in flight, and need not be the one it was fired at.</summary>
    public int Target = -1;
    /// <summary>The craft it was fired at, or -1. A Hound follows it.</summary>
    public int Aim = -1;
    public Vector3 Pos, Vel; public int RouteId; public float S, Lat, Age; public bool Dead;
    /// <summary>World speed it is burning up to, and how fast it gets there. Zero burn: already there.</summary>
    public float Top, Burn;
    /// <summary>Seconds until it reaches Target, counting the speed it has still to gain. Large when not closing.</summary>
    public float TimeToTarget = 99;
    /// <summary>Seconds until it reaches each craft in its path, <see cref="Never"/> for the rest. Several can be in the path while it is unsure. Warnings, rings and shields go by this.</summary>
    public readonly float[] Impact = NewImpact(craft);
    public const float Never = 99;
    static float[] NewImpact(int n) { var a = new float[n]; Array.Fill(a, Never); return a; }
    /// <summary>One bit for each craft that has been sent an Ev.Warning.</summary>
    public int Told;
}
