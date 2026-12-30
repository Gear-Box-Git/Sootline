namespace Sootline.Core;

/// <summary>Every gameplay number in one place. Units: metres, seconds, radians.</summary>
public static class Tuning
{
    public const int TickRate = 60;
    public const float Dt = 1f / TickRate;
    /// <summary>Speedometer reading per m/s. The city's dials are optimistic.</summary>
    public const float DialKmh = 9.2f;

    // Class top speeds in m/s: Rated, Overdue, Unsafe, Unlicensed.
    public static readonly float[] ClassSpeed = [92f, 102f, 110f, 118f];
    /// <summary>Share of the Speed stat that reaches top speed.</summary>
    public const float EngineShare = .25f;
    public const float Accel = 34f, BrakeDecel = 62f, CoastDrag = .22f;
    public const float HoverHeight = 1.25f, HoverRange = 3.2f, HoverSpring = 190f, HoverDamp = 21f, HoverPull = 26f;
    public const float Gravity = 34f;
    public const float CraftRadius = 2.3f, CraftMassPush = .55f;

    public const float SteerRate = 8f, SteerReturn = 13f;
    /// <summary>Yaw rate at low and top speed, before grip upgrades. At Rated most bends are flat out; from Unsafe up most need an air brake, and the tightest a lift as well.</summary>
    public const float YawLow = 1.6f, YawHigh = .42f;
    public const float AirBrakeYaw = .28f, AirBrakeDrag = 10f, BothAirBrakeDrag = 34f;
    public const float Grip = 6.6f, GripAirBrake = 4.5f, GripAir = .7f;
    /// <summary>Share of sideways speed that grip turns back into forward speed.</summary>
    public const float GripKeep = .55f;

    public const float TurboTank = 3f, TurboBoost = .22f, TurboAccel = 30f, TurboPadGain = .8f;
    /// <summary>A surge is a short free push that needs no tank: from a turbo pad, a rocket or slam that lands, or a vent passed close by. Seconds each lasts. They never add up.</summary>
    public const float SurgeBoost = .16f, SurgePad = 1f, SurgeHit = .8f, SurgeVent = 1.1f;
    /// <summary>Vents in the Stacks. Each blows every VentPeriod seconds for VentBlow, and hisses for VentWarn before. Inside VentRadius it hurts, from there to VentNear it pushes.</summary>
    public const float VentPeriod = 6f, VentWarn = 1.6f, VentBlow = 1.2f, VentRadius = 4f, VentNear = 9.5f, VentReach = 4f, VentSlow = .8f, VentKick = 9f, VentAgain = 2f;
    public const float DraftBoost = .035f, DraftLength = 32f;

    public const float ShieldTank = 3f, ShieldRecharge = .22f, ShieldRocketCost = .75f, ShieldMinRaise = .15f, ShieldSlamCost = .4f, ShieldWallCost = .8f;
    public const float PerfectWindow = .2f, CoverRadius = 13f;

    public const int MaxShots = 3;
    public const float FireCooldown = .45f, SlugSpeed = 105f, HoundSpeed = 62f, RocketLife = 4.2f, WarnTime = 1.6f, HoundRange = 320f;
    /// <summary>A rocket drops off the rail this much faster than its launcher, then burns up to full speed. At point-blank range that is the time a victim has to answer.</summary>
    public const float RocketDrop = 9f, SlugBurn = 85f, HoundBurn = 62f, ReflectBurn = 160f;
    /// <summary>How many seconds ahead a rocket's path is checked for someone in the way, and how many metres a second that guess widens.</summary>
    public const float SlugLook = 2.2f, HoundLook = .9f, ThreatSpread = 2.5f;
    /// <summary>Seconds after launch in which a rocket slides past anyone it was not fired at. Nobody beside the rail could answer that.</summary>
    public const float RocketArm = .35f;
    public const float RocketHitRadius = 3.6f, HoundTurn = 2.6f, PadRadius = 3.6f, PadRespawn = 2f;

