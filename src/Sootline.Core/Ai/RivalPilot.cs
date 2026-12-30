using System.Numerics;
namespace Sootline.Core;

/// <summary>
/// A rival at the controls. It drives only through CraftInput and decides only from what someone in the seat could
/// see: other craft are remembered a reaction time ago and extrapolated, turbo tanks and shot racks of others are never read.
/// Three layers: choose (10 Hz: lane, route, quarry), fight (20 Hz: fire, slam, charge), and steer (every tick).
/// No allocation after construction. Other parts: RivalPilot.Lanes.cs and RivalPilot.Fight.cs.
/// </summary>
public sealed partial class RivalPilot : IPilot
{
    public RivalProfile Profile { get; }
    public RivalMind Mind { get; }
    /// <summary>Shared by the whole field.</summary>
    public HuntBoard Board => _board;
    readonly RaceSim _sim; readonly HuntBoard _board; readonly LineBook _book; readonly Rng _rng; readonly Craft _me;
    readonly int _n, _i; readonly PilotSkill _skill; readonly float _drive, _top; readonly int _lag;

    // What this pilot believes about the others, refreshed at 10 Hz. Ds is metres ahead along the main route.
    readonly float[] _ds, _lat, _spd, _latV; readonly bool[] _same, _shield, _down, _shaken, _charged, _out;

    /// <summary>How much a pilot's driving varies from race to race.</summary>
    const float Form = .12f;

    int _tick; float _now, _go;
    float _off, _offV, _goal;             // lane offset from the ideal line, eased
    float _wander, _wanderTo, _slip, _slipTime; // hand error, and the big mistakes
    float _lift, _brakeSlip, _freeze, _freezeYaw;
    bool _forkWas; float _forkAt, _forkV;
    float _pressure; int _corner, _route; int _hits; readonly int[] _landed;
    readonly float _blend; float _nerveNow = 1; readonly float _habit, _tow, _bite;

    public RivalPilot(RaceSim sim, int craft, RivalProfile profile, RivalMind mind, HuntBoard board)
    {
        _sim = sim; _i = craft; _me = sim.Craft[craft]; Profile = profile; Mind = mind; _board = board; _n = sim.Craft.Length;
        _book = LineBook.For(sim.Course, sim.Config.Class); _top = sim.TopSpeed * _me.Stats.TopSpeed;
        _rng = new Rng(sim.Config.Seed * 7919 + (ulong)craft * 104729 + 17);
        _skill = profile.SkillAt(mind.Level ?? RivalProfile.Level(mind.Difficulty), sim.Course.Place);
        // Everyone has good days and bad days.
        _drive = Math.Clamp(_skill.Drive + Math.Clamp(_rng.Gauss(), -1.7f, 1.7f) * Form, .05f, 1f);
        _lag = (int)MathX.Lerp(26, 9, _skill.Nerve); _blend = MathX.Lerp(.62f, 1f, MathF.Min(1, _drive * 1.12f));
        _bite = LineBook.Trust(profile.AirBrake); _habit = _rng.Gauss() * 1.2f; _tow = .8f + .8f * _drive;
        _go = MathX.Lerp(.42f, .06f, _skill.Nerve) * _rng.Range(.6f, 1.4f);
        _ds = new float[_n]; _lat = new float[_n]; _spd = new float[_n]; _latV = new float[_n]; _landed = new int[_n];
        _same = new bool[_n]; _shield = new bool[_n]; _down = new bool[_n]; _shaken = new bool[_n]; _charged = new bool[_n]; _out = new bool[_n];
        _tick = craft; _off = _goal = _me.Lat - _book.Main.Near(_me.S).Y * _blend;
        PlanTurbo(); PlanRoutes();
    }

    public CraftInput Think(RaceSim sim, Craft me)
    {
        _board.Refresh(); _now = sim.Time; _tick++;
        if (!sim.Started || me.State is CraftState.Eliminated or CraftState.Waiting) return default;
        if (me.Finished) return Coast();
        if (sim.Clock < _go) return default;
        var inp = new CraftInput();
        if (me.RouteId != _route) SwitchRoute();
        bool choose = _tick % 6 == 0;
        if (choose) { Look(); Feel(); Choose(); }
        if (_sim.Config.Weapons)
        {
            if (choose) PickQuarry();
            if (_tick % 3 == 0) Fight(ref inp);
            Guard(ref inp);
        }
        Steer(ref inp);
        inp.Turbo = WantTurbo(choose);
        return inp;
    }

