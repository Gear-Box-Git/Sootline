using System.Diagnostics;
using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>
/// Developer cost table: --bench, with --race, --players, --at, --quality and --scale. Draws one still scene again and again and prints what each part costs.
/// Time is processor time of the whole process, so with software rendering it is a fair stand-in for shader work even on a busy machine.
/// It ranks costs. It does not predict a graphics card: use the shader cycles in docs/RENDER_COST.md for that.
/// </summary>
public partial class WorldBench(LaunchArgs args) : Node
{
    public static bool Wants(LaunchArgs a) => a.Has("bench");
    static readonly Shader Flat = new() { Code = "shader_type spatial; render_mode unshaded; void fragment() { ALBEDO = vec3(0.1, 0.09, 0.08); FOG = vec4(0.0); }" };
    RaceView _v = null!; readonly List<GeometryInstance3D> _all = [];

    public override async void _Ready()
    {
        try { await Go(); } catch (Exception e) { GD.PushError(e.ToString()); }
        Leaving.Go(GetTree());
    }
    async Task Draw(int n) { for (int i = 0; i < n; i++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); }
    async Task<double> Cost(int frames = 3, int tries = 2)
    {
        await Draw(2); double best = 1e9; var p = Process.GetCurrentProcess();
        for (int k = 0; k < tries; k++) { p.Refresh(); double t = p.TotalProcessorTime.TotalMilliseconds; await Draw(frames); p.Refresh(); best = Math.Min(best, (p.TotalProcessorTime.TotalMilliseconds - t) / frames); }
        return best;
    }
    static void Walk(Node n, Action<Node> f) { f(n); foreach (var c in n.GetChildren()) Walk(c, f); }
    static string ShaderOf(Material? m) => m is ShaderMaterial { Shader: { } s } ? s.ResourcePath.GetFile().GetBaseName() : "";
    IEnumerable<ShaderMaterial> Mats(string shader)
    {
        var got = new HashSet<ShaderMaterial>();
        foreach (var g in _all)
        {
            if (g.MaterialOverride is ShaderMaterial a && ShaderOf(a) == shader && got.Add(a)) yield return a;
            if (g is MeshInstance3D { Mesh: { } m }) for (int i = 0; i < m.GetSurfaceCount(); i++) if (m.SurfaceGetMaterial(i) is ShaderMaterial b && ShaderOf(b) == shader && got.Add(b)) yield return b;
        }
    }
    /// <summary>--bench --pace: runs the frame governor for ten made-up minutes against several made-up graphics cards and prints every change it makes.</summary>
    static void Pace()
    {
        (string, Func<double, float, float>)[] cards = [
            ("fits easily", (t, s) => 3 + 6 * s * s), ("just over", (t, s) => 2 + 15.5f * s * s), ("just under", (t, s) => 2 + 13.6f * s * s), ("far too slow", (t, s) => 4 + 40 * s * s),
            ("heavy for 40 s in each 120", (t, s) => 2 + (t % 120 < 40 ? 19 : 9) * s * s), ("swings each 6 s", (t, s) => 2 + (t % 12 < 6 ? 17 : 11) * s * s), ("hitch each 3 s", (t, s) => (t % 3 < .02 ? 60 : 0) + 2 + 10 * s * s)];
        foreach (var (name, ms) in cards)
        {
            var g = new FrameGovernor(); var rng = new Random(5); double t = 0, over = 0; int frames = 0; var log = new List<string>(); int up = 0;
            while (t < 600) { float m = ms(t, g.Scale) * (.95f + .1f * rng.NextSingle()), dt = MathF.Max(1 / 60f, m / 1000), was = g.Scale; t += dt; frames++; if (m > 16.67f) over++; if (g.Frame(dt, m, 16.2f)) { if (g.Scale > was) up++; log.Add($"{t:0}s {g.Scale:0.00}"); } }
            GD.Print($"STATS pace {name,-28} {log.Count,3} changes ({up} up), {over / frames * 100,5:0.0} % slow frames, ends at {g.Scale:0.00}: {string.Join(", ", log.Take(12))}{(log.Count > 12 ? " ..." : "")}");
        }
    }
    async Task Go()
    {
        if (args.Has("pace")) { Pace(); return; }
        int players = (int)args.Num("players", 1); string[] who = ["seven", "vex", "doc", "hob", "silas", "latch", "quill", "nan"];
        _v = new RaceView(new RaceConfig { Course = CourseLibrary.Get(args.Get("race", "stacks1")), Class = SpeedClass.Rated, Entrants = [.. who.Select((p, i) => new Entrant { PilotId = p, Player = i < players ? i : -1 })] }, true) { Manual = true };
        Settings.RenderScale = args.Num("scale", 1); AddChild(_v); float at = args.Num("at", 12); _v.FastForward(at - 1.5f); _v.Advance(1.5f); await Draw(6); Walk(_v, n => { if (n is GeometryInstance3D g) _all.Add(g); });
        if (args.Has("shot")) GetViewport().GetTexture().GetImage().SavePng(args.Get("shot", "bench.png"));
        if (args.Has("without"))
        {
            // --without a,b,c --shot out.png: the same picture with one shader's things hidden each time, to find out what a mark on the screen is.
            foreach (var n in args.Get("without", "").Split(',')) { var l = _all.Where(g => g.Visible && (ShaderOf(g.MaterialOverride) == n || g is MeshInstance3D { Mesh: { } m } && Enumerable.Range(0, m.GetSurfaceCount()).Any(i => ShaderOf(m.SurfaceGetMaterial(i)) == n))).ToArray(); foreach (var g in l) g.Visible = false; if (n == "ssr") WorldEnv.Current!.Each((e, _, _) => e.SsrEnabled = false); await Draw(3); GetViewport().GetTexture().GetImage().SavePng(args.Get("shot", "bench.png").Replace(".png", $"_{n}.png")); foreach (var g in l) g.Visible = true; if (n == "ssr") WorldEnv.Current!.Each((e, _, _) => e.SsrEnabled = true); GD.Print($"STATS without {n}: {l.Length} hidden"); }
            return;
        }
        if (args.Has("ssr")) WorldEnv.Current!.Each((e, _, _) => { e.SsrEnabled = true; e.SsrMaxSteps = 32; }); // the look before M2, for comparison
        await Draw(20); double full = await Cost(4, 3); var env = WorldEnv.Current!; GD.Print($"STATS bench {args.Get("race", "stacks1")} at {at}, {players} views of {_v.Panes[0].View.Size}, quality {Settings.Quality}: {full:0} ms of processor time");
        async Task Try(string name, Action on, Action off)
        { double b = await Cost(); on(); double a = await Cost(); off(); b = Math.Min(b, await Cost()); double save = b - a; GD.Print($"STATS   {name,-22} {save,7:0} ms {save / full * 100,6:0.0} %"); }
        async Task Hide(string name, params string[] shaders)
        { var l = _all.Where(g => g.Visible && shaders.Contains(ShaderOf(g.MaterialOverride))).ToArray(); if (l.Length > 0) await Try($"{name} ({l.Length})", () => { foreach (var g in l) g.Visible = false; }, () => { foreach (var g in l) g.Visible = true; }); }
        async Task Simple(string name, string shader)
        { var l = Mats(shader).Select(m => (m, s: m.Shader)).ToArray(); if (l.Length > 0) await Try(name + " shader", () => { foreach (var (m, _) in l) m.Shader = Flat; }, () => { foreach (var (m, s) in l) m.Shader = s; }); }
        async Task Env(string name, Action<Godot.Environment, SubViewport> on, Action<Godot.Environment, SubViewport> off) => await Try(name, () => env.Each((e, p, _) => on(e, p)), () => env.Each((e, p, _) => off(e, p)));
        if (args.Has("only")) return;
        env.Each((e, p, _) => GD.Print($"STATS   view {p.Size}: ssr {e.SsrEnabled}, msaa {p.Msaa3D}, aa {p.ScreenSpaceAA}, scale {p.Scaling3DScale:0.00}"));
        bool ssr = false; var msaa = Viewport.Msaa.Disabled; env.Each((e, p, _) => { ssr |= e.SsrEnabled; msaa = p.Msaa3D; });
        if (ssr) await Env("reflections (SSR)", (e, _) => e.SsrEnabled = false, (e, _) => e.SsrEnabled = true);
        if (msaa != Viewport.Msaa.Disabled) await Env("msaa", (_, p) => p.Msaa3D = Viewport.Msaa.Disabled, (_, p) => p.Msaa3D = msaa);
        await Env("fxaa", (_, p) => p.ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Disabled, (_, p) => p.ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Fxaa);
        await Env("glow", (e, _) => e.GlowEnabled = false, (e, _) => e.GlowEnabled = true);
        await Env("sky", (e, _) => e.BackgroundMode = Godot.Environment.BGMode.Color, (e, _) => e.BackgroundMode = Godot.Environment.BGMode.Sky);
        var taps = new List<int>(); env.Each((_, _, l) => taps.Add((int)l!.GetShaderParameter("taps"))); int k = 0;
        await Try($"lens taps {taps[0]} to 4", () => env.Each((_, _, l) => l!.SetShaderParameter("taps", 4)), () => env.Each((_, _, l) => l!.SetShaderParameter("taps", taps[k++])));
        await Try("sun and its shadow", () => env.Sun.Visible = false, () => env.Sun.Visible = true); await Try("sun shadow only", () => env.Sun.ShadowEnabled = false, () => env.Sun.ShadowEnabled = true);
        await Simple("road", "world_road"); await Simple("facade", "world_facade"); await Simple("metal and concrete", "world_grime"); await Simple("ground", "world_ground"); await Simple("craft paint", "craft_paint"); await Simple("sump metal", "water_metal");
        await Hide("sea", "water"); await Hide("rain", "world_rain"); await Hide("halos", "world_halo"); await Hide("flares and smoke", "world_flare", "water_smoke", "water_flame"); await Hide("wires", "world_cable"); await Hide("puffs", "fx_puff"); await Hide("streaks", "fx_streak"); await Hide("flames", "craft_flame"); await Hide("other effects", "fx_bolt", "fx_debris", "fx_decal", "fx_shield", "fx_plate", "fx_rocket", "water_spray");
        var hud = _v.Panes.Select(p => p.Hud).ToArray(); await Try("hud", () => { foreach (var h in hud) h.Visible = false; }, () => { foreach (var h in hud) h.Visible = true; });
        await Env("everything 3D", (_, p) => p.Disable3D = true, (_, p) => p.Disable3D = false);
    }
}
