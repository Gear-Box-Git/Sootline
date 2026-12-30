using System.Numerics;
namespace Sootline.Core;

public sealed partial class RivalPilot
{
    float _nextShot = 5, _aimErr, _aimAt, _loadedAt; int _loaded;
    float _slamDwell, _slamNext, _shieldTo = -1, _wallSeen = float.NaN;
    // Rockets already judged: id, when to raise by time-to-impact, and whether the pilot reacts at all.
    readonly int[] _rkId = [-1, -1, -1, -1, -1, -1]; readonly float[] _rkSeen = new float[6], _rkRaise = new float[6]; readonly bool[] _rkCare = new bool[6]; int _rkAt;
    // Storm charge
    bool _held; float _heldSince, _dumpAt, _passAt; bool _forLine;

    bool OnWater
    {
        get { if (_sim.Water == null) return false; var l = _book.Lines[_me.RouteId]; return l.Route.Samples[l.Index(_me.S, out _)].Kind == SurfaceKind.Water; }
    }
    float Feud(int j) => MathF.Max(0, Mind.Grudge[j]) * .5f + Mind.Debt[j];

    /// <summary>Chooses whom to go for, and takes a place on the hunt board. Humans and rivals are weighed the same.</summary>
    void PickQuarry()
    {
        if (_tick % 18 != 0) return;
        int now = _board.Quarry(_i), best = -1; float top = .3f;
        bool armed = _me.ShotCount > 0, slammer = Profile.Slam > .25f || OnWater;
        if (!armed && !slammer) return;
        for (int j = 0; j < _n; j++)
        {
            if (j == _i || _out[j] || _down[j] || Friend(j) || !_board.Open(_i, j)) continue;
            float d = _ds[j], feud = Feud(j), want = (.15f + Profile.Vengeance * 1.4f) * feud;
            if (armed && d is > 6 and < 260) want += Profile.Aggression * (1 - d / 300) + (_sim.Craft[j].Place == 1 ? .12f : 0);
            else if (slammer && MathF.Abs(d) < 25) want += Profile.Slam * .7f;
            else continue;
            if (_shaken[j]) want -= .6f;
            if (j == now) want += .25f;
            if (want > top) { top = want; best = j; }
        }
        if (best >= 0) _board.Hunt(_i, best, .7f);
    }

    /// <summary>Fire, slam and charge. Runs at 20 Hz; buttons are released in between.</summary>
    void Fight(ref CraftInput inp)
    {
        var me = _me;
        if (me.State != CraftState.Racing) { _slamDwell = 0; _held = false; return; }
        if (me.ShotCount != _loaded) { if (me.ShotCount > _loaded) _loadedAt = _now; _loaded = me.ShotCount; }
        if (me.Charged) { Charge(ref inp); _slamDwell = 0; }
        else
        {
            _held = false;
            if (_shieldTo < _now)
            {
                if (me.ShotCount > 0 && me.FireCd <= 0 && _now >= _nextShot && GoodShot()) inp.Fire = true;
                else if (me.SlamCd <= 0 && _now >= _slamNext && GoodSlam()) inp.Slam = true;
            }
        }
    }

    /// <summary>The craft a slug fired now would warn: the nearest one inside its narrow cone.</summary>
    int InSights()
    {
        int best = -1; float bd = 260; var right = _me.Right;
        for (int j = 0; j < _n; j++)
        {
            if (j == _i || !_sim.Craft[j].Active) continue;
            var d = _sim.Craft[j].Pos - _me.Pos; float a = Vector3.Dot(d, _me.Fwd);
            if (a < 3 || a > bd) continue;
            if (MathF.Abs(Vector3.Dot(d, right)) < 4 + a * .03f) { bd = a; best = j; }
        }
        return best;
    }