    public const float SlamCooldown = 4f, SlamRadius = 11f, SlamShove = 26f, SlamDamage = 12f, WallSlamDamage = 13f, WallSlamSpeed = 8f, SlamSelfSlow = .985f;
    public const float Hull = 100f, HitDamage = 25f, HitSlowTime = 1.2f, HitSpeedCap = .58f, ProtectTime = 1.5f, HitTurboGift = .6f;
    public const float WreckTime = 3f;

    public const float ChargeTime = 9f, ChargeBoost = .12f, ChargePassRange = 25f, ChargePassMin = 2f, ChargeBurstSpin = 3f, ChargePassLat = 5.5f, ChargePassImmunity = 1.2f;
    /// <summary>Seconds from a strike to the next, shared by however many charges the lap allows. At a flat 7 s a third charge could never be alive beside two others.</summary>
    public const float StrikeWarn = 1.1f, StrikeGap = 7f;

    /// <summary>Speed lost per hit, sideways kick back, and speed lost per second while pressed along a wall. Dear enough that a wall is never a way round a bend.</summary>
    public const float WallScrub = 1f, WallBounce = .35f, WallGrind = 1f;
    /// <summary>Seconds the others still get once a player is home, and once any craft has won.</summary>
    public const float WaitHome = 30f, WaitWinner = 75f;
    /// <summary>Knockout races among friends. Seconds a player who went out watches before coming back as salvage, metres ahead of the middle of the field it lands,
    /// and how far (m) and long (s) it may lose the field before it is put back. Its slam is slower and does no damage.</summary>
    public const float SalvageWait = 2.4f, SalvageLead = 70f, SalvageRange = 320f, SalvageLost = 2.5f, SalvageSlam = 7f;
    /// <summary>The race among friends stops with one player left once no more craft than this are in the running.</summary>
    public const int LastFew = 4;
    public const float ResetTime = 1.7f, OffCourseDrop = 14f;
    /// <summary>Metres past the edge of open water that count as off course, and the run-up a rescued craft gets before a jump.</summary>
    public const float OffCourseSea = 8f, JumpRunUp = 120f;

    /// <summary>Shield practice: quiet seconds before a rival sends a rocket, how far behind it must be (m, from and to), and how many it sends at most.</summary>
    public const float DrillQuiet = 12f, DrillNear = 80f, DrillFar = 200f; public const int DrillShots = 4;
    // Water
    public const float WaterDrag = .085f, AirBoost = .09f;
    /// <summary>Metres each pass adds to the fresh rollers and the fresh V behind the skids. The caps bound that sum and the whole surface.</summary>
    public const float WakeFresh = .16f, WakeVee = .3f, FreshCap = 1f, WaveCap = 7f;
    /// <summary>Crest height that wakes work toward while the leader is on lap 1, 2, 3. Each lap drives over what the lap before it built. Troughs are .6 of that deep.</summary>
    public static readonly float[] RollerHeight = [2.6f, 4.9f, 5.2f];
    /// <summary>Share of the way there that one pass at racing speed takes the water.</summary>
    public const float RollerTake = .2f;
    /// <summary>How far one pass reaches along and to each side, in metres.</summary>
    public const float RollerBlur = 12f, RollerWide = 30f;
    /// <summary>Seconds for fresh wake to settle and for deep rollers to surface.</summary>
    public const float FreshSettle = 9f, DeepRise = 18f;
    /// <summary>Metres between roller crests along the course. Long enough to ride at 80 m/s and to leap from one to the next at 114.</summary>
    public const float RollerLength = 132f;
    /// <summary>Metres between sets of rollers, and how much of the pattern remains in the calm between them.</summary>
    public const float RollerSets = 700f, RollerCalm = .6f;
    /// <summary>Water within the first distance of a ramp or slipway stays flat. Rollers are full-grown beyond the second.</summary>
    public const float LeeFlat = 40f, LeeFull = 130f;
    /// <summary>Share of a roller's height left just before a long wreck, and in a tight bend.</summary>
    public const float WreckLee = .45f, BendLee = .3f;
    public const float SwellBase = .5f, SwellPerLap = .9f;
    /// <summary>Water hover: contact range, skid half length, steepest slope felt, softest landing limit (m/s2) and fastest launch (m/s).</summary>
    public const float WaterRange = 2.7f, RideReach = 3.2f, RideSlope = .5f, LandingForce = 95f, MaxLaunch = 16f;
    public const float WallHeight = 7.8f, WallLife = 3.6f, WallHalfWidth = 14f, WallThickness = 5.6f, WallStop = .5f, RampHeight = 3.4f, RampThickness = 16f;
    public const float MissedGateSlow = 1.6f, MissedGateCap = .72f;
}