    /// <summary>True when a wreck or a rig leg stands between this craft and its line, too near to cross in front. lat is then the way past on the near side.</summary>
    bool Pass(RouteLine line, float vx, float vy, out float lat)
    {
        // Sideways speed left over from a jump counts, and in the air nothing can be done about it until the craft is down.
        float fly = Aloft(); lat = 0; float see = MathF.Max(30, vx * (1.3f + (OnWater ? .5f : 0))), at = _me.Lat + vy * (.25f + fly); var me = _me;
        foreach (var b in line.Blocks)
        {
            float d = line.Route.Closed ? MathX.LoopDelta(me.S, b.S, line.Route.Length) : b.S - me.S;
            if (d < -4 || d > see) continue;
            ref readonly var p = ref line.Near(b.S); float side = p.Y * _blend < b.Lat ? -1 : 1, over = (b.Lat - at) * side + b.Need;
            if (over <= 0 || over < (d - b.Need) * PassSlope) continue; // clear of it already, or time enough
            // Which way is shorter, if the course is wide enough there?
            float edge = line.Route.Samples[line.Index(b.S, out _)].Half - Tuning.CraftRadius, back = b.Lat - side * b.Need;
            bool near = over > b.Need && MathF.Abs(back) < edge; lat = near ? back : b.Lat + side * b.Need; return true;
        }
        return false;
    }

    const float PassSlope = .12f;

    /// <summary>Seconds until this craft is back on the sea. 0 on the surface and off the water.</summary>
    float Aloft()
    {
        if (!_me.Airborne || !OnWater) return 0; float vy = _me.Vel.Y, h = Math.Clamp(_me.Height - Tuning.HoverHeight, 0, 12);
        return MathF.Min(1.2f, (vy + MathF.Sqrt(MathF.Max(0, vy * vy + 2 * Tuning.Gravity * h))) / Tuning.Gravity);
    }

    /// <summary>One line of inner state for tools.</summary>
    public string Trace() => $"s {_me.S:F0} lat {_me.Lat:F1} goal {_goal:F1} off {_off:F1} slip {_slip:F1} wander {_wander:F1} fork {_fork} open {_forkOpen} quarry {_board.Quarry(_i)} pressure {_pressure:F2} h {_me.Height:F1} v {_me.Speed:F0} air {_me.Airborne}";

    bool Friend(int j) => Mind.Ally(j) || (_me.Team >= 0 && _sim.Craft[j].Team == _me.Team);

    /// <summary>Updates beliefs about the others from sightings a reaction time old, carried forward by eye.</summary>
    void Look()
    {
        float late = _lag * Tuning.Dt, blur = (1 - _skill.Nerve) * .8f; bool closed = _sim.Course.Main.Closed; float L = _sim.Course.LapLength;
        for (int j = 0; j < _n; j++)
        {
            if (j == _i) continue;
            ref readonly var o = ref _board.See(j, _lag);
            float d = (float)(o.Progress - _me.Progress) + o.Speed * late;
            if (closed) d = MathX.LoopDelta(0, d, L);
            _ds[j] = d; _spd[j] = o.Speed; _latV[j] = o.LatSpeed; _lat[j] = o.Lat + o.LatSpeed * late + (blur > .1f ? _rng.Range(-blur, blur) : 0);
            _same[j] = o.Route == _me.RouteId; _shield[j] = o.Shield; _down[j] = o.Down; _shaken[j] = o.Shaken; _charged[j] = o.Charged; _out[j] = o.Out;
        }
    }

