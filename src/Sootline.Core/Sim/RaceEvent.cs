using System.Numerics;
namespace Sootline.Core;

public enum Ev : byte
{
    CountdownBeep, Go, LapDone, FinalLap, Finished, RaceOver, Overtake,
    PadTaken, Fired, RocketHit, RocketBlocked, RocketReflected, RocketCovered, RocketExpired, Warning,
    Slammed, SlamHit, Bump, WallHit, Wrecked, Rejoined, Reset, TurboOn, TurboEmpty, ShieldUp, ShieldEmpty,
    StrikeWarn, Strike, ChargePassed, ChargeGrounded, ChargeBurst, ChargeTick,
    WaterWall, WaterWallHit, Launched, Landed, GateMissed, GatePassed, Eliminated,
    WallSlam, Arrived, Salvaged,
    Surge, VentBlow, VentHit
}
/// <summary>A = who did it. B = who it happened to (or -1). For WallSlam, A shoved B into a wall and Value is the extra damage; it follows that SlamHit within a second.
/// For Salvaged, player craft A is back on the road after going out, ahead of B; Value is 1 when it had only lost touch with the field.
/// For Surge, A got a short push and Value is its length in seconds. For VentBlow, C is the vent and nobody is named. For VentHit, B was caught by vent C and nobody is to blame.
/// For Arrived, A was held back and has just joined the race ahead of B.
/// For Warning, A fired, B is about to be hit, Value is the PadKind and C the rocket: sent once to each craft that comes into its path, meant or not, when impact is first under Tuning.WarnTime away. For RocketCovered, A shielded, B was saved, C fired. For ChargeGrounded, Value is 0 for a slam and 1 when A was wrecked or eliminated. For ChargeBurst, A passed it (-1 if nobody) and B held it.</summary>
public readonly record struct RaceEvent(Ev Kind, int A, int B, float Value, Vector3 Pos, int C = -1);