    bool GoodShot()
    {
        // The quarry if it is in front of the barrel, otherwise whoever is, if that is fair game.
        var me = _me; var kind = me.Shot(0); int q = kind == PadKind.Hound ? _sim.HoundTarget(me) : InSights();
        // Rivals reload fast enough to hit twice, so even the hunter lets a victim breathe.
        if (q < 0 || Friend(q) || !_board.Open(_i, q) || _board.Resting(q)) return false;
        float d = _ds[q];
        // Nobody respects a shot that cannot be answered, except the reckless. Judge the seconds it leaves, not the metres: a shooter on turbo closes much faster.
        float gain = MathF.Max(me.ForwardSpeed, _sim.TopSpeed * .5f) - _spd[q], full = (kind == PadKind.Hound ? Tuning.HoundSpeed : Tuning.SlugSpeed) * me.Stats.Rockets;
        float answer = Sootline.Core.Flight.Time(d - 7, MathF.Max(4, gain + Tuning.RocketDrop), MathF.Max(40, gain + full), kind == PadKind.Hound ? Tuning.HoundBurn : Tuning.SlugBurn);
        if (_shaken[q] || _down[q] || d < 12 || answer < MathX.Lerp(.95f, .72f, Profile.Slam) + MathF.Max(0, Profile.Range - .5f) * .5f || AboutToJump(q)) return false;
        float left = (float)(_sim.RaceLength - me.Progress) / MathF.Max(30, me.Speed); bool last = left < 14;
        // A feud is worth waiting for: hold the shot while its target is still in reach ahead.
        float patience = Profile.Vengeance > .9f ? 50 : MathX.Lerp(1, 16, Profile.Vengeance), far = 1 + MathF.Max(0, Profile.Range - .5f) * .8f;
        // The proud do not waste a rocket on someone who has done them nothing, unless it is the leader or the rack is filling up.
        if (Profile.Vengeance > .9f && Feud(q) < 1 && !last && me.ShotCount < 2 && _sim.Craft[q].Place != 1) return false;
        if (Feud(q) < 1 && !last && _now - _loadedAt < patience)
            for (int j = 0; j < _n; j++)
                if (j != _i && j != q && !_out[j] && Feud(j) >= 1 && _ds[j] is > 0 and < 500) return false;
        if (_shield[q] && !last && _skill.Aim > .4f) return false;
        if (kind == PadKind.Hound)
        {
            // Hounds are the good ones: use them where they will arrive and matter.
            float reach = MathX.Lerp(90, 170, _skill.Aim) * far; bool worth = Feud(q) >= 1 || me.ShotCount >= 2 || _now - _loadedAt > 1.5f + 2 * _skill.Aim || last;
            if (d > reach || !worth || FriendInLine(d)) return false;
        }
        else
        {
            if (d > MathX.Lerp(85, 150, _skill.Aim) * far) return false;
            if (_now - _aimAt > .35f) { _aimAt = _now; _aimErr = _rng.Gauss() * MathX.Lerp(6.5f, .5f, _skill.Aim) * MathF.Max(.35f, d / 80); }
            // Lead: where will it be when the slug gets there, bend included?
            ref readonly var o = ref _board.See(q, _lag); float late = _lag * Tuning.Dt, from = MathF.Max(me.ForwardSpeed, _sim.TopSpeed * .5f) - o.Speed;
            var r = _sim.Course.Routes[o.Route]; ref var f = ref r.Samples[Math.Min(r.Samples.Length - 1, (int)(o.S / r.SampleStep))];
            float t = Sootline.Core.Flight.Time(d - 4.5f, MathF.Max(4, from + Tuning.RocketDrop), MathF.Max(40, from + Tuning.SlugSpeed * me.Stats.Rockets), Tuning.SlugBurn) + late;
            var there = o.Pos + o.Vel * t + f.Right * (.5f * f.Curvature * o.Speed * o.Speed * t * t) - me.Pos;
            if (MathF.Abs(Vector3.Dot(there, me.Right) + _aimErr) > 2.5f || FriendInLine(d)) return false;
        }
        if (!OnlyOneInLine(q, d, kind) || !_board.Hunt(_i, q, 1f)) return false;
        _nextShot = _now + MathX.Lerp(2.2f, .7f, Profile.Aggression) * (Mind.Difficulty == Difficulty.Easy ? 1.8f : 1) * (Feud(q) >= 1 ? .4f : 1.35f) * _rng.Range(.8f, 1.3f);
        return true;
    }

