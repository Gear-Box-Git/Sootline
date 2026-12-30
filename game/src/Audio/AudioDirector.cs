using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>
/// Everything one race makes you hear. Each sound is placed around the nearest player's camera inside a private audio world,
/// so one, two or four listeners share one honest stereo mix. In split screen, sounds also lean toward their pane.
/// </summary>
public partial class AudioDirector(RaceView race) : Node
{
    const int Pool = 26, RocketSlots = 5, Heard = 5;
    enum L { Wind, Airbrake, Scrape, Wake, Shield, Turbo }
    static readonly Sfx[] LoopIds = [Sfx.Wind, Sfx.Airbrake, Sfx.Scrape, Sfx.Wake, Sfx.ShieldLoop, Sfx.TurboLoop];
    struct Voice { public AudioStreamPlayer3D P; public int Id, Rank; public float Gain, Ends; }
    sealed class Ear
    {
        public Craft C = null!; public Camera3D Cam = null!; public float Shift;
        public readonly AudioStreamPlayer3D[] Loop = new AudioStreamPlayer3D[6]; public readonly float[] Gain = new float[6];
        public AudioStreamPlayer3D Slug = null!, Hound = null!; public float SlugIn, HoundIn, LockWait, Threat; public int Lock = -1; public bool Turbo, Brake;
    }
    sealed class Motor { public readonly AudioStreamPlayer3D[] P = new AudioStreamPlayer3D[3]; public float Rpm, Load, Rev, Pitch = 1; }

    readonly RaceView _race = race; readonly SoundNode _s = Sound.Live; readonly RandomNumberGenerator _rng = new();
    readonly SubViewport _room = new() { Name = "AudioRoom", Size = new(2, 2), OwnWorld3D = true, AudioListenerEnable3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled };
    readonly Voice[] _pool = new Voice[Pool]; readonly float[] _last = new float[SoundBank.Sfx.Length]; readonly int[] _lastVar = new int[SoundBank.Sfx.Length];
    readonly AudioStreamPlayer3D[] _rk = new AudioStreamPlayer3D[RocketSlots]; readonly int[] _rkId = new int[RocketSlots]; readonly float[] _rkPitch = new float[RocketSlots];
    Ear[] _ears = []; Motor[] _motors = []; float[] _scrape = [], _wallAt = [], _near = []; float _now, _shown, _thunder = 6, _split = 1; bool _done, _quit; Place _zone;

    /// <summary>Radio line: about <paramref name="seconds"/> of garbled voice. mood: below 0 hostile, 0 neutral, above 0 friendly.</summary>
    public static void Radio(string pilotId, int mood, float seconds) => Sound.Radio(pilotId, mood, seconds);

