using System.Diagnostics;
using System.Reflection;
using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>
/// Developer scene: records what the game really mixes. tools/audio/ingame.sh runs it without a display or a sound card.
/// --place Stacks|Works|Sump|Haul, --players 1-4, --calm (no weapons used), --seconds 60, --out file.wav, --menu for the front-end sounds, or --loop id for one track alone.
/// With --mode or --screen it opens the real game with those switches and records that, up to --seconds. --brawl makes every driver fight. Every recording also writes one file per bus and a table of levels, which tools/audio/listen.py reads.
/// </summary>
public partial class SoundCheck : Node
{
    /// <summary>Drives the line and mashes weapons, so one short race makes nearly every event.</summary>
    sealed class Brawler(int seed) : IPilot
    {
        readonly CruisePilot _d = new(); Rng _r = new((ulong)seed * 977 + 5); float _shield, _slam;
        public CraftInput Think(RaceSim sim, Core.Craft me)
        {
            var i = _d.Think(sim, me); const float dt = Tuning.Dt; _shield -= dt; _slam -= dt;
            i.Fire = _r.Next() < .04f; if (_shield <= 0 && _r.Next() < .008f) _shield = .5f; i.Shield = _shield > 0; if (_slam <= 0 && _r.Next() < .004f) { i.Slam = true; _slam = 4; }
            foreach (var r in sim.Rockets) if (r.Target == me.Index && r.TimeToTarget < .12f && me.Index % 2 == 0) i.Shield = true; // half the field tries for a perfect reflect
            i.Turbo |= _r.Next() < .01f; return i;
        }
    }
    static Course Make(Place p)
    {
        var b = new CourseBuilder("check" + (int)p, "Sound check", p, "", p != Place.Haul);
        if (p != Place.Haul) { for (int i = 0; i < 12; i++) { float a = i * MathF.Tau / 12; b.Node3(MathF.Cos(a) * 520, 10, MathF.Sin(a) * 380, 13); } }
        else { for (int i = 0; i < 16; i++) b.Node3(MathF.Sin(i * .8f) * 120, 10, -i * 320, 13); b.Zone(0, 1500, Place.Stacks).Zone(1500, 3000, Place.Works).Zone(3000, 4800, Place.Sump).Surface(3000, 4800, SurfaceKind.Water); }
        for (int s = 200; s < 2700; s += 260) b.PadRow(s, 6, PadKind.Slug, PadKind.Turbo, PadKind.Hound);
        if (p is Place.Works or Place.Haul) b.Storm();
        if (p is Place.Sump or Place.Haul) { b.WithWater(new WaterSpec { BaseY = 8, Size = 4096, Swell = 4.5f }); for (int s = 300; s < 2600; s += 420) b.Gate(s, s % 840 == 300 ? 0 : 9, 6); }
        return b.Laps(2).Build();
    }
    SoundTap _tap = null!; RaceView? _race; readonly int[] _seen = new int[Enum.GetValues<Ev>().Length]; float _t, _tick; float _len; double _slow; bool _done, _real, _brawl;
    readonly Queue<(float at, Action go)> _script = [];