    /// <summary>The lock is taken as the shot leaves. If someone else could slip into it, wait: shots go to the chosen quarry or nobody.</summary>
    bool OnlyOneInLine(int q, float d, PadKind kind)
    {
        // A quarry at the very edge of the sights may slip out as the shot leaves, and then whoever is beyond it gets the lock.
        var at = _sim.Craft[q].Pos - _me.Pos; float qa = Vector3.Dot(at, _me.Fwd);
        float reach = MathF.Abs(Vector3.Dot(at, _me.Right)) < 2.5f + qa * .03f ? at.Length() + 5 : 270;
        for (int j = 0; j < _n; j++)
        {
            if (j == _i || j == q || !_sim.Craft[j].Active) continue;
            if (kind == PadKind.Hound) { if (_ds[j] > 0 && (MathF.Abs(_ds[j] - d) < 3 || (_ds[j] < 9 && !_board.Open(_i, j)))) return false; continue; } // level with the quarry, or just drawing ahead of us
            // A slug goes for the nearest craft in its path, so nobody protected may be near that path.
            var to = _sim.Craft[j].Pos - _me.Pos; float a = Vector3.Dot(to, _me.Fwd);
            if (a > 0 && a < reach && !_board.Open(_i, j) && MathF.Abs(Vector3.Dot(to, _me.Right)) < 6 + a * .05f) return false;
        }
        return true;
    }

    /// <summary>Allies in the line of fire always stop the shot.</summary>
    bool FriendInLine(float reach)
    {
        for (int j = 0; j < _n; j++)
        {
            if (j == _i || !Friend(j) || !_sim.Craft[j].Active) continue;
            var d = _sim.Craft[j].Pos - _me.Pos; float a = Vector3.Dot(d, _me.Fwd);
            if (a > 0 && a < reach + 45 && MathF.Abs(Vector3.Dot(d, _me.Right)) < 7 + a * .05f) return true;
        }
        return false;
    }

    bool GoodSlam()
    {
        var me = _me; float reach = Tuning.SlamRadius * MathF.Sqrt(me.Stats.Slam) - .8f; int near = -1, crowd = 0; float want = 0;
        bool water = OnWater;
        for (int j = 0; j < _n; j++)
        {
            var o = _sim.Craft[j];
            if (j == _i || !o.Active) continue;
            float l2 = Vector3.DistanceSquared(o.Pos, me.Pos);
            if (l2 > reach * reach * 1.5f) continue;
            if (Friend(j)) return false;                      // never catch a friend in it
            if (!_board.Open(_i, j)) return false;            // nor pile on
            if (l2 > reach * reach || _shield[j] || _shaken[j]) continue;
            crowd++;
            float w = Profile.Slam * .8f + (.12f + Profile.Vengeance * .4f) * MathF.Min(2, Feud(j)) + (j == _board.Quarry(_i) ? .15f : 0);
            // Best with a wall right behind them: the shove carries about nine metres, and the wall does the rest.
            if (WallBehind(j)) w += .3f + Profile.Slam * .15f;
            if (w > want) { want = w; near = j; }
        }
        if (near < 0 && water && _skill.Water > .4f) return GoodWall();
        if (near < 0 || AboutToJump(near)) { _slamDwell = 0; return false; }
        if (Profile.Vengeance > .7f && Feud(near) < 1) want -= .2f; // not worth the paint
        if (crowd > 2) return false;
        if (crowd > 1) want -= (1.3f - Profile.Slam) * .4f; // catching bystanders only makes enemies
        _slamDwell += .05f;
        if (_slamDwell < _lag * Tuning.Dt || !_rng.Chance((want - .45f) * .026f)) return false;
        if (!_board.Hunt(_i, near, .4f)) return false;
        _slamNext = _now + _rng.Range(5, 14) * (1.5f - Profile.Slam); _slamDwell = 0;
        return true;
    }

    /// <summary>A hit just before a gap means a fall, however well the victim drives. Even the rude leave that alone.</summary>
    bool AboutToJump(int j)
    {
        var c = _sim.Craft[j]; var line = _book.Lines[c.RouteId];
        foreach (var g in line.Gaps) { float d = g.S0 - c.S; if (line.Route.Closed && d < -100) d += line.Route.Length; if (d > -(g.S1 - g.S0) && d < c.Speed * 2.6f) return true; }
        return false;
    }

    /// <summary>Would a slam from here put this craft into a wall? Open water has none.</summary>
    bool WallBehind(int j)
    {
        var r = _book.Lines[_me.RouteId].Route; ref var f = ref r.Samples[_book.Lines[_me.RouteId].Index(_sim.Craft[j].S, out _)];
        return f.Kind == SurfaceKind.Road && f.Half - Tuning.CraftRadius - _lat[j] * MathF.Sign(_lat[j] - _me.Lat) < WallReach;
    }
    const float WallReach = 7;

