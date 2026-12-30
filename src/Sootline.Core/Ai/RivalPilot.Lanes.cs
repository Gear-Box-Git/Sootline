using System.Numerics;
namespace Sootline.Core;

public sealed partial class RivalPilot
{
    readonly float[] _lanes = new float[28]; int _laneCount;
    readonly float[] _burstAt = new float[24]; int _bursts; float _burstLen, _burn;
    /// <summary>Branch being aimed for, or -1. _forkOpen is the side whose wall may be crossed.</summary>
    int _fork = -1; int _forkOpen; float _lineCap;
    float[] _routeTaste = []; int[] _routeLap = [];

    // ---------------------------------------------------------------- alternate routes
    void PlanRoutes()
    {
        var rs = _sim.Course.Routes; _routeTaste = new float[rs.Length]; _routeLap = new int[rs.Length];
        Array.Fill(_routeLap, -1);
        // Everyone has roads they like and roads they do not, on the day.
        for (int i = 1; i < rs.Length; i++) _routeTaste[i] = _rng.Gauss() * .45f - .25f;
    }

    /// <summary>Seconds this pilot expects to gain from a branch. Danger costs the careful and pays the showman.</summary>
    float RouteWorth(int id)
    {
        var r = _sim.Course.Routes[id]; var l = _book.Lines[id];
        if (_sim.Config.Class < r.MinClass) return -99;
        // Can the jump be made at all, with turbo if there is some?
        float reach = _top * (_me.TurboTank > .9f ? 1 + Tuning.TurboBoost * .9f : .985f);
        if (l.MinSpeed > reach) return -99;
        float gain = _book.MainTime[id] - l.Time;
        float danger = .35f + l.Gaps.Length * .5f + MathF.Max(0, l.MinSpeed - _top * .93f) * .06f + MathF.Max(0, 9 - r.Samples[r.Samples.Length / 2].Half) * .1f;
        gain += (Profile.Daring > .9f ? .6f : 0) + (Profile.Daring - .5f) * 2.6f * danger - danger * (1 - _drive) * .7f;
        // A clear road is worth something when the main one is full.
        for (int j = 0; j < _n; j++) if (j != _i && _ds[j] is > 5 and < 90 && !_out[j]) gain += .08f;
        return gain + _routeTaste[id] + _rng.Gauss() * (.12f + (1 - _drive) * .4f);
    }

    void Forks()
    {
        _forkOpen = 0; _forkLine = false; if (_me.RouteId != 0) { _fork = -1; return; }
        var rs = _sim.Course.Routes; if (rs.Length == 1) return;
        bool closed = rs[0].Closed; float L = rs[0].Length;
        if (_fork < 0)
            for (int i = 1; i < rs.Length; i++)
            {
                float d = closed ? MathX.LoopDelta(_me.S, rs[i].MainStart, L) : rs[i].MainStart - _me.S;
                if (d < 20 || d > 60 + _me.Speed * 2.4f || _routeLap[i] == _me.Lap) continue;
                _routeLap[i] = _me.Lap;
                float worth = RouteWorth(i);
                if (worth > 0) { _fork = i; break; }
            }
        if (_fork < 0) return;
        var b = rs[_fork]; float to = closed ? MathX.LoopDelta(_me.S, b.MainStart, L) : b.MainStart - _me.S, v = MathF.Max(25, _me.Speed);
        float past = MathF.Max(0, -to), side = MathF.Sign(ForkLat(b, b.JoinIn, out _)), edge = rs[0].Samples[_book.Main.Index(_me.S, out _)].Half - Tuning.CraftRadius, lat = ForkLat(b, past + 12, out _);
        // Crossing the road in the middle of a bend costs more than the branch gives: finish the bend first, then take the mouth's side of the road.
        _forkLine = to < v * .8f || to < v * 2.2f && MathF.Abs(_book.Main.Route.At(_me.S + v * .25f).Curvature) < .004f;
        _forkLane = Math.Clamp(lat + side * 2.5f, -edge + 1, edge - 1);
        if (to > 8) return;
        // From here the wall is open. Too far over to get through what is left of the gap? Then stay on the road instead of meeting the point of the wall.
        float room = b.JoinIn * .8f - past, across = edge - _me.Lat * side;
        if (_me.RouteId == 0 && across > 1 && (room < 5 || across / room > .24f) || past > b.Length * .4f) { _fork = -1; _forkLine = false; _goal = _off = _me.Lat - _book.Main.Near(_me.S).Y * _blend; _offV = 0; return; }
        _forkOpen = (int)side;
    }
    /// <summary>Lining up for a branch: true once the bend before it is done. _forkLane is where to be, in metres right of the road's middle.</summary>
    bool _forkLine; float _forkLane;

