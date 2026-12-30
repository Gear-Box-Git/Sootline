using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>Entry point. Developer switches jump straight into a race; otherwise the front end opens.</summary>
public partial class Main : Node
{
    LaunchArgs _args = null!; RaceView? _race;
    public override void _Ready()
    {
        CrashLog.Watch(); _args = new LaunchArgs(OS.GetCmdlineUserArgs()); if (!LaunchArgs.Allowed && OS.GetCmdlineUserArgs().Length > 0) GD.Print("Developer switches are ignored in this build."); GetTree().AutoAcceptQuit = false;
        // Staged runs keep a fixed picture and leave the player's files alone. --live lets them measure and adapt like real play.
        SettingsFile.ReadOnly = true; WorldEnv.MayAdapt = _args.Has("live");
        if (_args.Has("licences")) { try { Licences.Write(_args.Get("licences", "")); GetTree().Quit(); } catch (Exception e) { GD.PushError(e.ToString()); GetTree().Quit(1); } return; }
        if (ClipStage.Wants(_args)) { AddChild(new ClipStage(_args)); return; }
        if (WorldBench.Wants(_args)) { AddChild(new WorldBench(_args)); return; }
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
    /// <summary>The window's own close button goes the same way as Quit.</summary>
    public override void _Notification(int what) { if (what == NotificationWMCloseRequest) Leaving.Go(GetTree()); }
    /// <summary>Switches that need a race on screen and nothing else.</summary>
    static readonly string[] Developer = ["race", "shot", "fxdemo", "huddemo", "auto", "players", "stats"];
    void Menus()
    {
        // Tests start from known settings and touch nobody's files. --real plays them on the player's own files; tools/walk.sh gives each run a folder of its own.
        bool walk = _args.Has("walk"), real = !_args.Has("screen") && (!walk || _args.Has("real")); string folder = !real ? walk ? "user://walk-" + _args.Word("slot", "temp") : "user://shots" : "user://saves", screen = _args.Get("screen", "");
        SettingsFile.ReadOnly = !real; WorldEnv.MayAdapt |= real; string? note = real ? SettingsFile.Load() : null; if (!real) { Settings.Fullscreen = false; Settings.TextScale = _args.Num("textscale", 1); Settings.Difficulty = (int)_args.Num("level", 1); } if (_args.Has("quality")) Settings.Quality = (int)_args.Num("quality", 2);
        SettingsFile.Apply(GetWindow(), real); GetWindow().MinSize = new(960, 540); if (walk && !real) { string d = ProjectSettings.GlobalizePath(folder); if (Directory.Exists(d)) Directory.Delete(d, true); }
        bool twice = real && !OnlyOne(); SettingsFile.ReadOnly |= twice; var f = new Front { Name = "Front", SaveFolder = folder }; AddChild(f); f.Note(note); if (real) { if (PlayerInput.Trouble is { } t) { f.Note(t); if (!twice) PlayerInput.Save(); } f.Note(Simple()); }
        void First() { if (twice) { f.Host.Ask("Sootline is already running", "Two at once would write over each other's saves. Look for the other window.", ("Close this one", () => Leaving.Go(GetTree()))); return; } if (screen.Contains(',')) Album(f, screen.Split(',')); else if (screen != "") { ScreenDemo.Open(f, screen, _args); if (_args.Has("shot")) Picture(); } else if (SettingsFile.FirstRunDone) f.TellNotes(f.Title); else { f.ShowYard(YardShot.Title); f.TellNotes(() => f.Host.Reset(new FirstRunScreen(f.Title))); } }
        f.Host.Reset(new BootScreen(f, First)); if (screen == "boot") Picture(); if (walk) Walker(f);
    }
    /// <summary>Godot goes from Direct3D 12 to Vulkan, and from there to OpenGL, which draws this game darker and without some effects. The player is told once. With no OpenGL either, Godot says so itself and closes.</summary>
    static string? Simple()
    {
        if (DisplayServer.GetName() == "headless" || RenderingServer.GetCurrentRenderingMethod() != "gl_compatibility") return null;
        GD.PushWarning("Neither Direct3D 12 nor Vulkan works here. Drawing the simple picture with OpenGL."); if (SettingsFile.ToldSimple) return null; SettingsFile.ToldSimple = true;
        return "Neither Direct3D 12 nor Vulkan works on this computer, so the game draws a simpler and darker picture. A newer driver from the maker of your graphics card usually helps. You can play on as it is.";
    }
    /// <summary>Held open for as long as the game runs. The system lets go of it, also after a crash. A copy that is just closing gets a moment.</summary>
    static FileStream? _only;
    static bool OnlyOne() { string p = ProjectSettings.GlobalizePath("user://running.lock"); for (int i = 0; ; i++) try { _only = new FileStream(p, FileMode.OpenOrCreate, System.IO.FileAccess.ReadWrite, FileShare.None); return true; } catch (IOException) when (File.Exists(p)) { if (i == 10) return false; Thread.Sleep(150); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return true; } }
    async void Walker(Front f) { var w = new Walk(f, _args); AddChild(w); int r = await w.Go(); Leaving.Go(GetTree(), r); }
    /// <summary>Saves the page after it has settled.</summary>
    async void Picture() { await Snap(_args.Get("shot", "shot.png")); Leaving.Go(GetTree()); }
    async Task Snap(string file)
    {
        double at = _args.Num("at", 2.2f), t = 0; while (t < at) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); t += Math.Min(GetProcessDeltaTime(), .1); } await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(file);
    }
    /// <summary>Several pages in one go: --screen hub,map --shot out.png writes out_hub.png and out_map.png.</summary>
    async void Album(Front f, string[] names) { foreach (var n in names) { ScreenDemo.Open(f, n, _args); await Snap(_args.Get("shot", "shot.png").Replace(".png", $"_{n}.png")); if (n == "cover") f.Cover.Lift(); } Leaving.Go(GetTree()); }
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