    // ------------------------------------------------------------------ set-up
    AudioStreamPlayer3D Emitter(StringName bus, AudioStream? s = null)
    {
        // Distance and Doppler are worked out here, against the nearest player. Godot only pans.
        var p = new AudioStreamPlayer3D { Bus = bus, Stream = s, AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.Disabled, AttenuationFilterCutoffHz = 20500, DopplerTracking = AudioStreamPlayer3D.DopplerTrackingEnum.Disabled, MaxDb = 6, PanningStrength = 1.2f, Position = new(0, 0, -10) };
        _room.AddChild(p); return p;
    }
    public override void _Ready()
    {
        AddChild(_room); _room.AddChild(new Camera3D { Current = true, CullMask = 0 });
        for (int i = 0; i < Pool; i++) _pool[i] = new Voice { P = Emitter(SoundNode.BusWorld), Id = -1 };
        for (int i = 0; i < RocketSlots; i++) { _rk[i] = Emitter(SoundNode.BusWorld); _rkId[i] = -1; }
        var sim = _race.Sim; int n = sim.Craft.Length; _scrape = new float[n]; _wallAt = new float[n]; _near = new float[n]; _motors = new Motor[n]; Array.Fill(_last, -9);
        for (int i = 0; i < n; i++)
        {
            var m = _motors[i] = new Motor(); var set = _s.EngineLoops.GetValueOrDefault(sim.Craft[i].PilotId) ?? _s.EngineLoops["seven"];
            for (int k = 0; k < 3; k++) m.P[k] = Emitter(SoundNode.BusEngine, set[k]);
        }
        _zone = sim.Course.Main.At(sim.Craft[0].S).Zone; _s.Mix = new MusicMix { ChargeLeft = -1, Intensity = .1f }; Zone(1); Sound.Ambience(Bed(_zone), RainIn(_zone)); Sound.PlayMusic(Track(), .8f);
    }
    /// <summary>Panes are laid out after this node is ready, so ears are fitted on the first frame.</summary>
    void FitEars()
    {
        var panes = _race.Panes; if (panes.Length == 0) return;
        _split = 1 / MathF.Sqrt(panes.Length); _ears = new Ear[panes.Length];
        for (int i = 0; i < panes.Length; i++)
        {
            var e = _ears[i] = new Ear { C = panes[i].Craft, Cam = panes[i].Camera, Shift = panes.Length == 1 ? 0 : i % 2 == 0 ? -.45f : .45f };
            for (int k = 0; k < 6; k++) e.Loop[k] = Emitter(k == 0 ? SoundNode.BusSfx : SoundNode.BusWorld, _s.Bank[(int)LoopIds[k]][0]);
            e.Slug = Emitter(SoundNode.BusAlert, _s.Bank[(int)Sfx.WarnSlug][0]); e.Hound = Emitter(SoundNode.BusAlert, _s.Bank[(int)Sfx.WarnHound][0]);
            e.Slug.Position = e.Hound.Position = At(e.Shift * 1.5f);
        }
    }
    string Track()
    {
        if (_race.Sim.Config.Mode == RaceMode.Duel) return "duel";
        var c = _race.Sim.Course;
        return c.Place switch { Place.Works => "works", Place.Sump => "sump", Place.Haul => "haul", _ => c.Id.Length > 0 && c.Id[^1] is >= '0' and <= '9' && (c.Id[^1] - '0') % 2 == 0 ? "stacks2" : "stacks1" };
    }
    static Sfx Bed(Place p) => p switch { Place.Works => Sfx.AmbStorm, Place.Sump => Sfx.AmbSea, _ => Sfx.AmbCity };
    static float RainIn(Place p) => p switch { Place.Works => 1, Place.Sump => 0, _ => .6f };
    public override void _ExitTree()
    {
        _quit = true; foreach (var c in _room.GetChildren()) if (c is AudioStreamPlayer3D p) p.Stop();
        // When the whole game closes, Sound may already be gone. Never wake it again from here.
        if (IsInstanceValid(_s) && _s.IsInsideTree()) { _s.Mix = new MusicMix { ChargeLeft = -1, Intensity = .3f }; _s.Ambience(null, 0); }
    }

    // ------------------------------------------------------------------ placing sounds
    static Vector3 At(float pan) { pan = Math.Clamp(pan, -.95f, .95f); return new(pan * 10, 0, -MathF.Sqrt(1 - pan * pan) * 10); }
    static float Fall(float d, float reach) => 1 / (1 + MathF.Pow(Math.Max(0, d - 4) / reach, 1.6f));
    Ear? EarOf(int craft) { foreach (var e in _ears) if (e.C.Index == craft) return e; return null; }
    Ear Nearest(Vector3 pos, out float dist)
    {
        Ear best = _ears[0]; dist = 1e9f;
        foreach (var e in _ears) { float d = e.C.Pos.G().DistanceTo(pos); if (d < dist) { dist = d; best = e; } }
        return best;
    }
    float PanOf(Ear e, Vector3 pos)
    {
        var r = pos - e.Cam.GlobalPosition; float l = r.Length(); if (l < .5f) return e.Shift;
        return e.Cam.GlobalBasis.X.Dot(r) / l * (_ears.Length > 1 ? .55f : .85f) + e.Shift;
    }