    /// <summary>On water a slam leaves a wall behind. Throw one up in front of whoever follows.</summary>
    bool GoodWall()
    {
        for (int j = 0; j < _n; j++)
        {
            if (j == _i || _out[j] || _down[j]) continue;
            if (_ds[j] is > -14 or < -75 || MathF.Abs(_lat[j] - _me.Lat) > 11) continue;
            if (Friend(j)) return false;
            if (_shaken[j] || !_board.Open(_i, j)) continue;
            float want = (.15f + Profile.Slam * .5f + Profile.Defend * .3f + Profile.Vengeance * MathF.Min(2, Feud(j)) * .25f) * _skill.Water;
            if (!_rng.Chance(want * .009f * Profile.Waves) || !_board.Hunt(_i, j, .6f)) continue;
            _slamNext = _now + _rng.Range(5, 16) * (1.35f - Profile.Slam) / Profile.Waves; return true;
        }
        return false;
    }

    // ---------------------------------------------------------------- shield
    void Guard(ref CraftInput inp)
    {
        var me = _me; if (me.State != CraftState.Racing) { _shieldTo = -1; return; }
        var rs = _sim.Rockets;
        for (int k = 0; k < rs.Count; k++)
        {
            var r = rs[k]; if (r.Dead || r.Owner == _i) continue;
            // In its path ourselves, or beside whoever is.
            int t = r.Impact[_i] < Rocket.Never ? _i : r.Target; if (t < 0) continue;
            bool mine = t == _i; float left = r.Impact[t];
            if (!mine && (left > 1.2f || Vector3.DistanceSquared(_sim.Craft[t].Pos, me.Pos) > 1.2f * Tuning.CoverRadius * Tuning.CoverRadius)) continue;
            int key = r.Id * 16 + t, slot = Array.IndexOf(_rkId, key); // a rocket can find a new victim on the way
            if (slot < 0) { slot = _rkAt; _rkAt = (_rkAt + 1) % _rkId.Length; Judge(slot, key, t, mine); }
            if (!_rkCare[slot] || _now < _rkSeen[slot] || left > _rkRaise[slot]) continue;
            if (!mine && Vector3.Distance(_sim.Craft[t].Pos, me.Pos) > Tuning.CoverRadius - 1) continue;
            _rkCare[slot] = false; _shieldTo = _now + MathF.Min(1.1f, left + .18f);
        }
        // The careful raise it when someone hostile sits right beside them.
        if (_tick % 6 == 0 && Profile.Caution > .6f && _shieldTo < _now && me.ShieldTank > 1.6f && !me.Charged)
            for (int j = 0; j < _n; j++)
                if (j != _i && !_out[j] && !Friend(j) && MathF.Abs(_ds[j]) < 9 && MathF.Abs(_lat[j] - me.Lat) < 10 && _rng.Chance((Profile.Caution - .55f) * .012f * (1 + Feud(j)))) { _shieldTo = _now + .6f; break; }
        // Too late to steer round a wall of water: meet it behind the shield.
        if (_tick % 6 == 0 && _sim.Water is { } sea && !me.Airborne && me.ShieldTank > .9f)
            for (int k = 0; k < sea.Walls.Count; k++)
            {
                var w = sea.Walls[k]; if (w.Owner == _i || w.Spent || w.Age < _lag * Tuning.Dt || w.Age > Tuning.WallLife * .8f || w.Pos.X == _wallSeen) continue;
                float dx = w.Pos.X - me.Pos.X, dz = w.Pos.Y - me.Pos.Z, d = dx * me.Fwd.X + dz * me.Fwd.Z; var right = me.Right;
                if (d < 4 || d > me.Speed * .55f || MathF.Abs(dx * right.X + dz * right.Z) > Tuning.WallHalfWidth) continue;
                _wallSeen = w.Pos.X; if (_rng.Chance(MathX.Lerp(.15f, .85f, _skill.Shield))) _shieldTo = _now + d / MathF.Max(20, me.Speed) + .25f;
            }
        inp.Shield = _shieldTo >= _now;
        if (inp.Shield) inp.Fire = false;
    }

