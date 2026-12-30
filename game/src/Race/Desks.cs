using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>One concern of a running race. Made again after a restart, so none of them needs a reset.</summary>
public interface IRaceDesk
{
    /// <summary>After every simulation tick, while its events can still be read.</summary>
    void Tick(RaceSim sim);
    /// <summary>Once per drawn frame.</summary>
    void Frame(float dt);
}

/// <summary>A season race or duel: grudges on the HUD, tags on people who feel strongly, the radio, lessons, goals and the finale's late arrival.</summary>
public sealed class SeasonDesk : IRaceDesk
{
    readonly RaceView _v; readonly RaceWatch _watch; readonly Campaign _c; readonly SeasonEvent? _ev; readonly Hud _hud; readonly PlayerPane _pane; readonly int _me; readonly bool _duel;
    readonly RadioDesk _air; readonly Radio? _radio; readonly LinePicker _lines; readonly LessonDesk _lessons; readonly int[] _shown; readonly Encounter? _meet;
    int _bonusSeen = -1; float _bonusRest; bool _greeted; Glance? _glance;

    public SeasonDesk(RaceView view, RaceRequest rq, LinePicker lines)
    {
        _v = view; _c = rq.Campaign!; _watch = rq.Watch!; _ev = rq.Event; _pane = view.Panes[0]; _hud = _pane.Hud; _lines = lines; var cfg = view.Sim.Config;
        _me = _pane.Craft.Index; _duel = cfg.Mode == RaceMode.Duel; _air = new(_hud); if (view.Sim.Craft.Length > 1) _radio = new(_watch.Grudges, cfg, lines);
        _lessons = new(_hud, _pane.Craft, _duel ? [SeasonPlan.DuelLesson] : _ev?.Lessons ?? [], _c); _shown = new int[view.Sim.Craft.Length]; Array.Fill(_shown, int.MinValue);
        _hud.HitsAnnounced = !_duel && view.Sim.Craft.Length > 1; _meet = cfg.Wait != null && _ev != null ? _c.EncounterFor(_ev) : null; Feelings();
        if (_ev != null && !_duel) { string goal = _c.TargetText(_ev, cfg.Course); if (_ev.Goal.Kind == GoalKind.Time) _hud.SetRow(2, "Bell", goal.Replace("Beat ", ""), Ui.Lamp); Bonus(8, goal); }
    }

    public void Tick(RaceSim sim)
    {
        _watch.Consume(sim);
        while (_watch.Grudges.TryNext(out var c)) Report(c);
        if (_radio != null && _radio.TryNext(sim, out var line)) _air.Say(line.Speaker, line.Text, Score(line.Speaker), line.Moment is Moment.Payback or Moment.FavourGiven or Moment.GotHitAgain);
        if (!_greeted && sim.Clock > -sim.Config.Countdown + .2f) { _greeted = true; Greet(); }
        foreach (var e in sim.Events) if (e.Kind == Ev.Arrived) Arrive(e.A);
        _lessons.Tick(sim); _bonusRest -= Tuning.Dt; Progress();
    }
    public void Frame(float dt) { _air.Frame(dt); }

    int Score(string pilot) { for (int i = 0; i < _shown.Length; i++) if (_v.Sim.Craft[i].PilotId == pilot) return ScoreOf(i); return _c.Data.Grudges.Score(pilot); }
    int ScoreOf(int craft) => _v.Sim.Config.Wait is { } w && w.Craft == craft ? w.Grudge : _watch.Grudges.Score(craft);