    /// <summary>Plays one effect in a pool of limited size. rank 3 is never dropped for anything below it.</summary>
    void Shot(Sfx id, float gain, float pan, int rank = 1, float pitch = 0, float gap = .05f, bool alert = false)
    {
        int k = (int)id; if (gain < .03f || _now - _last[k] < gap || _now - _shown > .5f) return;
        int slot = -1, same = 0, sameAt = -1; float worst = 1e9f, sameWorst = 1e9f;
        for (int i = 0; i < Pool; i++)
        {
            ref var v = ref _pool[i]; float left = v.Ends - _now, score = left <= 0 ? -1 : v.Rank * 10 + v.Gain + Math.Min(left, 1);
            if (score < worst) { worst = score; slot = i; }
            if (left > 0 && v.Id == k) { same++; if (score < sameWorst) { sameWorst = score; sameAt = i; } }
        }
        if (same >= 3) { if (_pool[sameAt].Gain > gain * 1.5f && rank <= _pool[sameAt].Rank) return; slot = sameAt; }
        else if (worst > rank * 10 + gain + 1) return;
        var b = _s.Bank[k]; int n = b.Length, w = n == 1 ? 0 : (_lastVar[k] + _rng.RandiRange(1, n - 1)) % n; _lastVar[k] = w; _last[k] = _now;
        bool tone = SoundBank.Sfx[k].Tone; float p = (tone ? _s.KeyPitch : 1) * (pitch > 0 ? pitch : tone ? 1 : _rng.RandfRange(.95f, 1.05f));
        ref var s = ref _pool[slot]; s.Id = k; s.Rank = rank; s.Gain = gain; s.Ends = _now + (float)b[w].GetLength() / p;
        s.P.Stream = b[w]; var bus = alert ? SoundNode.BusAlert : SoundNode.BusWorld; if (s.P.Bus != bus) s.P.Bus = bus; s.P.VolumeDb = Mathf.LinearToDb(gain); s.P.PitchScale = p; s.P.Position = At(pan); s.P.Play();
    }
    /// <summary>A sound that belongs to a player: full level, in their pane.</summary>
    void Own(Ear e, Sfx id, float gain = 1, int rank = 2, float pitch = 0, float gap = .05f) => Shot(id, gain * (_ears.Length > 1 && !Warns(id) ? .8f : 1), e.Shift, rank, pitch, gap, Warns(id) || (rank >= 3 && _s.Mix.Air > 0));
    /// <summary>Sounds a player must act on. They have a bus of their own, which silence in the air and big hits do not touch.</summary>
    static bool Warns(Sfx id) => id is Sfx.Incoming or Sfx.StrikeWarn or Sfx.Tick or Sfx.FinalLap;
    /// <summary>In split screen warnings come all the time, so the mix gives way less to each.</summary>
    float Depth => _ears.Length > 2 ? .9f : 1;
    /// <summary>A sound out on the course: level and pan from the nearest player.</summary>
    void Out(Sfx id, Vector3 pos, float gain = 1, float reach = 32, int rank = 1, float pitch = 0, float gap = .05f)
    {
        var e = Nearest(pos, out float d); Shot(id, gain * Fall(d, reach), PanOf(e, pos), rank, pitch, gap);
    }
    /// <summary>Own if any craft named is a player's, otherwise out on the course and quieter.</summary>
    void Either(Sfx id, int a, int b, Vector3 pos, float own = 1, float other = .7f, float reach = 32, int rank = 2, float pitch = 0)
    {
        var e = EarOf(a) ?? EarOf(b); if (e != null) Own(e, id, own, rank, pitch); else Out(id, pos, other, reach, rank - 1, pitch);
    }
    void Blast(Vector3 pos, int a, int b, float own = 1)
    {
        var e = EarOf(b); if (e != null) { Own(e, Sfx.Explode, own, 3); Sound.Duck(7, .35f); return; }
        Nearest(pos, out float d); if (d < 85) Out(Sfx.Explode, pos, .85f, 45, 2); else Out(Sfx.ExplodeFar, pos, 1, 260);
        if (d > 60 && EarOf(a) is { } mine) Own(mine, Sfx.ExplodeFar, .7f, 2, 1.15f); // your own shot landing always reaches you
    }

    /// <summary>A rocket went by without touching: a slap of air on the side it passed.</summary>
    public void NearMiss(int craft, Vector3 off)
    {
        if (EarOf(craft) is not { } e) return; _now = _race.Sim.Time; float pan = PanOf(e, e.C.Pos.G() - off * 3);
        Shot(Sfx.AirbrakeOn, 1.1f, pan, 3, 1.55f, 0); Shot(Sfx.Launch, .7f, pan, 2, 1.3f, 0);
    }