    /// <summary>Where a branch lies, in metres right of the main road, d metres past its mouth, and how fast it is leaving.</summary>
    float ForkLat(Route b, float d, out float slope)
    {
        var main = _sim.Course.Main; float f = Math.Clamp(d / b.SampleStep, 0, b.Samples.Length - 2); int i = (int)f; f -= i;
        ref var p = ref b.Samples[i]; ref var q = ref b.Samples[i + 1];
        var pos = Vector3.Lerp(p.Pos, q.Pos, f); int k = _book.Main.Index(b.MainStart + d, out _); ref var m = ref main.Samples[k];
        slope = Vector3.Dot(p.Fwd, m.Right) / MathF.Max(.3f, Vector3.Dot(p.Fwd, m.Fwd));
        return Vector3.Dot(pos - m.Pos, m.Right);
    }

    // ---------------------------------------------------------------- lanes
    void Lane(float o) { if (_laneCount < _lanes.Length) _lanes[_laneCount++] = o; }

    /// <summary>Weighs a handful of lanes in metres lost and picks the cheapest.</summary>
    void Choose()
    {
        Forks();
        _lineCap = 0;
        if (_forkLine || _forkOpen != 0) return;
        var me = _me; var line = _book.Lines[me.RouteId]; float v = MathF.Max(25, me.Speed), H = v * 1.7f;
        ref readonly var here = ref line.Near(me.S); ref readonly var mid = ref line.Near(me.S + H * .5f); ref readonly var far = ref line.Near(me.S + H);
        float turn = line.TurnAhead(me.S, H);
        // How much of the craft the bends ahead already use. Near the limit there is nothing left for changing lanes.
        float hold = 999; for (int k = 0; k < 8; k++) hold = MathF.Min(hold, line.Near(me.S + H * k * .11f).V);
        float busy = MathX.Clamp01((v / (hold * _bite) - .72f) / .22f);
        _laneCount = 0; Lane(_habit); Lane(_goal); Lane(-4); Lane(4);
        bool water = _sim.Water != null && line.Route.Samples[line.Index(me.S, out _)].Kind == SurfaceKind.Water;
        if (water) { Lane(-8); Lane(8); }
        for (int j = 0; j < _n; j++)
        {
            if (j == _i || _out[j] || !_same[j]) continue;
            float d = _ds[j]; if (d < -35 || d > 90) continue;
            float o = _lat[j] - line.Near(me.S + MathF.Max(0, d)).Y * _blend;
            Lane(o - 5.6f); Lane(o + 5.6f);
            if (d > 0 || Profile.Defend > .4f) Lane(o);
        }
        // Pads in sight
        int pads = 0; Span<int> pad = stackalloc int[4]; Span<float> padD = stackalloc float[4];
        var ps = _sim.Course.Pads; bool loop = line.Route.Closed;
        for (int i = 0; i < ps.Length && pads < 4; i++)
        {
            if (ps[i].Route != me.RouteId) continue;
            float d = loop ? MathX.LoopDelta(me.S, ps[i].S, line.Route.Length) : ps[i].S - me.S;
            if (d < v * .12f || d > 190 || _sim.PadTimers[i] > d / v) continue;
            if (ps[i].Kind == PadKind.Turbo ? me.Surge > .4f : me.ShotCount >= Tuning.MaxShots) continue;
            pad[pads] = i; padD[pads++] = d;
            Lane(ps[i].Lat - line.Near(me.S + d).Y * _blend);
        }

        // Vents that will be blowing as we get there. The gap beside the flame gives a push, so skilled drivers brush past it.
        int vents = 0; Span<int> vent = stackalloc int[4]; Span<float> ventD = stackalloc float[4]; var vs = _sim.Course.Vents;
        if (me.RouteId == 0 && _sim.Config.Weapons)
            for (int i = 0; i < vs.Length && vents < 4; i++)
            {
                float d = loop ? MathX.LoopDelta(me.S, vs[i].S, line.Route.Length) : vs[i].S - me.S; if (d < 2 || d > v * 2.2f) continue;
                float then = _sim.VentIn(i, d / v); if (then > .35f && then < Tuning.VentPeriod - Tuning.VentBlow - .15f) continue;
                vent[vents] = i; ventD[vents++] = d; float mid0 = vs[i].Lat - line.Near(me.S + d).Y * _blend; Lane(mid0 - 6.5f); Lane(mid0 + 6.5f);
            }

        // Do not sit on someone's exhaust: ease off until there is a lane.
        for (int j = 0; j < _n; j++)
            if (j != _i && _same[j] && !_out[j] && _ds[j] is > 3 and < 12 && MathF.Abs(_lat[j] - me.Lat) < 4.2f && v > _spd[j] + 1) _lineCap = MathF.Max(30, _spd[j] + (_ds[j] - 9) * .8f);

        float best = float.MaxValue, pick = _goal; int q = _board.Quarry(_i);
        float lead = me.S + v * .3f; line.Path(lead, out float yNow, out _, out _);
        for (int c = 0; c < _laneCount; c++)
        {
            float o = _lanes[c];
            float mEff = Math.Clamp(mid.Y * _blend + o, mid.Lo, mid.Hi) - mid.Y * _blend, fEff = Math.Clamp(far.Y * _blend + o, far.Lo, far.Hi) - far.Y * _blend;
            float eff = (mEff + fEff) * .5f, off = MathF.Abs(o - mEff);
            float cost = MathF.Max(.1f * MathF.Abs(eff - _habit), -turn * eff) + off * .25f;
            float move = o - _off; cost += busy * MathF.Max(0, MathF.Abs(move) - 1) * 2.2f + MathF.Min(6, move * move / 320) + (MathF.Abs(o - _goal) > .5f ? .35f : 0);

            for (int j = 0; j < _n; j++)
            {
                if (j == _i || _out[j] || !_same[j]) continue;
                float d = _ds[j]; if (d < -40 || d > 95) continue;
                int ai = line.Index(me.S + MathF.Max(0, d), out _); ref readonly var at = ref line.Points[ai]; float half = line.Route.Samples[ai].Half;
                float mine = Math.Clamp(at.Y * _blend + o, at.Lo, at.Hi), close = v - _spd[j], theirs = _lat[j] + _latV[j] * .35f, sep = MathF.Abs(mine - theirs);
                float grudge = MathF.Max(0, Mind.Grudge[j]) + Mind.Debt[j]; bool friend = Friend(j);
                if (d > 7)
                {
                    float t = (d - 5) / MathF.Max(.5f, close);
                    if (sep < 5.2f && (t < 2.6f || _down[j])) cost += (1.5f + MathF.Max(0, close) * .9f) * (1 - sep / 5.2f) * (_down[j] ? 2.5f : 1) + (d < 12 ? 2 : 0);
                    else if (sep < 3.2f && d < Tuning.DraftLength - 2 && close < 5) cost -= _tow * _drive;                    // tow
                    if (j == q && me.ShotCount > 0 && me.Shot(0) == PadKind.Slug && d < 120 && sep < 3) cost -= Profile.Aggression * 2.5f; // line up the shot
                }
                else if (d > -7)
                {
                    // Alongside. Do not steer through anyone unless that is the point.
                    float now = _lat[j] - me.Lat, then = theirs - mine;
                    if (now * then < 0 && MathF.Abs(now) > 2) cost += 14;
                    else if (sep < 5.2f) cost += (5.2f - sep) * 3f * (1.2f - Profile.Slam * .6f) + (friend ? 3 : 0);
                    if (!friend && sep is > 4.5f and < 9 && _me.SlamCd < .6f) cost -= Profile.Slam * (1.6f + grudge * .3f);
                }
                else if (sep < 3.5f && d > -30 && !friend && _spd[j] > v - 4) cost -= Profile.Defend * (1.2f + .3f * grudge);          // shut the door
                if (friend && MathF.Abs(d) < 25 && sep is > 5 and < 10) cost -= Profile.Loyalty * 1.4f;                               // stay in reach to cover
                if (j == q && Profile.Slam > .4f && d is > -8 and < 28 && sep is > 4.5f and < 9)
                    cost -= Profile.Slam * (2.4f + (!water && half - Tuning.CraftRadius - theirs * MathF.Sign(theirs - mine) < WallReach ? 2 : 0));       // on their inside, with the wall beyond them
                // The careful do not sit between a wall and someone who might slam.
                if (!water && !friend && MathF.Abs(d) < 9 && sep < 9 && half - Tuning.CraftRadius - mine * MathF.Sign(mine - theirs) < 4) cost += (.5f + grudge * .3f) * (.4f + Profile.Caution);
                if (me.Charged && Profile.ChargeNerve > .4f && !friend && !_charged[j] && MathF.Abs(d) < 32 && sep < 4.5f) cost -= Profile.ChargeNerve * 2.6f;
            }
            for (int k = 0; k < pads; k++)
            {
                var pd = ps[pad[k]]; ref readonly var at = ref line.Near(me.S + padD[k]);
                float miss = MathF.Abs(Math.Clamp(at.Y * _blend + o, at.Lo, at.Hi) - pd.Lat);
                if (miss > 2.6f || MathF.Abs(o - _off) > padD[k] * .13f * (1 - .7f * busy) + 1.5f) continue;
                float worth = pd.Kind == PadKind.Turbo ? 9 * _drive : (2.2f + 5.5f * Profile.Greed) * (me.ShotCount == 0 ? 1.2f : .75f);
                cost -= worth * (1 - miss * .12f);
            }
            for (int k = 0; k < vents; k++)
            {
                ref readonly var at = ref line.Near(me.S + ventD[k]); float miss = MathF.Abs(Math.Clamp(at.Y * _blend + o, at.Lo, at.Hi) - vs[vent[k]].Lat);
                if (miss < Tuning.VentRadius + 1.2f) cost += 9 * _drive; else if (miss < Tuning.VentNear - 1) cost -= 2.5f * _drive;
            }
            if (water) cost += Sea(line, o, v);
            cost += _rng.Next() * (1 - _drive) * 1.6f;
            if (cost < best) { best = cost; pick = o; }
        }
        // Keep the wish inside the road so the eased offset never winds up.
        float yb = yNow * _blend; _goal = Math.Clamp(pick, MathF.Min(here.Lo, mid.Lo) - yb, MathF.Max(here.Hi, mid.Hi) - yb);
    }

