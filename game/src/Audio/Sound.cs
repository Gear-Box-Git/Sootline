using Godot;
namespace Sootline.Game;

/// <summary>
/// Sound that outlives a scene: buses, music, stings, menu sounds, radio voices and ducking. Safe to call from anywhere on
/// the main thread; the first call builds and preloads everything. Volumes follow <see cref="Settings"/> every frame.
/// </summary>
public static class Sound
{
    static SoundNode? _n;
    static SoundNode N { get { Init(); return _n!; } }
    /// <summary>Builds buses and loads every sound. Call it on a loading screen; later calls cost nothing.</summary>
    public static void Init()
    {
        if (_n != null && GodotObject.IsInstanceValid(_n)) return;
        _n = new SoundNode { Name = "Sound" }; _n.Build();
        ((SceneTree)Engine.GetMainLoop()).Root.CallDeferred(Node.MethodName.AddChild, _n);
    }
    /// <summary>move, confirm, back, error, buy, fit, weld, scrap, give, pause.</summary>
    public static void Ui(string name) => N.Ui(name);
    /// <summary>
    /// Loops: menu, yard (the same song, with the radio nearer), stacks1, stacks2, works, sump, haul, duel, results.
    /// Once: victory and defeat (both lead to results), ending_quiet, ending_ash, ending_road. Asking for what already plays does nothing.
    /// </summary>
    public static void PlayMusic(string trackId, float fade = 1.2f) => N.PlayMusic(trackId, fade);
    public static void StopMusic(float fade = 1.5f) => N.StopMusic(fade);
    /// <summary>0 calm to 1 flat out. Brings the layers in one after another.</summary>
    public static void Intensity(float v) => N.Mix.Intensity = v;
    public static void FinalLap(bool on) => N.Mix.Final = on;
    /// <summary>Short piece over the music, tuned to it: duel_sting.</summary>
    public static void Sting(string cue) => N.Sting(cue);
    /// <summary>A rival's three-second signature.</summary>
    public static void RivalSting(string pilotId) => N.Sting("rival_" + pilotId);
    /// <summary>Garbled radio voice, about as long as asked. mood: below 0 hostile, 0 neutral, above 0 friendly. A new line cuts the old one off.</summary>
    public static void Radio(string pilotId, int mood, float seconds) => N.Radio(pilotId, mood, seconds);
    public static void RadioStop() => N.RadioStop();
    /// <summary>City, Storm, Sea, Yard, or null for none.</summary>
    public static void Ambience(Sfx? bed, float rain = 0) => N.Ambience(bed, rain);
    /// <summary>Pushes music (and engines) down for a moment, so a big hit has room.</summary>
    public static void Duck(float db, float seconds) => N.Duck(db, seconds);
    /// <summary>A warning is sounding: everything else steps back for its length. depth 0 to 1.</summary>
    public static void MakeRoom(float seconds, float depth = 1) => N.MakeRoom(seconds, depth);
    internal static SoundNode Live => N;
    internal static void Gone(SoundNode n) { if (_n == n) _n = null; }
}

/// <summary>What the race tells the music. Smoothed in SoundNode.</summary>
public struct MusicMix
{
    public float Intensity; public bool Final, Paused;
    /// <summary>0 on the surface, 1 in the air over the Sump: everything falls away to a thread of wind and one high tone, and slams back on landing.</summary>
    public float Air;
    /// <summary>Long Haul stems by place.</summary>
    public float Stacks, Works, Sump;
    /// <summary>Seconds left on the most urgent live charge, or below 0 for none, and how near it is (1 = a player holds it).</summary>
    public float ChargeLeft, ChargeNear;
}

public partial class SoundNode : Node
{
    public const string Root = "res://assets/audio/";
    public static readonly StringName BusMusic = "Music", BusSfx = "Sfx", BusVoice = "Voice", BusAmb = "Ambience", BusWorld = "World", BusEngine = "Engines", BusAlert = "Alert", BusHum = "Hum";
    /// <summary>Loaded streams by effect and variant.</summary>
    public readonly AudioStream[][] Bank = new AudioStream[SoundBank.Sfx.Length][];
    /// <summary>Engine loops by pilot, then low, mid, high.</summary>
    public readonly Dictionary<string, AudioStream[]> EngineLoops = [];
    public MusicMix Mix = new() { Stacks = 1, ChargeLeft = -1 };
    /// <summary>Pitch factor that tunes D-based stings to the music now playing.</summary>
    public float KeyPitch { get; private set; } = 1;