    // ------------------------------------------------------------------ events. Every Ev has a case: a sound, or silence with a reason.
    public void On(in RaceEvent e)
    {
        var sim = _race.Sim; _now = sim.Time; if (_ears.Length == 0) FitEars(); if (_ears.Length == 0) return;
        var pos = e.Pos.G(); var me = EarOf(e.A); var them = EarOf(e.B);
        switch (e.Kind)
        {
            case Ev.CountdownBeep: Shot(Sfx.Count, 1, 0, 3, 1); foreach (var m in _motors) m.Rev = _rng.RandfRange(.1f, .5f); break;
            case Ev.Go: Shot(Sfx.Go, 1, 0, 3); foreach (var m in _motors) m.Rev = .3f; break;
            case Ev.LapDone:
                if (me == null || me.C.Finished) break; // rivals' laps are the HUD's business
                if (Last(me.C)) { if (!sim.Course.Main.Closed) FinalLap(me); } else Own(me, Sfx.Lap);
                break;
            case Ev.FinalLap: if (me != null) FinalLap(me); break;
            case Ev.Finished: if (me != null) { Own(me, Sfx.Finish, 1, 3); Sound.Duck(6, 1.2f); Home(); } else if (!_done) Shot(Sfx.FinishFar, .9f, 0, 1, 0, 1.5f); break;
            case Ev.RaceOver: Home(true); break; // silence: the closing music already carries it
            case Ev.Overtake:
                if (sim.Clock < 6) break; // the first seconds are a scrum, and a chime for each pass would be noise
                if (me != null) Own(me, Sfx.Overtake, 1, 1, 0, .9f); else if (them != null) Own(them, Sfx.Overtaken, 1, 1, 0, .9f);
                break;
            case Ev.PadTaken:
                var pad = (PadKind)(int)e.Value switch { PadKind.Slug => Sfx.PadSlug, PadKind.Hound => Sfx.PadHound, _ => Sfx.PadTurbo };
                if (me != null) Own(me, pad); else Out(pad, pos, .3f, 14, 0); break;
            case Ev.Fired: bool slug = (PadKind)(int)e.Value == PadKind.Slug; Either(slug ? Sfx.SlugFire : Sfx.HoundFire, e.A, -1, pos, 1, .9f, 40); break;
            case Ev.RocketHit: Blast(pos, e.A, e.B); if (them != null) them.Threat = 1; break;
            case Ev.RocketBlocked:
                Either(Sfx.ShieldBlock, e.A, -1, pos, 1, .8f, 32, 3);
                if (e.Value == 0) { if (me != null) Own(me, Sfx.ExplodeFar, .8f); else Out(Sfx.ExplodeFar, pos, .7f, 90); if (me == null && them != null) Own(them, Sfx.ShieldBlock, .3f, 1, .8f); }
                else if (e.Value == 2 && me != null) Own(me, Sfx.Splash, .9f);
                break;
            case Ev.RocketReflected:
                if (me != null) { Own(me, Sfx.Reflect, 1.1f, 3, 1); Sound.Duck(11, .8f); } else if (them != null) { Own(them, Sfx.Reflect, .7f, 3, 1); Sound.Duck(6, .4f); } else Out(Sfx.Reflect, pos, .6f, 40, 2, 1);
                break;
            case Ev.RocketCovered: Either(Sfx.ShieldBlock, e.A, e.B, pos, 1, .7f, 32, 3, 1.19f); if (me != null || them != null) Own((me ?? them)!, Sfx.UiGive, .5f, 1); break;
            case Ev.RocketExpired:
                if (e.Value == 1) Out(Sfx.ExplodeFar, pos, .8f, 60); else if (e.Value == 2) Out(Sfx.ShieldBlock, pos, .5f, 25, 1, .8f);
                break; // 0 is silence: the motor burns out and its loop simply stops
            case Ev.Warning: // the beeps in Warn() run on to the moment of impact
                if (them != null) { Own(them, Sfx.Incoming, 1, 3, 1, .12f); Sound.MakeRoom(.7f, Depth); } else if (me != null) Own(me, Sfx.Lock, .6f, 1, 1.12f); // your own shot is nearly there
                break;
            case Ev.Slammed: Either(Sfx.Slam, e.A, -1, pos, 1, .7f, 22); break;
            case Ev.SlamHit: Either(Sfx.SlamHit, e.A, e.B, pos, 1, .7f, 28, 3); if (them != null) { them.Threat = 1; Sound.Duck(5, .2f); } break;
            case Ev.Bump: Either(Sfx.Bump, e.A, e.B, pos, .35f + .65f * e.Value, .25f + .45f * e.Value, 20, 1); break;
            case Ev.WallHit:
                _scrape[e.A] = 1; if (_now - _wallAt[e.A] < .22f) break; // a long scrape is one loop, not a machine gun of hits
                if (e.Value > .06f) { _wallAt[e.A] = _now; Either(e.Value > .38f ? Sfx.WallBig : Sfx.Wall, e.A, -1, pos, .45f + .55f * e.Value, .25f + .45f * e.Value, 20, e.Value > .38f ? 2 : 1); }
                break;
            case Ev.Wrecked: if (them != null) { Own(them, Sfx.Wreck, 1, 3); Sound.Duck(9, .8f); } else Out(Sfx.Wreck, pos, .9f, 55, 2); break;
            case Ev.Rejoined or Ev.Reset: Either(Sfx.Rejoin, e.A, -1, pos, 1, .35f, 16); break;
            case Ev.TurboOn: Either(Sfx.TurboOn, e.A, -1, pos, 1, .5f, 18, 2, 0); break;
            case Ev.Surge: Either(Sfx.TurboOn, e.A, -1, pos, .9f, .35f, 18, 2, 1.18f); break; // the turbo's own voice, a little higher: same kind of push, not the tank
            case Ev.VentBlow: Out(Sfx.ExplodeFar, pos, .8f, 45, 1, 1.25f); break;
            case Ev.VentHit: if (them != null) { Own(them, Sfx.Burst, .8f, 3); them.Threat = 1; Sound.Duck(5, .3f); } else Out(Sfx.Burst, pos, .4f, 25); break;
            case Ev.TurboEmpty: if (me != null) Own(me, Sfx.TurboOff); break; // a rival's empty tank is theirs to know
            case Ev.ShieldUp: Either(Sfx.ShieldUp, e.A, -1, pos, 1, .5f, 14); break;
            case Ev.ShieldEmpty: Either(Sfx.ShieldEmpty, e.A, -1, pos, 1, .5f, 16); break;
            case Ev.StrikeWarn: if (them != null) { Own(them, Sfx.StrikeWarn, 1.25f, 3, 1); Sound.MakeRoom(1.1f, Depth); } else Out(Sfx.StrikeWarn, pos, .45f, 40, 1, 1); break;
            case Ev.Strike: if (them != null) { Own(them, Sfx.Strike, 1, 3); Sound.Duck(10, .7f); } else { Out(Sfx.Strike, pos, .9f, 60, 2); Shot(Sfx.Thunder, .7f, 0, 1, .9f, 2); } break;
            case Ev.ChargePassed: Either(Sfx.PassZap, e.A, e.B, pos, 1, .7f, 40, 3); break;
            case Ev.ChargeGrounded: Either(Sfx.Ground, e.A, -1, pos, 1, .7f, 35); break;
            case Ev.ChargeBurst: if (them != null) { Own(them, Sfx.Burst, 1, 3); Sound.Duck(10, .6f); } else Either(Sfx.Burst, e.A, -1, pos, .7f, .9f, 55); break;
            case Ev.ChargeTick: if (me != null && e.Value > .01f) Own(me, Sfx.Tick, 1.1f + .1f * (9 - e.Value), 3, MathF.Pow(2, (9 - e.Value) / 12f)); if (me != null) Sound.MakeRoom(.14f, Depth); break; // a semitone up each second
            case Ev.WaterWall: Either(Sfx.WaterWall, e.A, -1, pos, 1, .9f, 35); break;
            case Ev.WaterWallHit: Either(Sfx.WaterHit, e.B, e.A, pos, them != null ? 1 : .6f, .8f, 35, 3); if (them != null) { them.Threat = 1; Sound.Duck(6, .3f); } break;
            case Ev.Launched: if (me != null) Own(me, Sfx.Launch); else Out(Sfx.Launch, pos, .4f, 14, 0); break;
            case Ev.Landed:
                var c = sim.Craft[e.A]; bool wet = sim.Water != null && sim.Course.Routes[c.RouteId].At(c.S).Kind == SurfaceKind.Water; float hard = Math.Clamp(e.Value / 1.2f, .3f, 1);
                Either(wet ? Sfx.LandWater : Sfx.Land, e.A, -1, pos, hard, .6f * hard, 22, 2); if (wet) { Either(Sfx.Splash, e.A, -1, pos, .7f * hard, .5f * hard, 25, 1); if (me != null) Own(me, Sfx.SlamDown, Math.Clamp(.22f + e.Value * .5f, .3f, 1), 2, 1); }
                break;
            case Ev.GateMissed: if (me != null) Own(me, Sfx.GateMiss); break;
            case Ev.GatePassed: if (me != null) Own(me, Sfx.GateOk, .8f, 1); break;
            case Ev.WallSlam: Either(Sfx.WallBig, e.A, e.B, pos, 1, .7f, 30, 3, .82f); if (them != null) Sound.Duck(5, .25f); break; // lower than a plain wall hit: two weights, not one
            case Ev.Arrived: break; // silence: the race desk plays the rival's own sting
            case Ev.Eliminated: Shot(Sfx.Out, me != null ? 1 : .8f, me?.Shift ?? 0, 3); if (me != null) { Sound.Duck(8, 1); Home(); } break;
            case Ev.Salvaged: if (me != null && e.Value < 1) Own(me, Sfx.GateOk, 1, 2); break;
            default: GD.PushWarning("No sound decision for " + e.Kind); break;
        }
    }
    bool Last(Craft c) => _race.Sim.Course.Main.Closed ? c.Lap >= _race.Sim.Laps && _race.Sim.Laps > 1 : c.Quarter >= 3;
    void FinalLap(Ear e) { Own(e, Sfx.FinalLap, 1, 3); Sound.Duck(8, .8f); _s.Mix.Final = true; }
    /// <summary>When every local player is home the race music gives way to a verdict, then to the results loop.</summary>
    void Home(bool force = false)
    {
        if (_done) return; int best = 99; bool won = false;
        foreach (var e in _ears) { bool outNow = e.C.Finished || e.C.State == CraftState.Eliminated && !e.C.Salvage; if (!outNow && !force) return; if (e.C.Finished) best = Math.Min(best, e.C.Place); }
        won = best <= (_race.Sim.Craft.Length <= 2 ? 1 : 3); _done = true; _s.Mix.Final = false; Sound.PlayMusic(won ? "victory" : "defeat", .5f);
    }