    /// <summary>Reads the water ahead of one lane: other people's walls, and crests worth leaving from.</summary>
    float Sea(RouteLine line, float o, float v)
    {
        var w = _sim.Water!; float cost = 0;
        float s = _me.S + v * .75f; int i = line.Index(s, out _); ref var f = ref line.Route.Samples[i]; ref var p = ref line.Points[i];
        float lat = Math.Clamp(p.Y * _blend + o, p.Lo, p.Hi); 
        for (int k = 0; k < w.Walls.Count; k++)
        {
            var wall = w.Walls[k]; if (wall.Owner == _i) continue;
            float dx = wall.Pos.X - _me.Pos.X, dz = wall.Pos.Y - _me.Pos.Z, d = dx * f.Fwd.X + dz * f.Fwd.Z;
            if (d < 3 || d > v * 1.8f || wall.Age + d / v > Tuning.WallLife * .8f) continue;
            float across = MathF.Abs(dx * f.Right.X + dz * f.Right.Z + (_me.Lat - lat));
            if (wall.Spent) { if (across < 9) cost -= 3.5f * _skill.Water; }       // a ramp now
            else if (across < Tuning.WallHalfWidth + 1.5f) cost += 16 * _skill.Water * (1 - across / 40);
        }
        // A crest gives air: no drag and a little more speed. Useless just before a bend or a gate.
        float read = _skill.Water - .25f;
        ref readonly var next = ref line.Near(_me.S + v * 1.5f);
        if (read > 0 && p.Bend < .006f && next.Hi - next.Lo > 16 && p.Hi - p.Lo > 16)
        {
            // Two looks along the lane. A steep face with a drop behind it is a ramp; a face with another behind it only slows.
            for (int look = 0; look < 2; look++)
            {
                float ahead = .85f + look * .55f, t = _sim.Time + ahead, gap = v * ahead; const float e = 10;
                int m = line.Index(_me.S + gap, out _); ref var g = ref line.Route.Samples[m]; ref var q = ref line.Points[m];
                var c = g.Pos + g.Right * Math.Clamp(q.Y * _blend + o, q.Lo, q.Hi);
                float h0 = w.Height(c.X - g.Fwd.X * e, c.Z - g.Fwd.Z * e, t), h1 = w.Height(c.X, c.Z, t), h2 = w.Height(c.X + g.Fwd.X * e, c.Z + g.Fwd.Z * e, t);
                cost -= MathF.Max(0, h1 - h0) * MathF.Min(1, MathF.Max(0, h1 - h2)) * 12 * read;
            }
        }
        return cost;
    }

