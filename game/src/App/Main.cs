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
        int players = (int)_args.Num("players", 1);
        string[] pilots = ["seven", "vex", "doc", "hob", "silas", "latch", "quill", "nan"];
        var cfg = new RaceConfig
        {
            Course = CourseLibrary.Get(_args.Get("race", "stacks1")), Class = Enum.Parse<SpeedClass>(_args.Get("class", "Rated"), true),
            Entrants = [.. pilots.Select((p, i) => new Entrant { PilotId = p, Player = i < players ? i : -1 })],
        };
        _race = new RaceView(cfg, _args.Has("auto") || _args.Has("shot"));
        AddChild(_race);
        if (_args.Has("shot")) Shoot();
    }
    /// <summary>Fast-forwards the simulation, renders a few frames, saves one picture and quits.</summary>
    async void Shoot()
    {
        _race!.FastForward(_args.Num("at", 10));
        for (int i = 0; i < 12; i++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng(_args.Get("shot", "shot.png"));
        GetTree().Quit();
    }
}