    // ------------------------------------------------------------------ every frame
    public void Present(float dt)
    {
        if (_quit) return; if (_ears.Length == 0) { FitEars(); if (_ears.Length == 0) return; }
        _now = _shown = _race.Sim.Time; dt = Math.Min(dt, .1f); _s.Mix.Paused = _race.Paused; if (_race.Paused) { foreach (var e in _ears) { e.Gain[0] = 0; e.Loop[0].Stop(); } return; } // wind skips the World bus, so it is stopped by hand
        Engines(dt); foreach (var e in _ears) Cockpit(e, dt); Rockets(dt); Music(dt);
        for (int i = 0; i < _scrape.Length; i++) _scrape[i] = Mathf.MoveToward(_scrape[i], 0, dt * 6);
    }
    static void Feed(AudioStreamPlayer3D p, float gain, float pitch, float pan)
    {
        if (gain < .006f) { if (p.Playing) p.Stop(); return; }
        p.VolumeDb = Mathf.LinearToDb(gain); p.PitchScale = Math.Clamp(pitch, .2f, 3); p.Position = At(pan); if (!p.Playing) p.Play();
    }
    /// <summary>Doppler between a source and the craft that hears it.</summary>
    static float Doppler(Vector3 pos, Vector3 vel, Ear e)
    {
        var d = pos - e.C.Pos.G(); float l = d.Length(); if (l < 3) return 1; d /= l;
        return Math.Clamp((340 + e.C.Vel.G().Dot(d)) / Math.Max(120, 340 + vel.Dot(d)), .7f, 1.45f);
    }
    void Engines(float dt)
    {
        var craft = _race.Sim.Craft; float top = _race.Sim.TopSpeed;
        for (int i = 0; i < craft.Length; i++) Nearest(craft[i].Pos.G(), out _near[i]);
        for (int i = 0; i < craft.Length; i++)
        {
            var c = craft[i]; var m = _motors[i]; var own = EarOf(i); var pos = _race.Visuals[i].Shown.Origin; var e = own ?? Nearest(pos, out _);
            bool dead = c.State is CraftState.Wrecked or CraftState.Eliminated; float r = Math.Clamp(c.Speed / top, 0, 1.4f), k = 1 - MathF.Exp(-7 * dt);
            m.Rev = Mathf.MoveToward(m.Rev, 0, dt * 1.1f); m.Rpm = Mathf.Lerp(m.Rpm, dead ? 0 : Math.Max(r, m.Rev) + (c.Airborne ? .07f : 0) + (c.Boosting ? .12f : 0) + (c.State == CraftState.Spinning ? .25f * MathF.Sin(_now * 9) : 0), k);
            m.Load = Mathf.Lerp(m.Load, dead ? 0 : c.Boosting ? 1.25f : .4f + .6f * Math.Max(c.Input.Accel, m.Rev), k);
            int rank = 0; if (own == null) for (int j = 0; j < craft.Length; j++) if (j != i && EarOf(j) == null && (_near[j] < _near[i] || (_near[j] == _near[i] && j < i))) rank++;
            float g = own != null ? .74f * _split : rank < Heard ? .62f * Fall(_near[i], 15) * (rank < 3 ? 1 : .7f) : 0; if (c.State is CraftState.Eliminated or CraftState.Waiting) g = 0;
            float rp = m.Rpm, pitch = (.42f + .58f * MathF.Pow(Math.Max(rp, 0), .85f)) * (own == null ? Doppler(pos, c.Vel.G(), e) : 1 - .035f * MathF.Abs(c.Steer) + .012f * MathF.Sin(_now * .9f + i)); m.Pitch = Mathf.Lerp(m.Pitch, pitch, 1 - MathF.Exp(-14 * dt));
            float pan = own != null ? own.Shift - c.Steer * .08f : PanOf(e, pos);
            Feed(m.P[0], g * (1.05f - .45f * Math.Min(rp, 1)) * (.6f + .4f * m.Load), m.Pitch, pan);
            Feed(m.P[1], g * Mathf.SmoothStep(.04f, .55f, rp) * (.35f + .65f * m.Load), m.Pitch, pan);
            Feed(m.P[2], g * Mathf.SmoothStep(.25f, 1f, rp) * (own != null ? .5f + .12f * m.Load : 1), m.Pitch, pan); // our own whine never stops, so it stays back
        }
    }
    void Cockpit(Ear e, float dt)
    {
        var c = e.C; var sim = _race.Sim; float r = c.Speed / sim.TopSpeed; bool racing = c.State is CraftState.Racing or CraftState.Spinning, wet = false;
        var f = sim.Course.Routes[c.RouteId].At(c.S); wet = f.Kind == SurfaceKind.Water && sim.Water != null;
        bool rub = racing && !wet && c.Speed > 12 && MathF.Abs(c.Lat) > f.Half - Tuning.CraftRadius - .05f && c.Height < 3; if (rub) _scrape[c.Index] = 1;
        float ab = racing ? Math.Max(c.Input.AirLeft, c.Input.AirRight) * Math.Clamp(c.Speed / 45, 0, 1) : 0, air = c.Airborne ? 1 : 0;
        if (ab > .4f && !e.Brake) { e.Brake = true; Own(e, Sfx.AirbrakeOn, .8f, 1, 0, .25f); } else if (ab < .1f) e.Brake = false;
        if (e.Turbo && !c.TurboOn && c.TurboTank > 0) Own(e, Sfx.TurboOff, .7f, 1, 0, .3f); e.Turbo = c.TurboOn;
        Loop(e, L.Wind, MathF.Pow(Math.Clamp(r, 0, 1.4f), 2) * .9f * (1 - .72f * _s.Mix.Air) + (sim.Water == null ? air * .25f : 0), .7f + .4f * r + .12f * air, 3, dt);
        Loop(e, L.Airbrake, ab, .8f + .35f * r, 12, dt);
        Loop(e, L.Scrape, _scrape[c.Index] > .3f ? .35f + .5f * Math.Min(r, 1) : 0, .7f + .45f * r, 16, dt);
        Loop(e, L.Wake, wet && !c.Airborne ? Math.Clamp(r, 0, 1) : 0, .75f + .4f * r, 9, dt);
        Loop(e, L.Shield, c.ShieldUp ? 1 : 0, .85f + .15f * c.ShieldTank / Math.Max(.1f, c.ShieldCapacity), 12, dt);
        Loop(e, L.Turbo, c.TurboOn ? 1 : c.Surge > 0 ? .8f : 0, .85f + .2f * r, 10, dt);
        Warn(e, dt);
    }
    void Loop(Ear e, L which, float want, float pitch, float speed, float dt)
    {
        int k = (int)which; e.Gain[k] = Mathf.Lerp(e.Gain[k], want, 1 - MathF.Exp(-speed * dt)); Feed(e.Loop[k], e.Gain[k] * _split, pitch, e.Shift);
    }
    /// <summary>Beeps close up as impact nears. Slug is a low flat double knock, Hound a rising yelp. These voices are never shared or stolen.</summary>
    void Warn(Ear e, float dt)
    {
        float slug = 99, hound = 99; e.SlugIn -= dt; e.HoundIn -= dt; e.LockWait -= dt; e.Threat = Mathf.MoveToward(e.Threat, 0, dt * .2f); var c = e.C;
        if (c.State == CraftState.Racing)
            foreach (var r in _race.Sim.Rockets)
                if (r.Owner != c.Index) { if (r.Kind == PadKind.Slug) slug = Math.Min(slug, r.Impact[c.Index]); else hound = Math.Min(hound, r.Impact[c.Index]); }
        Beep(e.Slug, ref e.SlugIn, slug, .5f); Beep(e.Hound, ref e.HoundIn, hound, 1); if (Math.Min(slug, hound) < 5) e.Threat = Math.Max(e.Threat, .8f);
        int t = !c.Charged && c.State == CraftState.Racing && _race.Sim.Started && c.ShotCount > 0 && c.Shot(0) == PadKind.Hound ? _race.Sim.HoundTarget(c) : -1;
        if (t >= 0 && t != e.Lock && e.LockWait <= 0) { Own(e, Sfx.Lock, .8f, 1); e.LockWait = 1.2f; }
        e.Lock = t;
    }
    void Beep(AudioStreamPlayer3D p, ref float wait, float ttt, float rise)
    {
        if (ttt > 5.5f || wait > 0) { if (ttt <= 5.5f) wait = Math.Min(wait, Gap(ttt)); else if (wait < 0) wait = 0; return; }
        float near = 1 - Math.Clamp(ttt / 2.5f, 0, 1); p.PitchScale = 1 + .3f * near * rise; p.VolumeDb = Mathf.LinearToDb((.7f + .7f * near) * (_ears.Length > 2 ? .8f : 1)); p.Play(); wait = Gap(ttt); Sound.MakeRoom(.12f, Depth);
    }
    static float Gap(float ttt) => Math.Clamp(ttt * .2f, .135f, .75f);