/// <summary>Time of flight for something that closes at u m/s, gains burn m/s each second and stops gaining at top. Rockets, rival aim and the warning ring share it, so the ring never lies.</summary>
public static class Flight
{
    public static float Time(float distance, float u, float top, float burn)
    {
        if (distance <= 0) return 0; if (u >= top || burn <= 0) return distance / MathF.Max(1, u);
        float tb = (top - u) / burn, d = u * tb + .5f * burn * tb * tb;
        return d >= distance ? (MathF.Sqrt(u * u + 2 * burn * distance) - u) / burn : tb + (distance - d) / top;
    }
}

/// <summary>What the craft can hold, worked out from Tuning. Pilots, course checks and assists all plan with this, so a retune reaches them.</summary>
public static class Handling
{
    /// <summary>Yaw rate at full stick, before grip upgrades.</summary>
    public static float Yaw(float speed) => MathX.Lerp(Tuning.YawLow, Tuning.YawHigh, MathX.Clamp01(speed / Tuning.ClassSpeed[3]));
    /// <summary>Highest speed that still follows a bend of this curvature. stick and airBrake are the shares of each the driver is ready to use.</summary>
    public static float CornerSpeed(float curvature, float stick = .93f, float airBrake = 0, float grip = 1)
    {
        float top = Tuning.ClassSpeed[3], g = MathF.Sqrt(grip) * stick; curvature = MathF.Abs(curvature);
        float v = (g * Tuning.YawLow + airBrake * Tuning.AirBrakeYaw) / (curvature + g * (Tuning.YawLow - Tuning.YawHigh) / top);
        // Past the fastest class the yaw rate stops falling.
        return v <= top ? v : (g * Tuning.YawHigh + airBrake * Tuning.AirBrakeYaw) / MathF.Max(1e-5f, curvature);
    }
    /// <summary>
    /// Stick and air brake that swing the craft onto an arc through a point angle radians off the nose and distance metres away.
    /// Positive is right. The air brake only takes what the stick cannot.
    /// </summary>
    public static (float steer, float airBrake) Pursue(float angle, float distance, float speed, float grip = 1)
    {
        float yaw = 2 * MathF.Max(speed, 15) * MathF.Sin(Math.Clamp(angle, -1.5f, 1.5f)) / MathF.Max(8, distance), have = Yaw(speed) * MathF.Sqrt(grip), steer = Math.Clamp(yaw / have * 1.15f, -1, 1);
        float over = MathF.Abs(yaw) - have * .9f; return (steer, over <= 0 ? 0 : MathF.Sign(yaw) * MathX.Clamp01(over / Tuning.AirBrakeYaw));
    }
}

/// <summary>Multipliers around 1. Built from fitted parts.</summary>
public struct CraftStats
{
    public float Speed = 1, Accel = 1, Turbo = 1, Shield = 1, Rockets = 1, Grip = 1, Hull = 1, Slam = 1;
    /// <summary>
    /// What the Speed stat does to top speed. Speed is engine strength, and air resistance eats most of it: a quarter comes out.
    /// One for one, a 6% engine was worth 9 s a race while 6% of anything else was worth under half a second, so engines decided every season race.
    /// </summary>
    public readonly float TopSpeed => 1 + (Speed - 1) * Tuning.EngineShare;
    public CraftStats() { }
}
