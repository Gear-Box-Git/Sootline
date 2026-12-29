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
            GetViewport().GetTexture().GetImage().SavePng(frames == 1 ? path : path.Replace(".png", $"_{n}.png"));
            if (_args.Has("fxstats")) GD.PrintErr($"WARNING fx {n}: {_race.Fx.Stats} | draws {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)}");
        }
        GetTree().Quit();
    }
}