    /// <summary>Pressure, temper and the mistakes they cause.</summary>
    void Feel()
    {
        const float dt = .1f;
        float push = 0;
        for (int j = 0; j < _n; j++)
            if (j != _i && _ds[j] is < 2 and > -28 && !_out[j]) push = MathF.Max(push, .45f + .08f * MathF.Max(0, Mind.Grudge[j]));
        if (_me.Charged) push += .3f;
        if (_me.HitSlow > 0) push += .5f;
        _pressure = MathX.Damp(_pressure, MathF.Min(1, push), push > _pressure ? .7f : .35f, dt);

        // Who hit me, and did I pay someone back?
        int hits = _board.HitCount[_i];
        if (hits != _hits)
        {
            _hits = hits; int by = _board.LastHitBy[_i];
            if (by >= 0 && by != _i && !Friend(by)) Mind.Debt[by] = MathF.Min(3, Mind.Debt[by] + .2f + Profile.Vengeance * 1.3f);
        }
        for (int j = 0; j < _n; j++)
        {
            int l = _board.Landed[_i * _n + j];
            if (l != _landed[j]) { _landed[j] = l; Mind.Debt[j] = MathF.Max(0, Mind.Debt[j] - 1); }
        }

        float shake = 1 + _pressure * Profile.Panic * 2.6f;
        if (_rng.Chance(dt * 1.1f)) _wanderTo = _rng.Gauss() * MathX.Lerp(1.9f, .15f, _drive) * MathF.Min(1.8f, shake);
        _wander = MathX.Damp(_wander, _wanderTo, 1.4f, dt);
        _slipTime -= dt; if (_slipTime <= 0) _slip = MathX.Damp(_slip, 0, 2f, dt);

        if (Profile.Showman > .8f) Wave();

        // Each corner is one chance to get it wrong.
        var line = _book.Lines[_me.RouteId]; ref readonly var p = ref line.Near(_me.S + _me.Speed * .45f);
        if (p.Corner == _corner) return;
        _corner = p.Corner; _nerveNow = 1 + _rng.Gauss() * MathX.Lerp(.16f, .06f, _drive) - _pressure * Profile.Panic * .2f;
        if (_corner == 0) return;
        float miss = (1 - _drive) * (1 - _drive);
        if (_rng.Chance(miss * 1.25f * MathF.Min(1.5f, shake))) _lift = _rng.Range(.2f, .75f) * (1.25f - _drive); // eases off, not trusting the grip
        if (_rng.Chance(MathF.Min(.5f, (.02f + miss * .3f) * (.45f + Profile.Sloppy * 1.3f) * shake)))
        {
            float outward = -MathF.Sign(line.Route.Samples[line.Index(_me.S + _me.Speed * .8f, out _)].Curvature);
            switch (_rng.Int(3))
            {
                case 0: _freeze = _rng.Range(.25f, .55f); _freezeYaw = _me.Steer; break;                      // turns in late
                case 1: _slip = outward * _rng.Range(4, 9); _slipTime = _rng.Range(.7f, 1.4f); break;         // runs wide
                default: _brakeSlip = _rng.Range(.3f, .8f); break;                                            // stabs the brake
            }
        }
    }

    float _wave; int _wavePlace = 99, _waveBacks;
    /// <summary>The showman swings his tail at the crowd after a pass or a rocket thrown back, where the road is straight enough to afford it.</summary>
    void Wave()
    {
        int backs = _board.Backs[_i]; bool cause = _me.Place < _wavePlace && _now > 8 || backs != _waveBacks; _waveBacks = backs; _wavePlace = _me.Place;
        if (cause && _wave <= 0 && _me.State == CraftState.Racing && _me.HitSlow <= 0 && _book.Lines[_me.RouteId].Near(_me.S).Bend < .003f) _wave = 1.8f;
    }

    void SwitchRoute()
    {
        _route = _me.RouteId; var line = _book.Lines[_route]; line.Path(_me.S, out float y, out float dy, out _);
        _off = _me.Lat - y * _blend; _offV = 0; _goal = 0; _corner = 0;
        _fork = -1; _forkOpen = 0; _forkLine = false;
    }

