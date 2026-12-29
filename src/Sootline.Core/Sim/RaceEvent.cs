using System.Numerics;
namespace Sootline.Core;

public enum Ev : byte
{
    CountdownBeep, Go, LapDone, FinalLap, Finished, RaceOver, Overtake,
    PadTaken, Fired, RocketHit, RocketBlocked, RocketReflected, RocketCovered, RocketExpired, Warning,
    Slammed, SlamHit, Bump, WallHit, Wrecked, Rejoined, Reset, TurboOn, TurboEmpty, ShieldUp, ShieldEmpty,
    StrikeWarn, Strike, ChargePassed, ChargeGrounded, ChargeBurst, ChargeTick,
    WaterWall, WaterWallHit, Launched, Landed, GateMissed, GatePassed, Eliminated
}
/// <summary>A = who did it. B = who it happened to (or -1). For RocketCovered, A shielded, B was saved, C fired. For ChargeBurst, A passed it (-1 if nobody) and B held it.</summary>
public readonly record struct RaceEvent(Ev Kind, int A, int B, float Value, Vector3 Pos, int C = -1);