    readonly Dictionary<string, AudioStream> _cues = [];
    readonly Dictionary<string, AudioStream[]> _voices = [];
    readonly AudioStreamSynchronized[] _tracks = new AudioStreamSynchronized[SoundBank.Tracks.Length];
    sealed class Deck { public AudioStreamPlayer P = null!; public string Id = "", Then = ""; public int Track = -1; public float Gain, Target, Rate = 1; public readonly float[] Stem = new float[8], Sent = new float[8]; }
    readonly Deck[] _decks = [new(), new()]; int _cur;
    readonly AudioStreamPlayer[] _ui = new AudioStreamPlayer[5], _amb = new AudioStreamPlayer[2]; readonly float[] _ambGain = new float[2]; int _uiNext, _ambCur; Sfx? _bed;
    AudioStreamPlayer _sting = null!, _voice = null!, _click = null!, _rain = null!, _air = null!, _humLow = null!, _humHigh = null!;
    float _rainGain, _rainWant, _airGain, _hum, _humDuck, _intensity, _final, _dip, _duckDb, _duckLeft, _voiceLeft, _voiceDuck, _stingLeft, _pause, _roomLeft, _roomWant, _room, _slam; string _voiceNext = ""; int _voiceNextMood; float _voiceNextSecs;
    AudioEffectLowPassFilter _muffle = null!; int _bMaster, _bMusic, _bSfx, _bVoice, _bAmb, _bWorld, _bEngine, _bAlert, _bHum;

