using System.Diagnostics;
using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>
/// Developer switches for hosted races. The computer drives.
/// --mode race|duel|elimination|teams|timeattack|practice|party|partyduel|season N|seasonduel, --robbed id,id and --scars for a season, with --race, --class, --players, --laps, --seed.
/// --shot file.png with --at seconds, --frames, --every. Also --intro s (fly-by at s), --pause (menu open), --again (restart first), --fastghost (a ghost one class up, to see it from behind).
/// --soak N runs N races to the end and prints what each leaves behind. --rush K runs K ticks per frame, --restarts K restarts each race K times.
/// --drive leaves player craft to the keyboard or, untouched, on the grid. --poke presses real keys through skip, pause, lost pad, restart and quit, and says what failed.
/// </summary>
public partial class RaceStage(LaunchArgs args) : Node
{
    public static bool Wants(LaunchArgs a) => a.Has("mode") || a.Has("soak") || a.Has("poke") || a.Has("flash");
    sealed record Setup(RaceRequest Request, Func<RaceOutcome, string> Settle);
    RaceHost _host = null!; RaceOutcome? _out; readonly Stopwatch _frame = new(); double _worst; int _slow, _count; bool _timing;

    public override void _Ready() { if (args.Has("flash")) Flashes(); else if (args.Has("shot")) Shoot(); else if (args.Has("poke")) Poke(); else Soak(); }
    static void Say(string s) => GD.Print("STATS " + s);
    RaceHost Open(Setup s, bool manual)
    {
        args.Comfort(); _out = null; _host = new RaceHost(s.Request) { Auto = !args.Has("drive") && !args.Has("poke"), Manual = manual, Rush = manual ? 0 : (int)args.Num("rush", 0) };
        _host.Built += () => _host.View.Ticked += s => { foreach (var e in s.Events) if (e.Kind == Ev.Arrived) Say($"{s.Craft[e.A].PilotId} arrived at {s.Clock:0.0} s, place {s.Craft[e.A].Place}, {s.Craft[e.A].Progress - s.Craft[e.B].Progress:0} m ahead"); };
        _host.Done += o => { _out = o; if (o.Exit == RaceExit.Failed) { GetTree().Quit(1); return; } try { Say(s.Settle(o)); } catch (Exception e) { GD.PushError(e.ToString()); GetTree().Quit(1); } _ended?.TrySetResult(); }; AddChild(_host); return _host;
    }

    // ---------------------------------------------------------------- what to run
    static readonly string[] Party = ["seven", "vex", "doc", "hob"];
    Setup Make(int run)
    {
        string[] words = args.Get("mode", "race").Split(' '); string mode = words[0]; ulong seed = (ulong)args.Num("seed", 7) + (ulong)run; int players = (int)args.Num("players", 1), laps = (int)args.Num("laps", 0);
        var course = CourseLibrary.Get(args.Get("race", "stacks1")); var cls = Enum.Parse<SpeedClass>(args.Get("class", "Rated"), true); bool intro = !args.Has("nointro");
        Setup Plain(RaceConfig cfg, Ghost[]? ghosts = null, bool record = false) => new(new() { Config = cfg, Ghosts = ghosts ?? [], Record = record, Intro = intro }, o => Rows(o) + (record ? $", ghost {(o.Ghost is { } g ? $"{g.Count} samples {g.Time:0.00} s" : "none")}" : ""));
        switch (mode)
        {
            case "race": return Plain(Modes.Quick(course, cls, RaceMode.Race, Party[..players], seed, 8, laps));
            case "elimination": return Plain(Modes.Quick(course, cls, RaceMode.Elimination, Party[..players], seed, 8, laps));
            case "teams": return Plain(Modes.Quick(course, cls, RaceMode.Teams, Party[..players], seed, 8, laps));
            case "duel": return Plain(Modes.Duel(course, cls, "seven", "vex", players > 1, seed));
            case "practice": return Plain(Modes.Practice(course, cls, new CraftStats()));
            case "timeattack": { var cfg = Modes.TimeTrial(course, cls); return Plain(cfg, [Record(args.Has("fastghost") ? Modes.TimeTrial(course, cls + 1) : cfg)], true); }
            case "party": case "partyduel": return Night(mode == "partyduel", course, cls, Math.Clamp(players < 2 ? 4 : players, 2, 4), seed, laps, intro);
            case "season": case "seasonduel": return Season(words.Length > 1 ? int.Parse(words[1]) : 3, mode == "seasonduel", seed, intro);
            default: throw new ArgumentException("Unknown mode " + mode);
        }
    }
    static string Rows(RaceOutcome o) => $"done {o.Exit} at {o.Sim.Clock:0.0} s: " + (o.Rows == null ? "no rows" : string.Join(" ", o.Rows.Select(r => $"{r.Place}.{r.PilotId}{(r.Finished ? "" : "(out)")}")));
    /// <summary>late keeps everyone's hands off for that many seconds, so a staged ghost is not the same run as the one on screen.</summary>
    static ResultRow[] RunCore(RaceConfig cfg, Action<RaceSim> each, float late = 0)
    {
        var sim = new RaceSim(cfg); var p = Rivals.Field(sim, Difficulty.Normal); var inp = new CraftInput[p.Length];
        for (int t = 0; t < 60 * 900 && !sim.Over; t++) { for (int i = 0; i < p.Length; i++) inp[i] = sim.Clock < late ? default : p[i].Think(sim, sim.Craft[i]); sim.Tick(inp); each(sim); }
        return sim.Results();
    }
    static Ghost Record(RaceConfig cfg) { var rec = new GhostRecorder(0); Ghost? g = null; RunCore(cfg, s => { rec.Tick(s); if (s.Over) g ??= rec.Finish(s); }, .7f); return g ?? throw new InvalidOperationException("The ghost run did not finish."); }

