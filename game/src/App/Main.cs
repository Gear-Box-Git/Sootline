using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>Entry point. Developer switches jump straight into a race; otherwise the front end opens.</summary>
public partial class Main : Node
{
    LaunchArgs _args = null!; RaceView? _race;
    public override void _Ready()
    {
        _args = new LaunchArgs(OS.GetCmdlineUserArgs());
        if (RaceStage.Wants(_args)) { AddChild(new RaceStage(_args)); return; }
        if (_args.Has("screen") || _args.Has("walk") || !Developer.Any(_args.Has)) { Menus(); return; }
        int players = (int)_args.Num("players", 1);
        string[] pilots = ["seven", "vex", "doc", "hob", "silas", "latch", "quill", "nan"];
        string demo = _args.Get("fxdemo", "");
        var cfg = new RaceConfig
        {
            Course = demo != "" && !_args.Has("race") ? FxDemo.CourseFor(demo) : CourseLibrary.Get(_args.Get("race", "stacks1")), Class = Enum.Parse<SpeedClass>(_args.Get("class", "Rated"), true),
            Entrants = [.. pilots.Select((p, i) => new Entrant { PilotId = p, Player = i < players ? i : -1 })],
        };
        _race = new RaceView(cfg, _args.Has("auto") || _args.Has("shot"));
        AddChild(_race);
        if (demo != "") { _race.Demo = new FxDemo(demo, _args); _race.Demo.Dress(_race); }
        if (_args.Has("shot")) Shoot();
    }
    /// <summary>Switches that need a race on screen and nothing else.</summary>
    static readonly string[] Developer = ["race", "shot", "fxdemo", "huddemo", "auto", "players", "stats"];
    void Menus()
    {
        bool test = _args.Has("screen") || _args.Has("walk"); SettingsFile.ReadOnly = test; string? note = test ? null : SettingsFile.Load(); if (test) { Settings.Fullscreen = false; Settings.TextScale = _args.Num("textscale", 1); } if (_args.Has("quality")) Settings.Quality = (int)_args.Num("quality", 2);
        SettingsFile.Apply(GetWindow(), !test); GetWindow().MinSize = new(960, 540); var f = new Front { Name = "Front", SaveFolder = _args.Has("walk") ? "user://walk" : test ? "user://shots" : "user://saves" }; if (_args.Has("walk")) { string d = ProjectSettings.GlobalizePath("user://walk"); if (Directory.Exists(d)) Directory.Delete(d, true); }
        AddChild(f); f.Note(note); string screen = _args.Get("screen", "");
        void First() { if (screen != "") { ScreenDemo.Open(f, screen, _args); if (_args.Has("shot")) Picture(); } else if (SettingsFile.FirstRunDone) f.TellNotes(f.Title); else { f.ShowYard(YardShot.Title); f.TellNotes(() => f.Host.Reset(new FirstRunScreen(f.Title))); } }
        f.Host.Reset(new BootScreen(f, First)); if (screen == "boot") Picture(); if (_args.Has("walk")) Walker(f);
    }
    async void Walker(Front f) { var w = new Walk(f, _args); AddChild(w); int r = await w.Go(); GetTree().Quit(r); }
    /// <summary>Saves the page after it has settled.</summary>
    async void Picture()
    {
        double at = _args.Num("at", 2.2f), t = 0; while (t < at) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); t += Math.Min(GetProcessDeltaTime(), .1); } await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(_args.Get("shot", "shot.png")); GetTree().Quit();
    }
    /// <summary>Fast-forwards the simulation, renders a few frames, saves one picture and quits.</summary>
    async void Shoot()
    {
        // --frames n --every s saves a strip of pictures from one run: out_0.png, out_1.png ...
        // --at 14,30,52 does the same for chosen race times.
        float[] times = [.. _args.Get("at", "10").Split(',').Select(t => float.Parse(t, System.Globalization.CultureInfo.InvariantCulture))]; float at = times[0];
        int frames = times.Length > 1 ? times.Length : (int)_args.Num("frames", 1); string path = _args.Get("shot", "shot.png");
        _race!.Manual = true; _race.FastForward(Mathf.Max(0, at - 1.5f)); _race.Advance(Mathf.Min(at, 1.5f));
        for (int n = 0; n < frames; n++)
        {
            if (n > 0) { float gap = times.Length > 1 ? times[n] - times[n - 1] : _args.Num("every", .1f); if (gap > 3) { _race.FastForward(gap - 1.5f); gap = 1.5f; } _race.Advance(gap); }
            for (int i = 0; i < (n == 0 ? 8 : 3); i++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            // Labels keep clear of what the last frame drew, so a still needs one more.
            _race.Refresh(); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng(frames == 1 ? path : path.Replace(".png", $"_{n}.png"));
            if (_args.Has("fxstats")) GD.PrintErr($"WARNING fx {n}: {_race.Fx.Stats} | draws {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)}");
        }
        GetTree().Quit();
    }
}