    // ------------------------------------------------------------------ set-up
    static int Bus(StringName name, StringName send)
    {
        int i = AudioServer.GetBusIndex(name);
        if (i < 0) { i = AudioServer.BusCount; AudioServer.AddBus(); AudioServer.SetBusName(i, name); }
        AudioServer.SetBusSend(i, send); return i;
    }
    AudioStreamPlayer Player(StringName bus, AudioStream? s = null, int poly = 1) { var p = new AudioStreamPlayer { Bus = bus, Stream = s, MaxPolyphony = poly }; AddChild(p); return p; }
    static AudioStream Load(string file, bool loop)
    {
        var s = GD.Load<AudioStream>(Root + file) ?? throw new FileNotFoundException(file);
        if (loop && s is AudioStreamOggVorbis o) o.Loop = true;
        if (loop && s is AudioStreamWav w) { w.LoopMode = AudioStreamWav.LoopModeEnum.Forward; w.LoopBegin = 0; w.LoopEnd = (int)Math.Round(w.GetLength() * w.MixRate); }
        return s;
    }
    public void Build()
    {
        ProcessMode = ProcessModeEnum.Always; ProcessPriority = 100;
        _bMaster = 0; _bMusic = Bus(BusMusic, "Master"); _bSfx = Bus(BusSfx, "Master"); _bVoice = Bus(BusVoice, "Master"); _bAmb = Bus(BusAmb, "Master"); _bWorld = Bus(BusWorld, BusSfx); _bEngine = Bus(BusEngine, BusWorld); _bAlert = Bus(BusAlert, BusSfx); _bHum = Bus(BusHum, BusMusic);
        if (AudioServer.GetBusEffectCount(_bMaster) == 0) AudioServer.AddBusEffect(_bMaster, new AudioEffectHardLimiter { CeilingDb = -.6f, Release = .12f });
        if (AudioServer.GetBusEffectCount(_bMusic) == 0) AudioServer.AddBusEffect(_bMusic, _muffle = new AudioEffectLowPassFilter { CutoffHz = 700, Resonance = .4f });
        else _muffle = (AudioEffectLowPassFilter)AudioServer.GetBusEffect(_bMusic, 0);
        AudioServer.SetBusEffectEnabled(_bMusic, 0, false);

        for (int i = 0; i < Bank.Length; i++)
        {
            var (file, n, ext, loop, _) = SoundBank.Sfx[i]; Bank[i] = new AudioStream[n];
            for (int v = 0; v < n; v++) Bank[i][v] = Load($"sfx/{file}{(n > 1 ? $"_{v + 1}" : "")}.{ext}", loop);
        }
        foreach (var id in SoundBank.Engines) EngineLoops[id] = [Load($"engine/{id}_low.wav", true), Load($"engine/{id}_mid.wav", true), Load($"engine/{id}_high.wav", true)];
        foreach (var id in SoundBank.Voices)
        {
            var v = _voices[id] = new AudioStream[SoundBank.Moods.Length * SoundBank.VoiceSeconds.Length]; int k = 0;
            foreach (var m in SoundBank.Moods) for (int i = 0; i < SoundBank.VoiceSeconds.Length; i++) v[k++] = Load($"radio/{id}_{m}_{i}.ogg", false);
        }
        foreach (var c in SoundBank.Cues) _cues[c] = Load($"music/{c}.ogg", false);
        for (int t = 0; t < _tracks.Length; t++)
        {
            var (id, stems, _, _, _) = SoundBank.Tracks[t]; var s = _tracks[t] = new AudioStreamSynchronized { StreamCount = stems.Length };
            for (int i = 0; i < stems.Length; i++) { s.SetSyncStream(i, Load($"music/{id}_{stems[i]}.ogg", true)); s.SetSyncStreamVolume(i, -80); }
        }
        foreach (var d in _decks) { d.P = Player(BusMusic); d.P.VolumeDb = -80; }
        for (int i = 0; i < _ui.Length; i++) _ui[i] = Player(BusSfx);
        for (int i = 0; i < 2; i++) _amb[i] = Player(BusAmb);
        _sting = Player(BusMusic); _voice = Player(BusVoice); _click = Player(BusVoice); _rain = Player(BusAmb, One(Sfx.Rain)); _air = Player(BusMusic, Load("music/air.ogg", true)); _humLow = Player(BusHum, Load("music/hum_low.wav", true)); _humHigh = Player(BusHum, Load("music/hum_high.wav", true));
    }
    /// <summary>Lets go of every stream when the game closes, so nothing outlives the engine.</summary>
    public override void _ExitTree()
    {
        foreach (var c in GetChildren()) if (c is AudioStreamPlayer p) { p.Stop(); p.Stream = null; }
        foreach (var b in Bank) foreach (var s in b) s.Dispose();
        foreach (var v in _voices.Values.Concat(EngineLoops.Values)) foreach (var s in v) s.Dispose();
        foreach (var c in _cues.Values) c.Dispose();
        foreach (var t in _tracks) t.Dispose();
        _muffle.Dispose(); Sound.Gone(this);
    }
    AudioStream One(Sfx s) => Bank[(int)s][0];