    public override void _Ready()
    {
        var a = new LaunchArgs(OS.GetCmdlineUserArgs()); _len = a.Num("seconds", 60);
        var sw = Stopwatch.StartNew(); Sound.Init(); GD.Print($"preload {sw.ElapsedMilliseconds} ms");
        // On the root, so it outlives the scene the game tears down when it leaves.
        _tap = new SoundTap(Path.GetFullPath(a.Get("out", "/tmp/sound.wav"))); GetTree().Root.CallDeferred(Node.MethodName.AddChild, _tap); _brawl = a.Has("brawl");
        if (a.Has("mode") || a.Has("screen")) { _real = true; AddChild(GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate()); return; }
        if (a.Has("loop")) Sound.PlayMusic(a.Get("loop", "results")); else if (a.Has("menu")) Menu(); else Race(Enum.Parse<Place>(a.Get("place", "Stacks"), true), (int)a.Num("players", 1), a.Has("calm"));
    }
    static void Fight(RaceView v) { var pilots = (IPilot[])typeof(RaceView).GetField("_pilots", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(v)!; for (int i = 0; i < pilots.Length; i++) pilots[i] = new Brawler(i + 1); }
    void Race(Place p, int players, bool calm)
    {
        string[] ids = ["seven", "vex", "doc", "hob", "silas", "latch", "quill", "nan"];
        _race = new RaceView(new RaceConfig { Course = Make(p), Entrants = [.. ids.Select((d, i) => new Entrant { PilotId = d, Player = i < players ? i : -1 })] }, true);
        if (!calm) Fight(_race);
        AddChild(_race); _script.Enqueue((14, () => AudioDirector.Radio("vex", -1, 2.4f))); _script.Enqueue((22, () => AudioDirector.Radio("hob", 1, 1.6f))); _script.Enqueue((30, () => { _race.Paused = true; })); _script.Enqueue((32, () => { _race.Paused = false; }));
    }
    void Menu()
    {
        float t = .1f; void Then(float wait, string what, Action go) { _script.Enqueue((t, () => { GD.Print($"{_t:0.0} {what}"); go(); })); t += wait; }
        Then(7, "menu", () => Sound.PlayMusic("menu"));
        foreach (var u in new[] { "move", "move", "confirm", "back", "error", "buy", "fit", "weld", "scrap", "give", "pause" }) Then(1.3f, "ui " + u, () => Sound.Ui(u));
        Then(6, "yard", () => { Sound.PlayMusic("yard"); Sound.Ambience(Sfx.AmbYard, .4f); });
        foreach (var v in SoundBank.Voices) Then(2.2f, "radio " + v, () => Sound.Radio(v, 0, 1.6f));
        Then(7, "duel", () => { Sound.Ambience(null); Sound.PlayMusic("duel"); Sound.Sting("duel_sting"); });
        foreach (var r in SoundBank.Engines) if (r != "seven") Then(5, "rival " + r, () => Sound.RivalSting(r));
        Then(23, "victory", () => Sound.PlayMusic("victory")); Then(1, "end", () => { if (_live != "results") GD.PushError("victory should lead to results, not " + _live); }); _len = t;
    }
    string _live => Sound.Live.MusicId;
    public override void _Process(double delta)
    {
        if (_done) return; _t += (float)delta; _slow = Math.Max(_slow, _t > 2 ? delta : 0);
        while (_script.Count > 0 && _script.Peek().at <= _t) _script.Dequeue().go();
        if (_real && _race == null && SoundTap.Find(GetTree().Root) is { } live) { _race = live; if (_brawl) Fight(live); }
        if (_race != null && IsInstanceValid(_race) && _race.Sim.Time != _tick) { _tick = _race.Sim.Time; foreach (var e in _race.Sim.Events) _seen[(int)e.Kind]++; }
        if (_t < _len) return;
        _done = true; _tap.Save(); if (_race != null) GD.Print("events ", string.Join(" ", Enum.GetValues<Ev>().Select(e => $"{e}={_seen[(int)e]}")));
        GD.Print($"worst frame {_slow * 1000:0} ms"); Leaving.Go(GetTree());
    }
}

/// <summary>
/// Records the master and every bus at once, with a table of bus levels and race state once per frame. Godot hands over a bus before its own volume,
/// so listen.py applies the levels from the table to get what each bus put into the mix. Sound goes straight to disk: a long race would fill the memory.
/// </summary>
public partial class SoundTap(string file) : Node
{
    sealed record Line(string Name, int Bus, AudioEffectCapture In, FileStream Out) { public long Lost; }
    readonly List<Line> _in = []; StreamWriter _log = null!; bool _saved; RaceView? _race; ulong _look; byte[] _buf = new byte[65536]; static readonly byte[] None = new byte[4];
    internal static RaceView? Find(Node at) { if (at is RaceView v) return v; if (at is SubViewport or Control) return null; foreach (var c in at.GetChildren()) if (Find(c) is { } r) return r; return null; }
    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; ProcessPriority = 1000; TreeExiting += Save; Engine.MaxFps = 60; string stem = Path.ChangeExtension(file, null); AudioServer.Lock();
        for (int i = 0; i < AudioServer.BusCount; i++)
        {
            var c = new AudioEffectCapture { BufferLength = 2 }; AudioServer.AddBusEffect(i, c); string name = AudioServer.GetBusName(i); var o = File.Create(i == 0 ? file : $"{stem}_{name}.wav"); o.Write(new byte[44]); _in.Add(new(name, i, c, o));
        }
        foreach (var l in _in) l.In.ClearBuffer(); AudioServer.Unlock(); _log = new StreamWriter(stem + ".csv");
        _log.WriteLine("t," + string.Join(",", _in.Select(r => r.Name)) + ",music,intensity,air,left,near,final,clock,lap,airborne,charged,rocket,threat,speed,zone,events");
    }
    void Drain()
    {
        foreach (var l in _in)
        {
            int n = l.In.GetFramesAvailable(); if (n <= 0) continue; var v = l.In.GetBuffer(n); if (_buf.Length < n * 4) _buf = new byte[n * 4]; int k = 0;
            foreach (var s in v) for (int c = 0; c < 2; c++) { short q = (short)Math.Clamp((c == 0 ? s.X : s.Y) * 32767, -32768, 32767); _buf[k++] = (byte)q; _buf[k++] = (byte)(q >> 8); }
            l.Out.Write(_buf, 0, k);
            // A long hitch fills the buffer and each bus loses a different piece. Silence takes its place, so the files stay in step.
            for (long lost = l.In.GetDiscardedFrames(); l.Lost < lost; l.Lost++) l.Out.Write(None);
        }
    }
    public override void _Process(double delta)
    {
        if (_saved) return; Drain(); if (_race != null && !IsInstanceValid(_race)) _race = null; if (_race == null && _look++ % 30 == 0) _race = Find(GetTree().Root);
        var m = Sound.Live.Mix; string race = "0,0,0,0,99,0,0,,";
        if (_race?.Panes is { Length: > 0 } panes)
        {
            var s = _race.Sim; var c = panes[0].Craft; float near = 99; foreach (var r in s.Rockets) if (r.Target == c.Index && r.Owner != c.Index) near = Math.Min(near, r.TimeToTarget);
            race = FormattableString.Invariant($"{s.Clock:0.000},{c.Lap},{(c.Airborne ? c.AirTime : 0):0.00},{(c.Charged ? 1 : 0)},{near:0.00},{s.Rockets.Count},{c.Speed:0},{s.Course.Routes[c.RouteId].At(c.S).Zone},{string.Join(" ", s.Events.Where(e => e.A == c.Index || e.B == c.Index || e.A < 0).Select(e => e.Kind))}");
        }
        // Time is counted in recorded sound, so the table never drifts from the files.
        double at = (_in[0].Out.Length - 44) / 4.0 / AudioServer.GetMixRate();
        _log.WriteLine(FormattableString.Invariant($"{at:0.0000},{string.Join(",", _in.Select(r => AudioServer.GetBusVolumeDb(r.Bus).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)))},{Sound.Live.MusicId},{m.Intensity:0.00},{m.Air:0.0},{m.ChargeLeft:0.0},{m.ChargeNear:0.00},{(m.Final ? 1 : 0)},") + race);
    }
    internal void Save()
    {
        if (_saved) return; _saved = true; Drain(); _log.Dispose(); int rate = (int)AudioServer.GetMixRate();
        foreach (var l in _in)
        {
            int n = (int)l.Out.Length - 44; l.Out.Position = 0; using var w = new BinaryWriter(l.Out);
            w.Write("RIFF"u8); w.Write(n + 36); w.Write("WAVEfmt "u8); w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(rate); w.Write(rate * 4); w.Write((short)4); w.Write((short)16); w.Write("data"u8); w.Write(n); l.In.Dispose();
        }
        GD.Print($"recorded {file}");
    }
}