    /// <summary>"Vex +1: you hit her with a Hound" becomes a card: who, why and the score change.</summary>
    void Report(GrudgeChange c)
    {
        if (_duel) return;
        string who = Pilots.Get(c.Rival).Short, why = c.Text; if (why.StartsWith(who)) why = why[who.Length..].TrimStart(); if (c.Delta != 0 && why.IndexOf(": ") is > 0 and var k) why = why[(k + 2)..]; why = why.TrimStart(':', ' ');
        if (c.Delta != 0) _hud.ShowMark(c.Rival, why, c.Delta); else _hud.ShowNote(who, why, c.ByRival && c.Kind != MarkKind.Favour);
        Feelings();
    }
    /// <summary>Live scores reach the drivers and the tags at the same moment. Only strong feelings get a tag, the strongest three at most.</summary>
    void Feelings()
    {
        var craft = _v.Sim.Craft; if (craft.Length < 2) return; int tags = 0;
        for (int band = 5; band >= 2; band--)
            for (int i = 0; i < craft.Length; i++)
            {
                if (i == _me) continue; int s = ScoreOf(i); if (Math.Abs(s) != band) continue;
                bool strong = (s >= 3 || s <= -2) && tags < 3 && !_duel; if (strong) tags++; Tag(i, strong ? s : 0);
            }
        for (int i = 0; i < craft.Length; i++)
        {
            if (i == _me) continue; int s = ScoreOf(i); if (Math.Abs(s) < 2) Tag(i, 0);
            if (_v.Pilot(i) is RivalPilot p) p.Mind.Grudge[_me] = s;
        }
    }
    void Tag(int i, int s)
    {
        if (_shown[i] == s) return; _shown[i] = s; string name = Pilots.Get(_v.Sim.Craft[i].PilotId).Short;
        _hud.SetTag(i, s == 0 ? "" : s > 0 ? $"{name} +{s}" : $"{name}, ally", s > 0 ? Ui.Red : Ui.Ally);
    }
    void Greet()
    {
        if (_duel) { var d = _c.Data.Duel; string rival = _v.Sim.Craft[1 - _me].PilotId; if (_lines.Pick(rival, Moment.DuelDemand, ownPart: d != null && Campaign.IsOwnPart(rival, d.RivalStake)) is { } l) _air.Say(l.Speaker, l.Text, 4, true); }
        else if (_v.Sim.Craft.Length > 1 && Radio.Grid(_c.Data.Grudges, _c, _lines) is { } g && _v.Sim.Craft.Any(x => x.PilotId == g.Speaker && x.State != CraftState.Waiting)) _air.Say(g.Speaker, g.Text, Score(g.Speaker), true);
    }

    // ---------------------------------------------------------------- goals
    void Progress()
    {
        if (_ev == null || _duel || _v.Sim.Over) return; int n = _watch.Tally[_ev.Bonus.Stat]; if (n == _bonusSeen) return; var b = _ev.Bonus;
        // Long counts speak up half way and at the end. Limits speak up when they are nearly used, and once when broken.
        bool tell = b.AtMost ? n == b.Count + 1 || n <= b.Count && b.Count - n <= 1 && b.Count > 1 : n == b.Count || n < b.Count && (b.Count <= 5 || n >= b.Count / 2 && _bonusSeen < b.Count / 2);
        if (_bonusSeen < 0 || !tell) { _bonusSeen = n; return; }
        if (_bonusRest > 0) return; // Say it when the last card is gone.
        _bonusSeen = n; _bonusRest = 3; Bonus(3, "");
    }
    void Bonus(float seconds, string goal)
    {
        var b = _ev!.Bonus; int n = _watch.Tally[b.Stat]; bool lost = b.AtMost && n > b.Count, met = !b.AtMost && n >= b.Count;
        string p = met ? "Done" : lost ? "Gone" : b.Stat is Stat.AirTenths ? n == 0 ? "" : $"{n / 10} s" : b.Count <= 1 ? "" : $"{n}/{b.Count}"; _hud.ShowGoals(goal, b.Text, p, met, lost, seconds);
    }