    // ------------------------------------------------------------------ menu sounds, stings, radio
    readonly Dictionary<string, Sfx> _uiNames = Enum.GetValues<Sfx>().Where(s => s.ToString().StartsWith("Ui") || s == Sfx.Pause).ToDictionary(s => s == Sfx.Pause ? "pause" : s.ToString()[2..].ToLowerInvariant());
    int _moveAlt;
    public void Ui(string name)
    {
        if (!_uiNames.TryGetValue(name, out var id)) { GD.PushWarning("No menu sound " + name); return; }
        if (!IsInsideTree()) return;
        var b = Bank[(int)id]; var p = _ui[_uiNext = (_uiNext + 1) % _ui.Length]; p.Stream = b[b.Length > 1 ? _moveAlt = (_moveAlt + 1) % b.Length : 0]; p.PitchScale = SoundBank.Sfx[(int)id].Tone ? KeyPitch : 1; p.Play();
    }
    public void Sting(string cue)
    {
        if (!_cues.TryGetValue(cue, out var s)) { GD.PushWarning("No sting " + cue); return; }
        if (!IsInsideTree()) { Callable.From(() => Sting(cue)).CallDeferred(); return; }
        _sting.Stream = s; _sting.PitchScale = KeyPitch; _sting.Play(); _stingLeft = (float)s.GetLength() / KeyPitch - .8f;
    }
    public void Radio(string pilot, int mood, float seconds)
    {
        if (!_voices.TryGetValue(pilot, out var v) || !IsInsideTree() || seconds <= 0) return;
        var len = SoundBank.VoiceSeconds; int best = 0; for (int i = 1; i < len.Length; i++) if (Math.Abs(len[i] - seconds) < Math.Abs(len[best] - seconds)) best = i;
        _voice.Stream = v[(mood < 0 ? 0 : mood > 0 ? 2 : 1) * len.Length + best]; _voice.Play(); _voiceLeft = Math.Min(len[best], Math.Max(seconds, .7f));
        // A line longer than the longest clip carries on with a second one.
        _voiceNext = seconds - len[best] > .8f ? pilot : ""; _voiceNextMood = mood; _voiceNextSecs = seconds - len[best];
    }
    public void RadioStop() { if (_voiceLeft <= 0) return; _voiceLeft = 0; _voiceNext = ""; _voice.Stop(); _click.Stream = One(Sfx.SquelchOff); _click.Play(); }
    public void Duck(float db, float seconds) { if (db >= _duckDb || _duckLeft <= 0) _duckDb = db; _duckLeft = Math.Max(_duckLeft, seconds); }
    public void MakeRoom(float seconds, float depth) { _roomLeft = Math.Max(_roomLeft, seconds); _roomWant = Math.Max(_roomWant, depth); }
    public void Ambience(Sfx? bed, float rain)
    {
        _rainWant = rain; if (bed == _bed) return;
        _bed = bed; _ambCur ^= 1; if (bed is { } b) { _amb[_ambCur].Stream = One(b); if (IsInsideTree()) _amb[_ambCur].Play((float)GD.RandRange(0, 8.0)); else _amb[_ambCur].Autoplay = true; }
    }

    // ------------------------------------------------------------------ music
    public string MusicId => _decks[_cur].Id;
    public void PlayMusic(string id, float fade)
    {
        var now = _decks[_cur];
        if (now.Id == id) { now.Target = 1; return; }
        // The yard and the title share one recording, so moving between them only turns the radio up or down.
        if (now.Id is "menu" or "yard" && id is "menu" or "yard") { now.Id = id; now.Target = 1; return; }
        if (now.Then == id && now.P.Playing) return;
        string file = id == "yard" ? "menu" : id; int t = Array.FindIndex(SoundBank.Tracks, x => x.Id == file); bool cue = _cues.ContainsKey(id);
        if (t < 0 && !cue) { GD.PushWarning("No music " + id); return; }
        // A verdict leads to the results. After an ending the radio in the yard comes back on.
        now.Target = 0; now.Rate = 1 / Math.Max(.03f, fade); now.Then = "";
        _cur ^= 1; var d = _decks[_cur]; d.Id = id; d.Track = t; d.Then = id is "victory" or "defeat" ? "results" : id.StartsWith("ending_") ? "yard" : ""; d.Target = 1; d.Rate = 1 / Math.Max(.03f, cue ? .05f : now.P.Playing ? fade : .05f); d.Gain = 0;
        d.P.Stream = cue ? _cues[id] : _tracks[t]; KeyPitch = t >= 0 ? MathF.Pow(2, SoundBank.Tracks[t].Key / 12f) : 1;
        if (t >= 0) { Targets(d); for (int i = 0; i < _want.Length; i++) { d.Stem[i] = _want[i]; d.Sent[i] = -1; } }
        if (IsInsideTree()) d.P.Play(); else d.P.Autoplay = true;
    }
    public void StopMusic(float fade) { var d = _decks[_cur]; d.Target = 0; d.Rate = 1 / Math.Max(.03f, fade); d.Then = ""; d.Id = ""; }