    void Rockets(float dt)
    {
        var list = _race.Sim.Rockets;
        for (int s = 0; s < RocketSlots; s++) { if (_rkId[s] < 0) continue; bool live = false; foreach (var r in list) if (r.Id == _rkId[s]) { live = true; break; } if (!live) { _rkId[s] = -1; _rk[s].Stop(); } }
        foreach (var r in list)
        {
            int slot = -1, free = -1; for (int s = 0; s < RocketSlots; s++) { if (_rkId[s] == r.Id) slot = s; else if (_rkId[s] < 0) free = s; }
            var pos = r.Pos.G(); var e = Nearest(pos, out float d);
            if (slot < 0) { if (free < 0 || d > 160) continue; slot = free; _rkId[slot] = r.Id; _rk[slot].Stream = _s.Bank[(int)(r.Kind == PadKind.Slug ? Sfx.SlugLoop : Sfx.HoundLoop)][0]; _rkPitch[slot] = 1; }
            // It leaves the rail low and soft and burns up to a scream. Burn is zero once a rocket flies at full speed from the start.
            float u = r.Burn <= 0 ? 1 : Math.Clamp(1 - (r.Top - r.Vel.Length()) / (r.Kind == PadKind.Slug ? Tuning.SlugSpeed : Tuning.HoundSpeed), 0, 1);
            _rkPitch[slot] = Mathf.Lerp(_rkPitch[slot], Doppler(pos, r.Vel.G(), e) * (.62f + .46f * u), 1 - MathF.Exp(-16 * dt)); Feed(_rk[slot], (.45f + .6f * u) * Fall(d, 26 + 10 * u), _rkPitch[slot], PanOf(e, pos));
        }
    }
    void Zone(float k)
    {
        ref var m = ref _s.Mix; m.Stacks = Mathf.MoveToward(m.Stacks, _zone is Place.Stacks or Place.Haul ? 1 : 0, k); m.Works = Mathf.MoveToward(m.Works, _zone == Place.Works ? 1 : 0, k); m.Sump = Mathf.MoveToward(m.Sump, _zone == Place.Sump ? 1 : 0, k);
    }
    void Music(float dt)
    {
        var sim = _race.Sim; var lead = _ears[0].C; var z = sim.Course.Routes[lead.RouteId].At(lead.S).Zone;
        if (z != _zone) { _zone = z; Sound.Ambience(Bed(z), RainIn(z)); }
        Zone(dt / 2.5f); ref var m = ref _s.Mix; float want = 0, flying = 0, left = -1, close = 0;
        foreach (var e in _ears)
        {
            var c = e.C; int near = 0; foreach (var o in sim.Craft) if (o != c && o.Active && System.Numerics.Vector3.DistanceSquared(o.Pos, c.Pos) < 45 * 45) near++;
            float lapPart = sim.Laps > 1 ? (c.Lap - 1f) / (sim.Laps - 1) : c.Quarter / 3f;
            float heat = !sim.Started ? .05f : .14f + .15f * Math.Min(near, 3) + .2f * Math.Clamp(lapPart, 0, 1) + .35f * e.Threat + (c.TurboOn ? .15f : 0) + (c.Place <= 3 ? .1f : 0); want = Math.Max(want, heat);
            if (c.Airborne && c.AirTime > .12f && sim.Water != null && sim.Course.Routes[c.RouteId].At(c.S).Kind == SurfaceKind.Water) flying++;
        }
        m.Intensity = _done ? .3f : Math.Min(want, 1); m.Air = _done ? 0 : flying / _ears.Length;
        foreach (var c in sim.Craft)
        {
            if (!c.Charged) continue; Nearest(c.Pos.G(), out float d); float w = EarOf(c.Index) != null ? 1 : .55f * Fall(d, 30);
            if (w > close + .01f || (MathF.Abs(w - close) <= .01f && c.ChargeLeft < left)) { close = w; left = c.ChargeLeft; }
        }
        m.ChargeLeft = left; m.ChargeNear = close > .06f ? close : 0;
        if (sim.Course.HasStorm && _zone == Place.Works && (_thunder -= dt) <= 0) { _thunder = _rng.RandfRange(7, 17); Shot(Sfx.Thunder, _rng.RandfRange(.4f, .9f), _rng.RandfRange(-.7f, .7f), 0, _rng.RandfRange(.85f, 1.1f)); }
    }
}