    Setup Night(bool duel, Course course, SpeedClass cls, int players, ulong seed, int laps, bool intro)
    {
        var night = PartySession.Guests(Party[..players], seed); night.Book.Set("p2", "p1", 2); night.Book.Set("p1", "vex", 1);
        if (duel)
        {
            night.Book.Set("p2", "p1", 3); var first = night.BuildRace(course, cls, laps: 1); var rows = RunCore(first, s => night.Live!.Consume(s));
            if (night.FinishRace(rows) is not { } d) throw new InvalidOperationException("No duel came of it.");
            int n = 0; foreach (var s in night.Seats) if (night.CanBet(s.Id)) night.Bet(s.Id, n++ == 0 ? d.Owed : d.Debtor);
            return new(new() { Config = night.BuildDuel(course, cls), Party = night, PartyDuel = true, Intro = intro }, o =>
            { if (o.Exit != RaceExit.Finished) return Rows(o); int w = PartySession.DuelWinner(o.Sim); string? id = w < 0 ? null : w == 0 ? d.Owed : d.Debtor; var part = night.FinishDuel(id); return $"{Rows(o)}, winner {id ?? "nobody"} takes {part?.Id ?? "nothing"}"; });
        }
        return new(new() { Config = night.BuildRace(course, cls, args.Has("knockout") ? RaceMode.Elimination : RaceMode.Race, laps), Party = night, Intro = intro }, o => Rows(o) + (o.Rows == null ? "" : $", duel next: {night.FinishRace(o.Rows)?.ToString() ?? "none"}"));
    }
    Setup Season(int number, bool duel, ulong seed, bool intro)
    {
        var c = new Campaign(new ProfileSave()); var g = c.Data.Grudges; g.Set("vex", 4, MarkKind.Opening, "Staged"); g.Set("silas", 3, MarkKind.Opening, "Staged"); g.Set("hob", -2, MarkKind.Opening, "Staged");
        for (int i = 1; i < number; i++) c.Data.Events[i.ToString()] = new() { Vouched = true };
        // --robbed id,id: these have lost their signature part to Seven. --scars: everyone carries Seven's paint, Seven carries Vex's.
        if (args.Has("robbed")) foreach (var id in args.Get("robbed", "").Split(',')) { c.Garage.RivalLost[id] = [PartList.Signature(id).Id]; c.Garage.Owned.Add(PartList.Signature(id).Id); }
        if (args.Has("scars")) for (int i = 0; i < 4; i++) foreach (var p in Pilots.All) g.AddScar(p.Id, p.Id == MetaRules.Seven ? "vex" : MetaRules.Seven, MarkKind.Slam, .85f);
        var e = c.Event(number);
        if (duel)
        {
            c.Data.Duel = new() { Rival = "vex", CourseId = Modes.DuelCourse(e.CourseId), Event = number, Reason = "Staged", RivalStake = PartList.Signature("vex")?.Id };
            var dc = c.BuildDuel(CourseLibrary.Get(c.Data.Duel.CourseId), seed); var dw = c.Watch(dc);
            return new(new() { Config = dc, Campaign = c, Watch = dw, Event = e, Intro = intro }, o => Rows(o) + (o.Rows == null ? "" : $", {c.CompleteDuel(o.Rows, dw).Text}"));
        }
        var cfg = c.Build(e, CourseLibrary.Get(e.CourseId), seed); var w = c.Watch(cfg);
        return new(new() { Config = cfg, Campaign = c, Watch = w, Event = e, Intro = intro }, o =>
        { if (o.Rows == null) return Rows(o); var r = c.Complete(e, o.Rows, w, cfg); return $"{Rows(o)}, met {r.Met}, bonus {r.Bonus}, marks {r.Grudges.Count}, scars {g.Scars.Count}, lessons {c.Data.LessonsSeen.Count}"; });
    }