    readonly float[] _want = new float[8];
    /// <summary>Level left while airborne. One of four players in the air costs the others 5 dB, not the song.</summary>
    static float Quiet(float dip, float floor) => floor + (1 - floor) * (1 - dip) * (1 - dip);
    static float Ramp(float a, float b, float x) => Mathf.SmoothStep(a, b, x);
    /// <summary>Works out how loud each stem should be. Equal-length stems, so index order follows SoundBank.</summary>
    void Targets(Deck d)
    {
        Array.Clear(_want); if (d.Track < 0) return;
        float dry = Quiet(_dip, .006f);
        switch (d.Id)
        {
            case "menu": _want[0] = 1; _want[1] = .55f; break;
            case "yard": _want[0] = .34f; _want[1] = 1.7f; break;
            case "results": _want[0] = 1; break;
            case "duel": _want[0] = 1; _want[1] = Math.Max(_final, Ramp(.2f, .6f, _intensity)); break;
            case "haul":
                _want[0] = dry; float busy = .55f + .45f * Ramp(.2f, .7f, Math.Max(_intensity, _final));
                _want[1] = Math.Max(Mix.Stacks, .75f * _final) * busy * dry; _want[2] = Math.Max(Mix.Works, .75f * _final) * busy * dry; _want[3] = Math.Max(Mix.Sump, .75f * _final) * busy * dry; _want[4] = _final * dry; break;
            default:
                _want[0] = dry; _want[1] = Math.Max(_final, Ramp(.12f, .42f, _intensity)) * dry; _want[2] = Math.Max(_final, Ramp(.5f, .85f, _intensity)) * dry; _want[3] = _final * dry; break;
        }
    }

    static float Db(float g) => g <= .0003f ? -80 : Mathf.LinearToDb(g);
    static float Go(float v, float to, float up, float down, float dt) => Mathf.MoveToward(v, to, dt * (to > v ? up : down));
    static void Drone(AudioStreamPlayer p, float gain, float pitch)
    {
        if (gain > .001f) { p.VolumeDb = Db(gain); p.PitchScale = Math.Clamp(pitch, .25f, 4); if (!p.Playing) p.Play(); } else if (p.Playing) p.Stop();
    }