    // ---------------------------------------------------------------- the last stretch
    void Arrive(int craft)
    {
        string id = _v.Sim.Craft[craft].PilotId, name = Pilots.Get(id).Short; bool ally = ScoreOf(craft) < 0;
        _hud.Splash(_meet?.Title ?? name, "", 2.6f); Sound.RivalSting(id); Sound.Duck(6, 1.2f);
        _shown[craft] = 0; _hud.SetTag(craft, ally ? $"{name}, ally" : name, ally ? Ui.Ally : Ui.Red); _shown[craft] = ScoreOf(craft);
        if (_lines.Pick(id, ally ? Moment.FinalAlly : Moment.FinalEnemy) is { } l) _air.Say(l.Speaker, l.Text, ally ? -3 : 5, true, true);
        _glance = new Glance(_v.Visuals[craft]); _pane.CameraPass = _glance.Pass;
    }
}

/// <summary>Draws the eye to one craft: the lens narrows and leans toward it for a second and a half, then lets go. The road stays in view and steering is untouched.</summary>
public sealed class Glance(CraftVisual at)
{
    const float In = .3f, Hold = .9f, Out = .55f; float _t;
    public void Pass(PlayerPane pane, float dt)
    {
        _t += dt; if (_t > In + Hold + Out) { pane.CameraPass = null; return; }
        float k = Mathf.SmoothStep(0, 1, Mathf.Clamp(_t < In + Hold ? _t / In : 1 - (_t - In - Hold) / Out, 0, 1)) * (Settings.ReducedShake ? .35f : 1); var cam = pane.Camera; var to = at.Shown.Origin - cam.GlobalPosition;
        if (to.Length() < 12 || (-cam.GlobalBasis.Z).Dot(to.Normalized()) < .5f) return;
        cam.Fov *= 1 - .42f * k; var look = Basis.LookingAt(to.Normalized(), cam.GlobalBasis.Y); cam.GlobalBasis = new Basis(cam.GlobalBasis.Orthonormalized().GetRotationQuaternion().Slerp(look.GetRotationQuaternion(), .3f * k));
    }
}