    // ---------------------------------------------------------------- turbo
    /// <summary>
    /// Picks where turbo goes each lap: the straightest places, spread out. Speed bleeds off slowly after a burst,
    /// so better pilots use more, shorter bursts.
    /// </summary>
    void PlanTurbo()
    {
        if (Profile.Hoards) { PlanOneBurn(); return; }
        _burstLen = MathX.Lerp(1.9f, .55f, MathX.Clamp01(_drive * 1.05f)) * _rng.Range(.9f, 1.1f);
        var m = _book.Main; float L = m.Route.Closed ? m.Route.Length : _sim.RaceLength / 4; int parts = m.Route.Closed ? 1 : 4;
        int per = Math.Min(24 / parts, Math.Max(1, (int)(_me.TurboCapacity / _burstLen)));
        float apart = MathF.Min(L / (per + 1) * .8f, _top * (_burstLen + 1.6f)), off = m.Route.Closed ? 0 : _sim.StartLine;
        for (int part = 0; part < parts; part++)
        {
            int first = _bursts;
            for (int k = 0; k < per; k++)
            {
                float best = float.MaxValue, at = -1;
                for (float s = 5; s < L - _top * _burstLen; s += 12)
                {
                    float a = off + part * L + s; bool near = false;
                    for (int j = first; j < _bursts; j++) if (MathF.Abs(_burstAt[j] - a) < apart) near = true;
                    if (near) continue;
                    // Slightly early is better: the gain is carried for the rest of the lap.
                    float c = m.Near(a).Bend + s / L * .0004f + _rng.Next() * (1 - _drive) * .004f;
                    if (c < best) { best = c; at = a; }
                }
                if (at >= 0) _burstAt[_bursts++] = at;
            }
        }
    }