    /// <summary>Tracks the line plus the chosen lane: position error sets a course, course sets a heading, heading sets the stick.</summary>
    void Steer(ref CraftInput inp)
    {
        const float dt = Tuning.Dt; var me = _me; var line = _book.Lines[me.RouteId];
        int i = line.Index(me.S, out float f); ref var a = ref line.Route.Samples[i]; ref var b = ref line.Route.Samples[line.Next(i)];
        var fwd = Vector3.Lerp(a.Fwd, b.Fwd, f); var right = Vector3.Lerp(a.Right, b.Right, f);
        float vx = Vector3.Dot(me.Vel, fwd), vy = Vector3.Dot(me.Vel, right), v = MathF.Max(vx, 12);
        float ff = Vector3.Dot(me.Fwd, fwd), fr = Vector3.Dot(me.Fwd, right);
        float psi = ff > .5f ? fr / ff : MathF.Atan2(fr, ff);

        float w = 2.1f + _drive * .9f;
        _offV += (w * w * (_goal - _off) - 2 * w * _offV) * dt;
        float cap = MathF.Min(9, v * .12f); _offV = Math.Clamp(_offV, -cap, cap); if (!_forkLine) _off += _offV * dt;

        const float Lead = .17f; float s2 = me.S + v * Lead;
        line.Path(s2, out float y, out float dy, out float k);
        int i2 = line.Index(s2, out _); ref var p2 = ref line.Points[i2]; float kc = line.Route.Samples[i2].Curvature;
        if (_wave > 0) { _wave -= dt; } float show = _wave > 0 ? MathF.Sin(_wave * MathX.Tau / .9f) * 5 : 0, want = y * _blend + _off + _wander + _slip + show;
        float slope = dy * _blend + _offV / v;
        if (_forkOpen == 0)
        {
            // No wind-up: the lane never asks for more than the road has.
            float roomL = p2.Lo - .4f - y * _blend, roomR = p2.Hi + .4f - y * _blend;
            if (_off > roomR) { _off = roomR; _offV = MathF.Min(_offV, 0); } else if (_off < roomL) { _off = roomL; _offV = MathF.Max(_offV, 0); }
            want = y * _blend + _off + _wander + _slip + show; slope = dy * _blend + _offV / v;
            // At the edge of the safe corridor, follow the edge.
            ref var p3 = ref line.Points[line.Next(i2)]; float step = line.Route.SampleStep;
            if (want > p2.Hi) { want = p2.Hi; slope = MathF.Min(slope, (p3.Hi - p2.Hi) / step); } else if (want < p2.Lo) { want = p2.Lo; slope = MathF.Max(slope, (p3.Lo - p2.Lo) / step); }
        }
        k = MathX.Lerp(kc, k, _blend);
        if (_forkLine && _forkOpen == 0)
        {
            // Across to the mouth of a branch in one move of our own. The racing line under it goes elsewhere and is ignored.
            if (!_forkWas) { _forkAt = me.Lat; _forkV = vy; }
            _forkV += (w * w * (_forkLane - _forkAt) - 2 * w * _forkV) * dt; _forkV = Math.Clamp(_forkV, -cap, cap); _forkAt += _forkV * dt;
            want = Math.Clamp(_forkAt + _wander * .5f, p2.Lo, p2.Hi); slope = _forkV / v; k = kc; _off = _forkAt - y * _blend; _offV = 0; _goal = _off;
        }
        _forkWas = _forkLine;
        if (_forkOpen != 0)
        {
            var br = _sim.Course.Routes[_fork]; float d = me.S - br.MainStart; if (line.Route.Closed) d = MathX.LoopDelta(br.MainStart, me.S, line.Route.Length);
            d = MathF.Max(0, d + v * Lead);
            want = ForkLat(br, d, out slope) + _wander * .5f; k = br.Samples[Math.Clamp((int)(d / br.SampleStep), 0, br.Samples.Length - 1)].Curvature;
            _off = want - y * _blend; _offV = 0;
        }
        float grip = Tuning.Grip * me.Stats.Grip * (line.Route.Samples[i].Kind == SurfaceKind.Water ? .8f : 1);
        float err = want - (me.Lat + vy * Lead);
        float course = slope + Math.Clamp(err / (v * .8f), -.3f, .3f);
        bool passing = false;
        if (line.Blocks.Length > 0 && (passing = Pass(line, vx, vy, out float round)))
        {
            // The line runs on the far side of something solid and there is no room left to cross in front of it. Go round on this side.
            err = round - (me.Lat + vy * Lead); course = Math.Clamp(err / (v * .5f), -.8f, .8f); k = kc;
        }
        if (_forkOpen == 0 && !passing)
        {
            // Will this sideways speed still fit when we get there? If not, start checking it now. The fastest craft takes half a second to answer the stick.
            float See = MathF.Max(.65f, Aloft() + .3f); ref readonly var w4 = ref line.Near(me.S + v * See); float then = me.Lat + vy * See;
            if (then > w4.Hi) course -= MathF.Min(.35f, (then - w4.Hi) / (v * See) * 1.6f); else if (then < w4.Lo) course += MathF.Min(.35f, (w4.Lo - then) / (v * See) * 1.6f);
        }
        float nose = me.Airborne ? course : course + k * v / grip;
        float auth = Handling.Yaw(me.Speed) * MathF.Sqrt(me.Stats.Grip);
        float yaw = k * v + 4.6f * (nose - psi);
        if (me.Airborne) auth *= .55f;
        float st = yaw / auth; st += (st - me.Steer) * .35f;
        if (_freeze > 0) { _freeze -= dt; st = _freezeYaw; }
        inp.Steer = Math.Clamp(st, -1, 1);
        float over = MathF.Abs(yaw) - auth * .97f;
        if (over > 0 && me.Speed > 25 && !me.Airborne && _freeze <= 0)
        {
            float ab = MathX.Clamp01(over / Tuning.AirBrakeYaw) * Profile.AirBrake;
            if (yaw < 0) inp.AirLeft = ab; else inp.AirRight = ab;
        }

        // Speed: flat out unless the notes say otherwise.
        float limit = p2.V * _bite;
        if (limit < _top * 1.2f) limit *= MathX.Lerp(.84f, 1.01f, _drive);
        // Trust in the grip: a novice will not carry full speed through a bend that would have held.
        float bend = MathF.Abs(p2.K);
        if (bend > .0018f && limit > 40)
            limit = MathF.Min(limit, _top * (1.2f - (.2f + 1.03f * (1 - _drive) * (2 - _nerveNow)) * bend / (bend + .008f)));
        if (_lineCap > 0) limit = MathF.Min(limit, _lineCap);
        if (_fork >= 0 && (_forkLine || _forkOpen != 0))
        {
            // The branch may bend before the main road does. Be down to its speed by the mouth.
            var bl = _book.Lines[_fork]; float to = _sim.Course.Routes[_fork].MainStart - me.S; if (line.Route.Closed) to = MathX.LoopDelta(me.S, _sim.Course.Routes[_fork].MainStart, line.Route.Length);
            float slow = bl.Points[bl.Index(MathF.Max(0, v * Lead - to), out _)].V * _bite; limit = MathF.Min(limit, MathF.Sqrt(slow * slow + 2 * 35 * MathF.Max(0, to)));
        }
        inp.Accel = 1;
        if (_lift > 0) { _lift -= dt; inp.Accel = 0; }
        if (_brakeSlip > 0) { _brakeSlip -= dt; inp.Accel = 0; inp.Brake = .6f; }
        if (me.Speed > limit) { inp.Accel = 0; if (me.Speed > p2.V * _bite) inp.Brake = MathF.Max(inp.Brake, MathX.Clamp01((me.Speed - p2.V * _bite) / 9f + .1f)); }
        // Too fast or too far in to make this bend? Everything on, and lift.
        if (_forkOpen == 0 && !me.Airborne && MathF.Abs(psi) < .6f)
        {
            if (_tick % 3 == 0) _over = Overrun(line, vy);
            if (_over != 0)
            {
                float hard = MathX.Clamp01(MathF.Abs(_over) * .5f + .3f);
                inp.Accel = 0; inp.Steer = -MathF.Sign(_over); inp.Brake = MathF.Max(inp.Brake, MathX.Clamp01((MathF.Abs(_over) - 1.5f) * .3f));
                if (_over > 0) { inp.AirLeft = MathF.Max(inp.AirLeft, hard * Profile.AirBrake); inp.AirRight = 0; } else { inp.AirRight = MathF.Max(inp.AirRight, hard * Profile.AirBrake); inp.AirLeft = 0; }
            }
        }
        else _over = 0;
        // Facing the wrong way: kill the speed and swing round on the air brake.
        if (MathF.Abs(psi) > 1.1f)
        {
            inp.Steer = -MathF.Sign(psi); inp.AirLeft = psi > 0 ? 1 : 0; inp.AirRight = psi > 0 ? 0 : 1;
            inp.Brake = me.ForwardSpeed > 25 ? 1 : 0; inp.Accel = me.ForwardSpeed > 25 ? 0 : .5f;
        }
    }