/// <summary>A party race: who owes whom over their craft, warnings to whoever owes, and points as they are earned.</summary>
public sealed class PartyDesk : IRaceDesk
{
    readonly RaceView _v; readonly PartyGrudges _g; readonly bool[] _tagged; readonly float[] _warnRest; readonly int[] _debt; int _slow;
    public PartyDesk(RaceView view, PartySession night)
    {
        _v = view; _g = night.Live ?? throw new InvalidOperationException("Call PartySession.BuildRace before the race."); int n = view.Sim.Craft.Length; _tagged = new bool[view.Panes.Length * n]; _warnRest = new float[view.Panes.Length]; _debt = new int[view.Panes.Length]; Array.Fill(_debt, -1);
        // Old debts are on every driver's mind from the start. New ones they notice for themselves.
        for (int i = 0; i < n; i++) if (view.Pilot(i) is RivalPilot p) for (int j = 0; j < n; j++) if (j != i) p.Mind.Debt[j] = _g.Owes(j, i);
        foreach (var p in view.Panes) p.Hud.HitsAnnounced = true;
        Tags();
    }
    public void Tick(RaceSim sim)
    {
        _g.Consume(sim); bool any = false;
        while (_g.TryNext(out var c)) { any = true; foreach (var p in _v.Panes) Tell(p, c); }
        if (any) Tags();
        for (int i = 0; i < _warnRest.Length; i++) _warnRest[i] -= Tuning.Dt;
        if (++_slow % 12 == 0 && sim.Started) for (int i = 0; i < _v.Panes.Length; i++) { Warn(i, sim); if (_v.Panes[i].Craft.Salvage) Seek(i, sim); }
    }
    public void Frame(float dt) { }
    static readonly string[] Far = [.. Enumerable.Range(0, 41).Select(i => $"{i * 25} m")];
    /// <summary>For a player who is out: the nearest craft that owes them, and how far off it is. That is where the points are.</summary>
    void Seek(int pane, RaceSim sim)
    {
        var p = _v.Panes[pane]; var me = p.Craft; if (!me.Active) return; int best = -1; float near = 1e9f, at = sim.Course.Routes[me.RouteId].ToMain(me.S);
        foreach (var t in _g.Tags(me.Index)) { var o = sim.Craft[t.Craft]; if (!o.Active) continue; float s = sim.Course.Routes[o.RouteId].ToMain(o.S), d = sim.Course.Main.Closed ? MathX.LoopDelta(at, s, sim.Course.LapLength) : s - at; if (MathF.Abs(d) < MathF.Abs(near)) { near = d; best = o.Index; } }
        int k = best < 0 ? 0 : 1 + Math.Min(40, (int)(MathF.Abs(near) / 25 + .5f)) + 50 * best + (near < 0 ? 1000 : 0); if (k == _debt[pane]) return; _debt[pane] = k;
        // Nobody owes them: shielding someone still wipes a mark.
        if (best < 0) p.Hud.SetRow(1, "Nobody owes you", "", Ui.Bone); else p.Hud.SetRow(1, near < 0 ? $"Slam {p.Hud.Names[best]}, behind" : $"Slam {p.Hud.Names[best]}, ahead", Far[(k - 1) % 50], Ui.Lamp);
    }
    void Tell(PlayerPane p, in PartyChange c)
    {
        int me = p.Craft.Index; var hud = p.Hud; if (me != c.By && me != c.On) return; string by = hud.Names[c.By], on = hud.Names[c.On];
        if (me == c.By)
            switch (c.What)
            {
                case PartyEvent.Payback: hud.ShowPoints(c.Points, c.Marks > 0 ? $"{on} paid back. {c.Marks} to go. Turbo" : $"You and {on} are square. Turbo"); Sound.Ui("give"); break;
                case PartyEvent.NewMark when c.Points == 0: hud.ShowNote(on, $"did not owe you. Now you owe {c.Marks}", true); break;
                case PartyEvent.NewMark: hud.ShowPoints(c.Points, $"You owe {on} {c.Marks}"); break;
                case PartyEvent.Reflected: hud.ShowPoints(c.Points, $"{on} got it back"); break;
                case PartyEvent.AtCap: hud.ShowNote(on, "You owe too much already. No points", true); break;
                case PartyEvent.Covered: hud.ShowNote(on, "covered. One mark gone", false); break;
                default: hud.ShowNote(on, "was saved by your shield", false); break;
            }
        else
            switch (c.What)
            {
                case PartyEvent.Payback: hud.ShowNote(by, c.Marks > 0 ? $"took payback. {c.Marks} to go" : "took payback. You are square", true); break;
                case PartyEvent.NewMark or PartyEvent.AtCap: hud.ShowNote(by, $"hit you and owes you {c.Marks}", true); break;
                case PartyEvent.Reflected: hud.ShowNote(by, "threw it back at you", true); break;
                case PartyEvent.Covered: hud.ShowNote(by, "shielded you. One mark gone", false); break;
                default: hud.ShowNote(by, "shielded you", false); break;
            }
    }
    void Tags()
    {
        int n = _v.Sim.Craft.Length;
        for (int k = 0; k < _v.Panes.Length; k++)
        {
            var p = _v.Panes[k]; foreach (var t in _g.Tags(p.Craft.Index)) { p.Hud.SetTag(t.Craft, t.Text, Tint(t.Craft)); _tagged[k * n + t.Craft] = true; }
            for (int i = 0; i < n; i++) if (_tagged[k * n + i] && _g.Owes(i, p.Craft.Index) == 0) { p.Hud.SetTag(i, "", default); _tagged[k * n + i] = false; }
        }
    }
    /// <summary>Players wear their own colour. Everyone else wears their paint, light enough to read.</summary>
    Color Tint(int craft) { var c = _v.Sim.Craft[craft]; return c.Player >= 0 ? Ui.PlayerColour(c.Player) : new Color(Pilots.Get(c.PilotId).Paint).Lightened(.12f); }
    /// <summary>The one who owes hears about it when the one they owe is close enough to do something.</summary>
    void Warn(int pane, RaceSim sim)
    {
        if (_warnRest[pane] > 0) return; var me = _v.Panes[pane].Craft; if (!me.Active || me.Protect > 0) return;
        foreach (var w in _g.Warnings(me.Index))
        {
            var o = sim.Craft[w.Craft]; double d = me.Progress - o.Progress; if (!o.Active || d is < -12 or > 110) continue;
            _v.Panes[pane].Hud.Warn(w.Text); _warnRest[pane] = 14; return;
        }
    }
}

