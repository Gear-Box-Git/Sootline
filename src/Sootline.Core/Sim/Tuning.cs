namespace Sootline.Core;

/// <summary>Every gameplay number in one place. Units: metres, seconds, radians.</summary>
public static class Tuning
{
    public const int TickRate = 60;
    public const float Dt = 1f / TickRate;
    /// <summary>Speedometer reading per m/s. The city's dials are optimistic.</summary>
    public const float DialKmh = 9.2f;

    // Class top speeds in m/s: Rated, Overdue, Unsafe, Unlicensed.
    public static readonly float[] ClassSpeed = [80f, 91f, 102f, 114f];
    public const float Accel = 34f, BrakeDecel = 62f, CoastDrag = .22f;
    public const float HoverHeight = 1.25f, HoverRange = 3.2f, HoverSpring = 190f, HoverDamp = 21f, HoverPull = 26f;
    public const float Gravity = 34f;
    public const float CraftRadius = 2.3f, CraftMassPush = .55f;

    public const float SteerRate = 7.5f, SteerReturn = 10f;
    /// <summary>Yaw rate at low and top speed, before grip upgrades.</summary>
    public const float YawLow = 1.75f, YawHigh = 1.12f;
    public const float AirBrakeYaw = .85f, AirBrakeDrag = 9f, BothAirBrakeDrag = 34f;
    public const float Grip = 5.2f, GripAirBrake = 2.6f, GripAir = .7f;
    /// <summary>Share of sideways speed that grip turns back into forward speed.</summary>
    public const float GripKeep = .55f;

    public const float TurboTank = 3f, TurboBoost = .22f, TurboAccel = 30f, TurboPadGain = .8f;
    public const float DraftBoost = .035f, DraftLength = 32f;

    public const float ShieldTank = 3f, ShieldRecharge = .22f, ShieldRocketCost = .75f, ShieldMinRaise = .15f;
    public const float PerfectWindow = .2f, CoverRadius = 13f;

    public const int MaxShots = 3;
    public const float FireCooldown = .45f, SlugSpeed = 105f, HoundSpeed = 62f, RocketLife = 4.2f, HoundRange = 320f;
    public const float RocketHitRadius = 3.6f, HoundTurn = 2.6f, PadRadius = 3.6f, PadRespawn = 5f;

    public const float SlamCooldown = 4f, SlamRadius = 11f, SlamShove = 26f, SlamDamage = 12f, SlamSelfSlow = .985f;
    public const float Hull = 100f, HitDamage = 25f, HitSlowTime = 1.2f, HitSpeedCap = .58f, ProtectTime = 1.5f, HitTurboGift = .6f;
    public const float WreckTime = 3f;

    public const float ChargeTime = 9f, ChargeBoost = .12f, ChargePassRange = 25f, ChargePassMin = 2f, ChargeBurstSpin = 3f, ChargePassLat = 5.5f, ChargePassImmunity = 1.2f;
    public const float StrikeWarn = 1.1f, StrikeGap = 7f;

    public const float WallScrub = .55f, WallBounce = .35f;
    public const float ResetTime = 1.7f, OffCourseDrop = 14f;

    // Water
    public const float WaterDrag = .085f, AirBoost = .09f;
    /// <summary>Metres each pass adds: deep rollers that last, fresh rollers, and the fresh V behind the skids. Caps bound the sums.</summary>
    public const float WakeDeep = .32f, WakeFresh = .16f, WakeVee = .3f, DeepCap = 2.8f, FreshCap = 1f, WaveCap = 5.5f;
    /// <summary>Seconds for fresh wake to settle and for deep rollers to surface.</summary>
    public const float FreshSettle = 9f, DeepRise = 26f;
    /// <summary>Metres between roller crests along the course.</summary>
    public const float RollerLength = 108f;
    /// <summary>Metres between sets of rollers, and how much of the pattern remains in the calm between them.</summary>
    public const float RollerSets = 560f, RollerCalm = .22f;
    public const float SwellBase = .5f, SwellPerLap = .35f;
    /// <summary>Water hover: contact range, skid half length, steepest slope felt, softest landing limit (m/s2) and fastest launch (m/s).</summary>
    public const float WaterRange = 2.7f, RideReach = 3.2f, RideSlope = .5f, LandingForce = 95f, MaxLaunch = 16f;
    public const float WallHeight = 5.2f, WallLife = 3.4f, WallHalfWidth = 13f, WallThickness = 5f, WallStop = .5f, RampHeight = 2.7f, RampThickness = 13f;
    public const float MissedGateSlow = 1.6f, MissedGateCap = .72f;
}

/// <summary>Multipliers around 1. Built from fitted parts.</summary>
public struct CraftStats
{
    public float Speed = 1, Accel = 1, Turbo = 1, Shield = 1, Rockets = 1, Grip = 1, Hull = 1, Slam = 1;
    public CraftStats() { }
}