    public override void _Process(double delta)
    {
        float dt = Math.Min((float)delta, .1f);
        // The mix moves quickly up and slowly down, so a lull has to last before the music believes it.
        _intensity = Go(_intensity, Mix.Intensity, .5f, .07f, dt); _final = Go(_final, Mix.Final ? 1 : 0, 1.2f, 1, dt);
        // Down in a tenth of a second, back in one frame. The harder the silence was, the harder the slam.
        if (Mix.Air <= 0 && _dip > .5f) _slam = 1; _slam = Go(_slam, 0, 1, 1.8f, dt); _dip = Go(_dip, Mix.Air, 10, 60, dt);
        if (_roomLeft > 0) _roomLeft -= dt; else _roomWant = 0; _room = Go(_room, _roomWant, 25, 3, dt); _pause = Go(_pause, Mix.Paused ? 1 : 0, 6, 6, dt);

        // Charge: the hum climbs an octave and more as the count runs out, and the band gives way to it.
        bool live = Mix.ChargeLeft >= 0 && Mix.ChargeNear > 0; float u = live ? 1 - Math.Clamp(Mix.ChargeLeft / 9f, 0, 1) : 0;
        _hum = Go(_hum, live && _pause < .5f ? Mix.ChargeNear : 0, 5, 6, dt); _humDuck = Go(_humDuck, live ? Mix.ChargeNear * u : 0, .6f, 1.5f, dt);
        float bend = MathF.Pow(2, 1.25f * u * u + .25f * u);
        Drone(_humLow, _hum * Mathf.DbToLinear(Mathf.Lerp(-19, 1.5f, MathF.Pow(u, .8f))), bend); Drone(_humHigh, _hum * Mathf.DbToLinear(Mathf.Lerp(-38, -1.5f, u)), bend);
        _airGain = Go(_airGain, Mix.Air, 7, 18, dt); Drone(_air, _airGain * .34f * (1 - _pause), KeyPitch * 1.12246f); // recorded over C, two under D

        for (int i = 0; i < 2; i++)
        {
            var d = _decks[i]; d.Gain = Mathf.MoveToward(d.Gain, d.Target, dt * d.Rate);
            if (d.Gain <= 0 && d.Target <= 0) { if (d.P.Playing) d.P.Stop(); if (i != _cur) d.Id = ""; continue; }
            d.P.VolumeDb = Db(d.Gain);
            if (d.Track >= 0)
            {
                Targets(d); var s = _tracks[d.Track]; int n = SoundBank.Tracks[d.Track].Stems.Length; float back = Mix.Air <= 0 && _slam > .9f ? 60 : 0;
                for (int k = 0; k < n; k++)
                {
                    d.Stem[k] = Go(d.Stem[k], _want[k], 1.4f + back, _dip > 0 ? 14 : .7f, dt);
                    if (Math.Abs(d.Stem[k] - d.Sent[k]) > .002f || (d.Stem[k] == _want[k] && d.Sent[k] != _want[k])) { d.Sent[k] = d.Stem[k]; s.SetSyncStreamVolume(k, Db(d.Stem[k])); }
                }
            }
            else if (i == _cur && d.Then != "" && (!d.P.Playing || d.P.GetPlaybackPosition() > d.P.Stream.GetLength() - 2.4)) { string next = d.Then; d.Then = ""; PlayMusic(next, 1.6f); } // comes in under the last chord
        }

        if (_voiceLeft > 0) { _voiceLeft -= dt; if (_voiceLeft <= 0) { if (_voiceNext != "") Radio(_voiceNext, _voiceNextMood, _voiceNextSecs); else if (_voice.Playing && _voice.GetPlaybackPosition() < _voice.Stream.GetLength() - .15) { _voice.Stop(); _click.Stream = One(Sfx.SquelchOff); _click.Play(); } } }
        _voiceDuck = Go(_voiceDuck, _voiceLeft > 0 ? 1 : 0, 9, 2.5f, dt);
        if (_duckLeft > 0) _duckLeft -= dt; else _duckDb = Go(_duckDb, 0, 14, 14, dt);
        if (_stingLeft > 0) _stingLeft -= dt; float sting = _stingLeft > 0 ? 1 : 0; _stingDuck = Go(_stingDuck, sting, 12, 1.5f, dt);

        for (int i = 0; i < 2; i++)
        {
            _ambGain[i] = Go(_ambGain[i], i == _ambCur && _bed != null ? 1 : 0, .6f, .6f, dt); var p = _amb[i]; if (_ambGain[i] > 0) p.VolumeDb = Db(_ambGain[i]); else if (p.Playing) p.Stop();
        }
        _rainGain = Go(_rainGain, _rainWant, .5f, .5f, dt); Drone(_rain, _rainGain, 1);

        // Buses. Music gives way to the radio, to big hits and to stings; the deck itself is dipped, so stings stay loud.
        Set(_bMaster, Db(Settings.Master)); Set(_bSfx, Db(Settings.Sfx)); Set(_bVoice, Db(Settings.Voice) + 1);
        Set(_bAmb, Db(Settings.Sfx) - 3 * _voiceDuck - 6 * _pause + Db(Quiet(_dip, .12f)) - 4 * _room); Set(_bMusic, Db(Settings.Music) - 4.5f * _voiceDuck - 4 * _pause);
        float deck = -1 - _duckDb - 9 * _stingDuck - 15 * _humDuck - 5 * _room + 2.5f * _slam; foreach (var d in _decks) if (d.Gain > 0) d.P.VolumeDb = Math.Max(-80, Db(d.Gain) + deck);
        Set(_bWorld, -1.5f + Db(Quiet(_dip, .05f)) - 7 * _room + (_pause > 0 ? Db(1 - _pause) : 0)); Set(_bEngine, -_duckDb * .7f - 4 * _voiceDuck - 1.5f * _room + 1.5f * _slam); Set(_bHum, -5 * _room);
        if (_pause > 0 != _muffled) AudioServer.SetBusEffectEnabled(_bMusic, 0, _muffled = _pause > 0);
        if (_muffled) _muffle.CutoffHz = Mathf.Lerp(9000, 700, _pause);
    }
    float _stingDuck; bool _muffled; readonly float[] _busDb = [99, 99, 99, 99, 99, 99, 99, 99, 99, 99, 99, 99];
    void Set(int bus, float db) { if (Math.Abs(_busDb[bus] - db) > .01f) AudioServer.SetBusVolumeDb(bus, _busDb[bus] = db); }
}