    float _over;
    /// <summary>
    /// Looks a second and a half down the road with everything turned in. Returns how many metres past the edge that still ends,
    /// positive on the right, or 0 when the bend can be made.
    /// </summary>
    float Overrun(RouteLine line, float vy)
    {
        var me = _me; float v = me.Speed; if (v < 35) return 0;
        const float step = .1f; int side = 0; float worst = 0;
        for (int k = 2; k < 12 && side == 0; k += 3) { float c = line.Route.Samples[line.Index(me.S + v * step * k, out _)].Curvature; if (MathF.Abs(c) > .004f) side = -MathF.Sign(c); }
        if (side == 0 || vy * side < 0 && me.Lat * side < 0) return 0;
        // A novice trusts the craft with more than it has.
        float trust = MathX.Lerp(1.1f, .97f, _drive), auth = Handling.Yaw(v) * MathF.Sqrt(me.Stats.Grip), all = (auth + Tuning.AirBrakeYaw * .85f * Profile.AirBrake) * trust;
        float rate = -me.Steer * side * auth, slide = vy * side / v, lat = me.Lat * side;
        for (int k = 1; k <= 15; k++)
        {
            int i = line.Index(me.S + v * step * k, out _); ref readonly var r = ref line.Route.Samples[i];
            rate += (all - rate) * .42f; slide += (-r.Curvature * side * v - rate) * step; lat += slide * v * step;
            if (slide < 0) break;
            worst = MathF.Max(worst, lat - (r.Half - Tuning.CraftRadius - .5f));
        }
        return worst * side;
    }