/// <summary>Rows under the lap clock for the modes that need one: the gap to a ghost, who goes out next, the team's place.</summary>
public sealed class ModeDesk : IRaceDesk
{
    readonly RaceView _v; readonly RaceMode _mode; readonly GhostPace? _pace; int _n, _hundredths = int.MinValue, _next = -2; readonly int[] _points = new int[8], _best = new int[8], _teamKey; string _gap = "";
    public ModeDesk(RaceView view, Ghost? rival) { _v = view; _mode = view.Sim.Config.Mode; _pace = rival != null ? new(rival, view.Sim.Course) : null; _teamKey = new int[view.Panes.Length]; }
    public void Frame(float dt) { }
    public void Tick(RaceSim sim)
    {
        if (_n++ % 6 != 0 || !sim.Started) return;
        if (_pace != null) Gap(sim); else if (_mode == RaceMode.Elimination) Next(sim); else if (_mode == RaceMode.Teams) Teams(sim);
    }
    void Gap(RaceSim sim)
    {
        var me = _v.Panes[0].Craft; if (me.Progress < 5) return; float d = (me.Finished ? me.FinishTime : sim.Clock) - _pace!.ClockAt(me.Finished ? 1e9 : me.Progress); int h = (int)MathF.Round(d * 100); if (h == _hundredths) return;
        _hundredths = h; _gap = (h <= 0 ? "−" : "+") + $"{Math.Abs(h) / 100}.{Math.Abs(h) % 100:00}"; _v.Panes[0].Hud.SetRow(0, h <= 0 ? "Ahead of ghost" : "Behind ghost", _gap, h <= 0 ? Ui.Ally : Ui.RedText);
    }
    static readonly string[] In = [.. Enumerable.Range(0, 100).Select(i => $"{i * 50} m")]; readonly string?[] _outIn = new string?[16];
    void Next(RaceSim sim)
    {
        var (last, far) = sim.NextOut; int k = last < 0 ? -1 : last * 100 + Math.Min(99, (int)(far / 50) + 1); if (k == _next) return; _next = k; string m = last < 0 ? "" : In[k % 100];
        foreach (var p in _v.Panes) if (last < 0) p.Hud.SetRow(0, "", "", default); else if (p.Craft.Index == last) p.Hud.SetRow(0, "You go out next", "", Ui.RedText); else p.Hud.SetRow(0, _outIn[last] ??= p.Hud.Names[last] + " goes out in", m, Ui.Bone);
    }
    void Teams(RaceSim sim)
    {
        Array.Clear(_points); Array.Fill(_best, 99); foreach (var c in sim.Craft) { if (c.Team < 0) continue; _points[c.Team] += RaceSim.PlacePoints[Math.Min(c.Place, 8) - 1] * (c.FinishedCharged ? 2 : 1); _best[c.Team] = Math.Min(_best[c.Team], c.Place); }
        for (int k = 0; k < _v.Panes.Length; k++)
        {
            int t = _v.Panes[k].Craft.Team, place = 1; if (t < 0) continue; for (int o = 0; o < 8; o++) if (o != t && _best[o] < 99 && (_points[o] > _points[t] || _points[o] == _points[t] && _best[o] < _best[t])) place++;
            int key = place * 1000 + _points[t]; if (key == _teamKey[k]) continue; _teamKey[k] = key; _v.Panes[k].Hud.SetRow(0, "Team " + Ui.Ordinal(place), _points[t].ToString(), Ui.Ally);
        }
    }
}