    // ---------------------------------------------------------------- pictures
    async void Shoot()
    {
        var h = Open(Make(0), true); int frames = (int)args.Num("frames", 1); float at = args.Num("at", 10); string path = args.Get("shot", "shot.png"); var v = h.View; v.Manual = true;
        if (args.Has("intro")) { h.StageIntro(); v.Advance(args.Num("intro", 1)); }
        else
        {
            if (args.Has("again")) { v.FastForward(at); v.Advance(.5f); h.Restart(); }
            v.FastForward(Mathf.Max(0, at - 1.5f)); v.Advance(Mathf.Min(at, 1.5f));
            // --until WaterWall goes on until that happens to the player. --by is how many seconds after it the picture is taken.
            if (args.Has("until")) { var want = Enum.Parse<Ev>(args.Get("until", ""), true); bool seen = false; void Look(RaceSim s) { foreach (var e in s.Events) seen |= e.Kind == want && e.A >= 0 && s.Craft[e.A].Player >= 0; } v.Ticked += Look; for (int i = 0; i < 4000 && !seen && !v.Sim.Over; i++) v.Advance(.05f); v.Ticked -= Look; v.Advance(args.Num("by", .4f)); if (!seen) Say($"no {want}"); }
            // Light and air are worked out on drawn frames, so a few must pass before the world stops.
            if (args.Has("pause")) { for (int i = 0; i < 5; i++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); h.Pause(); v.Refresh(); }
        }
        for (int n = 0; n < frames; n++)
        {
            if (n > 0) v.Advance(args.Num("every", .1f));
            for (int i = 0; i < (n == 0 ? 8 : 3); i++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng(frames == 1 ? path : path.Replace(".png", $"_{n}.png"));
        }
        Say($"clock {v.Sim.Clock:0.00}, places {string.Join(" ", v.Sim.Order.Select(i => v.Sim.Craft[i].PilotId))}"); await Leave();
    }

    /// <summary>--flash seconds: films from the moment lightning picks a player and counts flashes, with full effects or, with --calm, reduced ones. --storm sets off a hit, a burst or a strike four times a second as well.</summary>
    async void Flashes()
    {
        Settings.Quality = (int)args.Num("quality", 0); Settings.ReducedFlash = args.Has("calm"); var h = Open(Make(0), true); var v = h.View; float len = args.Num("flash", 4); const int Fps = 30; var m = new FlashMeter(Fps);
        for (int i = 0; i < 60 * 200 && v.Sim.PendingStrike is var (c, _) && !(c >= 0 && v.Sim.Craft[c].Player >= 0); i++) v.FastForward(Tuning.Dt); v.Advance(.2f); for (int i = 0; i < 5; i++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); float t0 = v.Sim.Clock;
        for (int n = 0; n < len * Fps; n++)
        {
            v.Advance(1f / Fps); if (args.Has("storm") && n % 7 == 3) { var me = v.Panes[n / 7 % v.Panes.Length].Craft; var e = new RaceEvent((n / 7 % 3) switch { 0 => Ev.Strike, 1 => Ev.ChargeBurst, _ => Ev.RocketHit }, (me.Index + 1) % v.Sim.Craft.Length, me.Index, 0, me.Pos); v.Fx.On(e); foreach (var p in v.Panes) p.On(e); }
            WorldEnv.Step = 1f / Fps; await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); m.Add(GetViewport().GetTexture().GetImage());
        }
        Say($"flash {(Settings.ReducedFlash ? "reduced" : "full")}, {v.Panes.Length} panes, from {t0:0.0} s: {m.Report()}"); await Leave();
    }