    /// <summary>First sight of a rocket: decide whether to react, and how fine to cut it.</summary>
    void Judge(int slot, int id, int target, bool mine)
    {
        float sk = _skill.Shield; _rkId[slot] = id; _rkSeen[slot] = _now + _lag * Tuning.Dt * _rng.Range(.8f, 1.5f);
        if (!mine)
        {
            // Friends first. The generous cover anyone they have nothing against.
            float will = Friend(target) ? .35f + Profile.Loyalty * .65f : Feud(target) < .5f ? MathF.Max(0, Profile.Loyalty + Profile.Caution - 1.5f) * 1.4f : 0;
            _rkCare[slot] = _me.ShieldTank > .9f && _rng.Chance(will * MathX.Lerp(.5f, 1, sk)); _rkRaise[slot] = .45f;
            return;
        }
        float shaken = 1 + _pressure * Profile.Panic * 1.5f;
        _rkCare[slot] = _rng.Chance(MathX.Lerp(.22f, .80f, sk)) && _me.ShieldTank > .3f;
        bool fine = _rng.Chance(Profile.Showman * .7f + sk * .18f);
        _rkRaise[slot] = fine ? .13f + _rng.Gauss() * MathX.Lerp(.17f, .05f, sk) * shaken : .3f + Profile.Caution * .35f + _rng.Gauss() * .08f;
        // A fumble comes too late.
        if (_rng.Chance(MathX.Lerp(.4f, .02f, sk) * shaken)) _rkRaise[slot] = _rng.Range(-.2f, .08f);
    }

    // ---------------------------------------------------------------- storm
    /// <summary>A live charge: faster while it lasts. Pass it, carry it over the line for double points, or ground it in time.</summary>
    void Charge(ref CraftInput inp)
    {
        var me = _me; float sk = _skill.Storm;
        if (!_held)
        {
            _held = true; _heldSince = _now; _forLine = false;
            float nerve = Profile.ChargeNerve;
            // The nervous get rid of it at once. The rest ride the boost and trust their count; a bad count goes off in the seat.
            _dumpAt = nerve < .15f ? _rng.Range(5f, 8.4f) : MathX.Lerp(1.9f, .55f, nerve) + _rng.Gauss() * MathX.Lerp(1.15f, .06f, sk);
            _passAt = nerve < .15f ? 0 : MathX.Lerp(7.5f, 3.2f, nerve * sk);
        }
        if (_now - _heldSince < _lag * Tuning.Dt * 1.5f) return;
        float left = (float)(_sim.RaceLength - me.Progress) / MathF.Max(30, me.Speed);
        if (left < me.ChargeLeft - MathX.Lerp(.9f, .15f, sk) && Profile.ChargeNerve > .1f) _forLine = true;
        else if (left > me.ChargeLeft) _forLine = false;
        if (_forLine) return;
        int t = _sim.PassTarget(me);
        if (t >= 0 && !Friend(t) && _shieldTo < _now)
        {
            bool time = me.ChargeLeft < _passAt || (Feud(t) >= 1 && Profile.Vengeance > .3f);
            if (time && _board.Open(_i, t) && _board.Hunt(_i, t, 1.5f)) { inp.Fire = true; return; }
        }
        if (me.ChargeLeft >= _dumpAt + 1.6f || me.SlamCd > 0) return;
        // Grounding is a slam. Anyone just hit should be clear of it if there is time. Friends always: go early if one is
        // drifting in, wait if one is beside us, and if they never clear, take the burst rather than slam a friend.
        bool beside = false, close = false;
        for (int j = 0; j < _n; j++)
        {
            if (j == _i || !_sim.Craft[j].Active || !(Friend(j) || !_board.Open(_i, j))) continue;
            float d2 = Vector3.DistanceSquared(_sim.Craft[j].Pos, me.Pos), r2 = Tuning.SlamRadius * Tuning.SlamRadius * me.Stats.Slam;
            if (d2 < r2 * 1.1f) beside |= me.ChargeLeft > .45f || Friend(j); else if (d2 < r2 * 6 && Friend(j)) close = true;
        }
        if (beside || (!close && me.ChargeLeft >= _dumpAt)) return;
        inp.Slam = true;
    }
}