    /// <summary>One long burn a lap: the start of the straightest stretch that is long enough for a full tank.</summary>
    void PlanOneBurn()
    {
        _burstLen = _me.TurboCapacity + .3f; var m = _book.Main; float L = m.Route.Closed ? m.Route.Length : _sim.RaceLength / 4, run = _top * 1.15f * _me.TurboCapacity; int parts = m.Route.Closed ? 1 : 4;
        for (int part = 0; part < parts; part++)
        {
            float best = float.MaxValue, at = -1, from = (m.Route.Closed ? 0 : _sim.StartLine) + part * L;
            for (float s = 5; s < L - run; s += 12) { float c = 0; for (float d = 0; d < run; d += 24) c += MathX.Clamp01(_top * 1.15f / m.Near(from + s + d).V - .8f); if (c < best) { best = c; at = from + s; } }
            if (at >= 0) _burstAt[_bursts++] = at;
        }
    }

    bool WantTurbo(bool choose)
    {
        var me = _me; if (me.TurboTank <= 0) { _burn = 0; return false; }
        var line = _book.Lines[me.RouteId];
        foreach (var g in line.Gaps)
        {
            float d = g.S0 - me.S; if (line.Route.Closed && d < 0) d += line.Route.Length;
            if (d > 0 && d < me.Speed * 1.1f && me.Speed < g.MinV * 1.04f) return true;
        }
        if (_burn > 0) { _burn -= Tuning.Dt; return line.Near(me.S + me.Speed * .5f).V > _top * 1.05f; }
        if (!choose || me.HitSlow > 0 || me.State != CraftState.Racing || me.WaterSlow > .1f) return false;
        ref readonly var p = ref line.Near(me.S);
        if (p.V < _top * 1.1f) return false;
        float reserve = 0;
        if (_fork >= 0 && _book.Lines[_fork].MinSpeed > _top * .97f) reserve = 1;
        if (me.TurboTank <= reserve + .12f) return false;
        // Recover from a hit.
        if (!Profile.Hoards && _drive > .35f && me.Speed < _top * .78f && me.Speed > 20) { _burn = .45f; return true; }
        if (me.RouteId == 0)
        {
            var main = line.Route; float refill;
            if (main.Closed) refill = main.Length - me.S;
            else { float q = _sim.RaceLength / 4; refill = q - MathX.Wrap((float)me.Progress, q); }
            // Whatever is left at the refill is wasted.
            if (_drive > .3f && refill < me.Speed * (me.TurboTank + .8f)) { _burn = me.TurboTank + .1f; return true; }
            for (int k = 0; k < _bursts; k++)
            {
                float d = me.S - _burstAt[k];
                if (d >= 0 && d < me.Speed * .13f) { _burn = _burstLen; return true; }
            }
        }
        if (Profile.Hoards) return false;
        // Impulse: burn it now, on anything nearly straight.
        if (_rng.Chance(.1f * Profile.Impulse * (p.Bend < .003f ? 1.2f : .3f))) { _burn = _rng.Range(.5f, 1.4f); return true; }
        // Finish a pass while the lane is clear, or run from someone close.
        if (me.TurboTank > 1 && p.Bend < .0035f)
            for (int j = 0; j < _n; j++)
                if (j != _i && _same[j] && !_out[j] && _ds[j] is > 2 and < 16 && MathF.Abs(_lat[j] - me.Lat) > 4 && _rng.Chance(.05f)) { _burn = .5f; return true; }
        return false;
    }
}
