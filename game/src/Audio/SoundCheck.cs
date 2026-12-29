using System.Diagnostics;
using System.Reflection;
using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>
/// Developer scene: records what the game really mixes. tools/audio/ingame.sh runs it without a display or a sound card.
/// --place Stacks|Works|Sump|Haul, --players 1-4, --calm (no weapons used), --seconds 60, --out file.wav, --menu for the front-end sounds, or --loop id for one track alone.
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
    AudioEffectRecord _rec = null!; RaceView? _race; readonly int[] _seen = new int[Enum.GetValues<Ev>().Length]; float _t, _tick; string _out = ""; float _len; double _slow; bool _done; readonly List<string> _log = [];
    readonly Queue<(float at, Action go)> _script = [];

    public override void _Ready()
    {
        var a = new LaunchArgs(OS.GetCmdlineUserArgs()); _len = a.Num("seconds", 60); _out = Path.GetFullPath(a.Get("out", "/tmp/sound.wav"));
        var sw = Stopwatch.StartNew(); Sound.Init(); GD.Print($"preload {sw.ElapsedMilliseconds} ms");
        AudioServer.AddBusEffect(0, _rec = new AudioEffectRecord { Format = AudioStreamWav.FormatEnum.Format16Bits });
        if (a.Has("loop")) Sound.PlayMusic(a.Get("loop", "results")); else if (a.Has("menu")) Menu(); else Race(Enum.Parse<Place>(a.Get("place", "Stacks"), true), (int)a.Num("players", 1), a.Has("calm"));
        _rec.SetRecordingActive(true);
    }
    void Race(Place p, int players, bool calm)
    {
        string[] ids = ["seven", "vex", "doc", "hob", "silas", "latch", "quill", "nan"];
        _race = new RaceView(new RaceConfig { Course = Make(p), Entrants = [.. ids.Select((d, i) => new Entrant { PilotId = d, Player = i < players ? i : -1 })] }, true);
        var pilots = (IPilot[])typeof(RaceView).GetField("_pilots", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(_race)!; if (!calm) for (int i = 0; i < pilots.Length; i++) pilots[i] = new Brawler(i + 1);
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
        if (_race != null) { if (_race.Sim.Time != _tick) { _tick = _race.Sim.Time; foreach (var e in _race.Sim.Events) _seen[(int)e.Kind]++; } var m = Sound.Live.Mix; _log.Add(FormattableString.Invariant($"{_t:0.00},{m.Intensity:0.00},{m.Air:0.0},{m.ChargeLeft:0.0},{m.ChargeNear:0.00},{(m.Final ? 1 : 0)},{Sound.Live.MusicId}")); }
        if (_t < _len) return;
        _done = true; _rec.SetRecordingActive(false); _rec.GetRecording().SaveToWav(_out); File.WriteAllLines(Path.ChangeExtension(_out, ".csv"), _log);
        if (_race != null) GD.Print("events ", string.Join(" ", Enum.GetValues<Ev>().Select(e => $"{e}={_seen[(int)e]}")));
        GD.Print($"worst frame {_slow * 1000:0} ms, recorded {_out}"); GetTree().Quit();
    }
}