    // ---------------------------------------------------------------- keys
    async System.Threading.Tasks.Task Key(Key k)
    {
        for (int down = 1; down >= 0; down--) { Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = k, Keycode = k, Pressed = down == 1 }); await Frames(3); }
    }
    async System.Threading.Tasks.Task<bool> Until(Func<bool> ok, double seconds) { var t = Stopwatch.StartNew(); while (!ok() && t.Elapsed.TotalSeconds < seconds) await Frames(1); return ok(); }
    async void Poke()
    {
        async System.Threading.Tasks.Task Yes() { await Frames(10); await Key(Godot.Key.Right); await Key(Godot.Key.Enter); await Frames(10); } // the menu asks first
        int bad = 0; void Check(string what, bool ok) { if (!ok) bad++; Say($"{(ok ? "ok  " : "FAIL")} {what}"); }
        try
        {
            var h = Open(Make(0), false); Check("the world gets built", await Until(() => h.View != null, 60)); var v = h.View!; var t = Stopwatch.StartNew();
            Check("the fly-by starts", await Until(() => WorldEnv.FreeLook, 60)); await Frames(5); await Key(Godot.Key.Space); Check("a key skips the fly-by", h.Racing && !WorldEnv.FreeLook && v.Panes[0].Hud.Visible);
            await Until(() => v.Sim.Clock > .5f, 20); await Key(Godot.Key.Escape); float c = v.Sim.Clock; await Frames(30); Check("Escape stops the race", v.Frozen && v.Sim.Clock == c);
            await Key(Godot.Key.Escape); Check("Escape again counts back in", v.Holds == PauseWhy.Resume && v.Sim.Clock == c); t.Restart(); Check($"and the race goes on", await Until(() => v.Sim.Clock > c, 4)); Say($"counted in for {t.Elapsed.TotalSeconds:0.0} s");
            await Frames(10); PlayerInput.OnPadDemo(); await Frames(2); c = v.Sim.Clock; await Frames(20); Check("a lost pad stops the race", (v.Holds & PauseWhy.Pad) != 0 && v.Sim.Clock == c);
            await Key(Godot.Key.Space); Check("any button brings the player back", (v.Holds & PauseWhy.Pad) == 0); Check("and the race goes on", await Until(() => v.Sim.Clock > c, 4));
            h.Notification((int)NotificationApplicationFocusOut); await Frames(2); Check("losing focus stops the race", (v.Holds & PauseWhy.Menu) != 0);
            await Key(Godot.Key.Down); await Key(Godot.Key.Enter); await Yes(); Check("the menu restarts", h.Racing && v.Sim.Clock < 0 && !v.Frozen); Check("and the race starts", await Until(() => v.Sim.Clock > .3f, 8));
            await Key(Godot.Key.Escape); for (int i = 0; i < 3; i++) await Key(Godot.Key.Down); await Key(Godot.Key.Enter); await Yes(); Check("the menu leaves", _out is { Exit: RaceExit.Quit, Rows: null });
        }
        catch (Exception e) { GD.PushError(e.ToString()); bad++; }
        Say(bad == 0 ? "poke passed" : $"poke FAILED {bad}"); await Leave();
    }

    // ---------------------------------------------------------------- soak
    /// <summary>Frame time as seen by the main loop, from one _Process to the next. Counted only while racing.</summary>
    public override void _Process(double delta)
    {
        double ms = _frame.Elapsed.TotalMilliseconds; _frame.Restart(); bool on = _timing && _host.Racing;
        if (on && _was) { _count++; if (ms > _worst) _worst = ms; if (ms > 25) _slow++; } _was = on;
    }
    bool _was; System.Threading.Tasks.TaskCompletionSource? _ended;
    async System.Threading.Tasks.Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    /// <summary>The sound server lets go of a playing stream a few frames after it is told to stop. Quitting sooner reports it as leaked.</summary>
    System.Threading.Tasks.Task Leave() { Leaving.Go(GetTree()); return System.Threading.Tasks.Task.CompletedTask; }
    /// <summary>Shaders compiled because something was about to be drawn: mesh, surface, draw, specialization. Draw is the one that shows as a hitch.</summary>
    static double[] Pipes() => [Mon(Performance.Monitor.PipelineCompilationsMesh), Mon(Performance.Monitor.PipelineCompilationsSurface), Mon(Performance.Monitor.PipelineCompilationsDraw), Mon(Performance.Monitor.PipelineCompilationsSpecialization)];
    static double Mon(Performance.Monitor m) => Performance.GetMonitor(m);
    async void Soak()
    {
        try
        {
            LessonDesk.Told = (t, at) => Say($"lesson at {at:0.0} s: {t}"); int runs = Math.Max(1, (int)args.Num("soak", 1)), restarts = (int)args.Num("restarts", 0);
            for (int run = 0; run < runs; run++)
            {
                var setup = Make(run); _worst = 0; _slow = _count = 0; var h = Open(setup, false); var open = Stopwatch.StartNew(); while (!h.Racing) await Frames(1); double load = open.Elapsed.TotalSeconds;
                for (int k = 0; k < restarts; k++)
                {
                    await Frames(120); int before = GetTree().GetNodeCount(); var t = Stopwatch.StartNew(); h.Restart(); double call = t.Elapsed.TotalMilliseconds; await Frames(2); Say($"restart {k}: call {call:0.0} ms, two frames later {t.Elapsed.TotalMilliseconds:0.0} ms, nodes {before} -> {GetTree().GetNodeCount()}");
                }
                await Frames(2); _timing = true; var pipes = Pipes(); string warm = string.Join("/", pipes); int g0 = GC.CollectionCount(0), g1 = GC.CollectionCount(1), g2 = GC.CollectionCount(2); PlayerPane.HudTicks = PlayerPane.HudBytes = 0; long bytes = GC.GetTotalAllocatedBytes(); var wall = Stopwatch.StartNew();
                if (_out == null) { _ended = new(); await _ended.Task; }
                _timing = false; string late = string.Join("/", Pipes().Select((n, i) => n - pipes[i])); double min = wall.Elapsed.TotalMinutes; string gc = $"gc/min {(GC.CollectionCount(0) - g0) / min:0.0} {(GC.CollectionCount(1) - g1) / min:0.0} {(GC.CollectionCount(2) - g2) / min:0.0}, alloc {(GC.GetTotalAllocatedBytes() - bytes) / 1024.0 / Math.Max(1, _count):0.0} KB/frame, HUD logic {PlayerPane.HudTicks * 1000.0 / Stopwatch.Frequency / Math.Max(1, _count):0.000} ms and {PlayerPane.HudBytes / 1024.0 / Math.Max(1, _count):0.00} KB/frame";
                RemoveChild(h); h.QueueFree(); _host = null!; await Frames(4); GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); await Frames(2);
                Say($"soak {run + 1}/{runs}: load {load:0.0} s, frames {_count}, worst {_worst:0.0} ms, over 25 ms {_slow}, pipelines before {warm} during {late}, {gc}, managed {GC.GetTotalMemory(false) / 1048576.0:0.0} MB, native {Mon(Performance.Monitor.MemoryStatic) / 1048576:0.0} MB, video {Mon(Performance.Monitor.RenderVideoMemUsed) / 1048576:0.0} MB, nodes {Mon(Performance.Monitor.ObjectNodeCount)}, orphans {Mon(Performance.Monitor.ObjectOrphanNodeCount)}, objects {Mon(Performance.Monitor.ObjectCount)}, resources {Mon(Performance.Monitor.ObjectResourceCount)}");
            }
        }
        catch (Exception e) { GD.PushError(e.ToString()); GetTree().Quit(1); return; }
        await Leave();
    }
}