    /// <summary>After the flag: roll on, keep to one side, bother nobody.</summary>
    CraftInput Coast()
    {
        var inp = new CraftInput();
        if (_me.RouteId != _route) SwitchRoute();
        _goal = (_i % 2 == 0 ? -1 : 1) * 4; _wander = _slip = _lift = _brakeSlip = _freeze = 0; _forkOpen = 0; _fork = -1; _lineCap = 0;
        Steer(ref inp);
        if (_sim.Course.Main.Closed) inp.Accel = MathF.Min(inp.Accel, .8f);
        else
        {
            // Open courses run out of road: stop before it does.
            float v = _me.ForwardSpeed, room = _sim.Course.LapLength - _me.S - 12;
            inp.Accel = v * v > room * 60 ? 0 : .4f; inp.Brake = v > 3 && v * v > room * 90 ? 1 : 0;
        }
        return inp;
    }
}

/// <summary>Builds the opposition for a race.</summary>
public static class Rivals
{
    /// <summary>One pilot per craft, all sharing one hunt board. mind may return null for a rival with no history. Slots of human players can be ignored.</summary>
    public static RivalPilot[] Field(RaceSim sim, Difficulty difficulty, Func<int, RivalMind?>? mind = null, Func<int, RivalProfile?>? profile = null)
    {
        var board = new HuntBoard(sim, difficulty); var p = new RivalPilot[sim.Craft.Length];
        for (int i = 0; i < p.Length; i++)
            p[i] = new RivalPilot(sim, i, profile?.Invoke(i) ?? RivalProfile.Get(sim.Craft[i].PilotId), mind?.Invoke(i) ?? new RivalMind(p.Length, difficulty), board);
        return p;
    }
    /// <summary>
    /// The field for a season event: rivalSkill is Campaign.RivalSkill, and scoreOf gives each craft's grudge against
    /// Seven (GrudgeState.Score) or 0. Seven's own seat and the feelings between rivals stay neutral.
    /// </summary>
    public static RivalPilot[] Field(RaceSim sim, float rivalSkill, Difficulty difficulty, Func<int, int>? scoreOf = null, Func<int, RivalProfile?>? profile = null)
    {
        int seven = Array.FindIndex(sim.Craft, c => c.PilotId == "seven"); float level = RivalProfile.Level(rivalSkill, difficulty);
        return Field(sim, difficulty, i =>
        {
            var m = new RivalMind(sim.Craft.Length, difficulty) { Level = level }; if (seven >= 0 && i != seven && scoreOf != null) m.Grudge[seven] = scoreOf(i); return m;
        }, profile);
    }
}
