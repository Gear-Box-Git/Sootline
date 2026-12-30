using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>
/// Air, sky, lamps, rain and lens for every view. Each camera gets its own Environment, blended by the zone it is in,
/// so split screen players can be in different places. Call Attach once per camera.
/// </summary>
public partial class WorldEnv(WorldContext c) : Node3D
{
    public static WorldEnv? Current { get; private set; }
    readonly WorldContext _c = c; Mood _mood = null!; float _share = -1; readonly List<View> _views = []; readonly List<OmniLight3D> _lights = []; readonly Texture2D _grunge = GD.Load<Texture2D>("res://assets/textures/world/grunge.png");
    DirectionalLight3D _sun = null!; ShaderMaterial? _rain; Vector3 _sunDir; float _flash, _peak, _clock, _stat; bool _stats; int _frames;
    sealed class View
    {
        public Camera3D Cam = null!; public SubViewport Port = null!; public SubViewportContainer? Pane; public Craft? Craft; public Godot.Environment Env = null!; public ShaderMaterial Sky = null!, Lens = null!;
        public Vector3 Zone; public Vector4 Sent = new(9, 9, 9, 9); public Vector3 Last, Vel; public bool First = true; public float Blur; public Vector2I Laid, Px;
    }

    /// <summary>Every view's parts, for the cost table.</summary>
    internal void Each(Action<Godot.Environment, SubViewport, ShaderMaterial?> f) { foreach (var v in _views) f(v.Env, v.Port, v.Lens); }
    internal DirectionalLight3D Sun => _sun;
    public override void _EnterTree() => Current = this;
    public override void _ExitTree() { if (Current == this) Current = null; FreeLook = false; }

    public override void _Ready()
    {
        _mood = Mood.Of(_c.Course); _mood.Send(); _sunDir = LowSun();
        RenderingServer.GlobalShaderParameterSet("soot_sun", new Vector4(_sunDir.X, _sunDir.Y, _sunDir.Z, 0));
        AddChild(_sun = new DirectionalLight3D { DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel2Splits, DirectionalShadowMaxDistance = 130, DirectionalShadowSplit1 = .22f, ShadowBias = .06f, ShadowBlur = 1.6f, LightAngularDistance = 0 });
        _sun.LookAtFromPosition(Vector3.Zero, -new Vector3(_sunDir.X, .86f, _sunDir.Z)); if (_c.Quality > 0) AddChild(Rain());
        _stats = new LaunchArgs(OS.GetCmdlineUserArgs()).Has("stats");
    }

    /// <summary>
    /// Where the low light stands: the bearing that most of the course drives toward, a little off the nose. The opening straight counts extra,
    /// and so does open water, because glitter only shows toward the sun.
    /// </summary>
    Vector3 LowSun()
    {
        var main = _c.Course.Main; float best = -1; Vector3 at = default;
        for (int k = 0; k < 72; k++)
        {
            float a = k * MathF.Tau / 72; var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); float sum = 0;
            for (float s = 0; s < main.Length; s += 25)
            {
                var f = main.At(s); var g = new Vector3(f.Fwd.X, 0, f.Fwd.Z).Normalized(); float off = MathF.Abs(MathF.Acos(Math.Clamp(g.Dot(d), -1, 1)) - .30f);
                sum += MathF.Exp(-off * off * 9) * (f.Kind == SurfaceKind.Water ? 2.5f : 1) * (MathF.Abs(s - _c.Sim.StartLine - 150) < 200 ? 3 : 1) * (_c.Course.Place == Place.Haul && s > main.Length - 760 ? 60 : 1); // the last race runs its last straight into first light
            }
            if (sum > best) { best = sum; at = d; }
        }
        return new Vector3(at.X, .165f, at.Z).Normalized();
    }

    /// <summary>Sets up one player's camera. Pass the pane too for the lens, and the craft for speed and zone.</summary>
    public static void Attach(Camera3D cam, SubViewport port, SubViewportContainer? pane = null, Craft? craft = null) => Current?.Add(cam, port, pane, craft);
    /// <summary>Developer films step time by hand: seconds per drawn frame, or 0 for the real clock.</summary>
    public static float Step;
    /// <summary>Lights the sky for a moment. 1 is a strike overhead.</summary>
    public static void Flash(float strength)
    {
        if (Current is not { } w) return; float k = Math.Clamp(strength, 0, 1.5f) * (Settings.ReducedFlash ? .18f : 1); w._flash = w._peak = MathF.Max(w._flash, k);
    }

    void Add(Camera3D cam, SubViewport port, SubViewportContainer? pane, Craft? craft)
    {
        var v = new View { Cam = cam, Port = port, Pane = pane, Craft = craft, Sky = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/world_sky.gdshader") } }; v.Sky.SetShaderParameter("grunge", _grunge); v.Sky.SetShaderParameter("calm", Settings.ReducedFlash ? 1f : 0f);
        v.Env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = v.Sky, RadianceSize = Sky.RadianceSizeEnum.Size32, ProcessMode = Sky.ProcessModeEnum.Quality },
            AmbientLightSource = Godot.Environment.AmbientSource.Color, ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled,
            TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = 1.75f, FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Exponential, FogSkyAffect = 0,
            TonemapAgxContrast = 1.42f, GlowEnabled = true, GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Additive, GlowHdrThreshold = 1.05f, GlowIntensity = .55f, GlowStrength = 1.05f, GlowBloom = .02f, GlowHdrScale = 1.6f,
        };
        cam.Environment = v.Env;
        if (pane != null) { v.Lens = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/world_lens.gdshader") }; pane.Material = v.Lens; }
        RenderingServer.ViewportSetMeasureRenderTime(port.GetViewportRid(), true); _views.Add(v); Tune();
    }

    /// <summary>Applies the quality level to every view. Fewer extras per view when the screen is shared.</summary>
    void Tune()
    {
        int q = _quality, n = _views.Count; bool shared = n > 2;
        foreach (var v in _views)
        {
            v.Port.Msaa3D = q == 2 && n <= 2 ? Viewport.Msaa.Msaa2X : Viewport.Msaa.Disabled; v.Port.ScreenSpaceAA = q == 0 ? Viewport.ScreenSpaceAAEnum.Disabled : Viewport.ScreenSpaceAAEnum.Fxaa;
            v.Port.PositionalShadowAtlasSize = 0; Size(v);
            // No screen-space reflections. The road and the sea paint their own, and side by side nobody could tell, at over a quarter of the frame.
            if (v.Lens is { } l) { l.SetShaderParameter("taps", q == 0 ? 6 : shared ? 7 : n == 2 ? 11 : 14); l.SetShaderParameter("aspect", n == 2 ? .89f : 1.78f); }
        }
        _sun.ShadowEnabled = q > 0; RenderingServer.DirectionalShadowAtlasSetSize(q == 2 ? 2048 : 1024, true);
        // Quarters show less, so one shadow map each and a shorter reach.
        _sun.DirectionalShadowMode = shared ? DirectionalLight3D.ShadowMode.Orthogonal : DirectionalLight3D.ShadowMode.Parallel2Splits; _sun.DirectionalShadowMaxDistance = shared ? 80 : 130;
        int want = (q, n) switch { (0, _) => 0, (_, > 2) => n, (1, _) => 2 * n, _ => 4 * n };
        while (_lights.Count < want) { var o = new OmniLight3D { OmniRange = 21, OmniAttenuation = 1.1f, LightCullMask = ~RoadBuilder.RoadLayer, LightSpecular = .8f }; _lights.Add(o); AddChild(o); }
        for (int i = 0; i < _lights.Count; i++) _lights[i].Visible = i < want;
    }

    // ---------------------------------------------------------------- resolution and quality
    readonly FrameGovernor _gov = new(); QualityProbe? _probe; int _quality = c.Quality; bool _live; float _shownScale;
    /// <summary>True while the first launch is still measuring. The race keeps its curtain shut until then.</summary>
    public bool Probing => _probe is { Done: false };
    /// <summary>Real play, as against pictures and films staged by hand: the resolution may follow the speed of the machine.</summary>
    public static bool MayAdapt;
    /// <summary>Starts adapting. The first time ever, it also measures.</summary>
    public void GoLive() { _live = true; if (Settings.AutoQuality && !Settings.Measured) _probe = new(); }
    /// <summary>The most lines the 3D picture may have at Low, Medium and High. Native up to there; the text is always native.</summary>
    static readonly int[] MostLines = [1080, 1440, 2160];
    /// <summary>
    /// The panes are laid out on a canvas of 1080 lines whatever the window. On a bigger screen the 3D view gets as many pixels as the screen really shows there, up to
    /// the limit of the quality. The node keeps its canvas size, so signs and labels still find their place. A smaller window needs fewer pixels.
    /// </summary>
    void Size(View v)
    {
        var root = GetTree().Root; float lines = MathF.Max(1, root.GetVisibleRect().Size.Y), window = v.Pane == null ? 1 : root.Size.Y / lines; _crisp = Math.Clamp(window, 1, MathF.Max(1, MostLines[_quality] / lines));
        v.Laid = v.Port.Size; var px = new Vector2I(Mathf.RoundToInt(v.Laid.X * _crisp), Mathf.RoundToInt(v.Laid.Y * _crisp)); if (px != v.Px && px.X > 1 && px.Y > 1) { v.Px = px; RenderingServer.ViewportSetSize(v.Port.GetViewportRid(), px.X, px.Y); }
        float s = Math.Clamp(Settings.RenderScale * (_quality == 0 ? .85f : 1) * Math.Clamp(window, .67f, 1) * _gov.Scale, .35f, 1); if (MathF.Abs(v.Port.Scaling3DScale - s) > .004f) v.Port.Scaling3DScale = s;
    }
    float _crisp = 1; Vector2I _window;
    /// <summary>A pane that changed its size has also put the view back to canvas pixels, and a new window size changes what native means.</summary>
    void Fit()
    {
        var w = GetTree().Root.Size; bool all = w != _window; _window = w;
        foreach (var v in _views) if (all || v.Port.Size != v.Laid) { if (v.Port.Size != v.Laid) v.Px = v.Port.Size; Size(v); }
    }
    /// <summary>What the card spent on all views in the last frame it reports, in milliseconds. 0 if the driver keeps no time.</summary>
    public float CardMs { get { double t = 0; foreach (var v in _views) t += RenderingServer.ViewportGetMeasuredRenderTimeGpu(v.Port.GetViewportRid()); return (float)t; } }
    void Pace(float dt)
    {
        float set = Settings.RenderScale; if (!_live) return; float ms = CardMs;
        // The panes are not everything: the lens, the HUD and the desktop need about a millisecond and a half.
        const float Budget = 1000f / 60 - 1.6f;
        if (_probe is { Done: false } p) { if (p.Frame(dt, ms, Budget, _quality, _crisp, (q, s) => { _quality = Settings.Quality = q; Settings.RenderScale = s; Tune(); })) { Settings.Measured = true; SettingsFile.Save(); _gov.Reset(); } return; }
        // Four people on one screen would rather have a softer picture than a slow one.
        _gov.Floor = MathF.Max(.35f, (_views.Count > 2 ? .6f : .65f) / _crisp); bool changed = Settings.AutoQuality ? _gov.Frame(dt, ms, Budget) : _gov.Scale < 1; if (!Settings.AutoQuality && changed) _gov.Reset();
        if (changed || set != _shownScale) { _shownScale = set; foreach (var v in _views) Size(v); }
    }

    MultiMeshInstance3D Rain()
    {
        int n = _c.Quality == 2 ? 2600 : 1300; var p = new Vector3[n * 6]; var nn = new Vector3[n * 6]; var uv = new Vector2[n * 6]; var uv2 = new Vector2[n * 6]; var r = new Rng(9); ReadOnlySpan<Vector2> q = [new(-1, -.5f), new(1, -.5f), new(1, .5f), new(-1, -.5f), new(1, .5f), new(-1, .5f)];
        for (int i = 0; i < n; i++) { var o = new Vector3(r.Next(), r.Next(), r.Next()); float d = r.Next(); for (int k = 0; k < 6; k++) { p[i * 6 + k] = new(q[k].X, q[k].Y, 0); nn[i * 6 + k] = o; uv[i * 6 + k] = new(q[k].X * .5f + .5f, q[k].Y + .5f); uv2[i * 6 + k] = new(d, 0); } }
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = p; a[(int)Mesh.ArrayType.TexUV] = uv; a[(int)Mesh.ArrayType.TexUV2] = uv2;
        // Seeds travel in CUSTOM0, because normals are packed too coarsely.
        var c0 = new float[n * 6 * 4]; for (int i = 0; i < n * 6; i++) { c0[i * 4] = nn[i].X; c0[i * 4 + 1] = nn[i].Y; c0[i * 4 + 2] = nn[i].Z; } a[(int)Mesh.ArrayType.Custom0] = c0;
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a, null, null, (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift)); _rain = Kit.Mat("rain"); Wet();
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = m, InstanceCount = 1 }; mm.SetInstanceTransform(0, Transform3D.Identity);
        return new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = _rain, CustomAabb = new(new(-1e5f, -1e4f, -1e5f), new(2e5f, 2e4f, 2e5f)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    }

    void Wet() { _rain?.SetShaderParameter("density", MathF.Min(1, _mood.Rain)); _rain?.SetShaderParameter("heavy", MathF.Max(1, _mood.Rain)); }

    /// <summary>Set while cameras fly free of their craft: air and light then follow the camera.</summary>
    public static bool FreeLook;
    static Vector3 Weights(Place z) => WorldBuilder.ZoneOf(z) switch { Place.Works => new(0, 1, 0), Place.Sump => new(0, 0, 1), _ => new(1, 0, 0) };
    Vector3 ZoneAt(View v)
    {
        if (!FreeLook && v.Craft is { } k) { var r = _c.Course.Routes[k.RouteId]; Vector3 w = default; for (int i = 0; i < 8; i++) w += Weights(r.At(r.Closed ? k.S - 60 + i * 40 : Math.Clamp(k.S - 60 + i * 40, 0, r.Length)).Zone); return w / 8; }
        var p = v.Cam.GlobalPosition; return Weights(_c.Roads.Nearest(p.X, p.Z, out _).Zone);
    }

    public override void _Process(double delta)
    {
        float dt = Step > 0 ? Step : MathF.Min((float)delta, .1f); _clock += dt; RenderingServer.GlobalShaderParameterSet("soot_time", _clock); _c.Pads.Update(dt);
        // One bright moment and a slow fade with a faint shiver in it. A real stutter would be four flashes in half a second over the whole screen.
        _flash = _flash < .004f ? 0 : _flash * MathF.Exp(-dt * (Settings.ReducedFlash ? 2.2f : 5.5f)); float fl = Settings.ReducedFlash ? _flash : _flash * (.94f + .06f * MathF.Sin(_flash / MathF.Max(_peak, .01f) * 24));
        if (Mood.Changes(_c.Course))
        {
            float share = 0; foreach (var v in _views) { float s; if (!FreeLook && v.Craft is { } k) s = _c.Course.Routes[k.RouteId].ToMain(k.S); else { var g = v.Cam.GlobalPosition; var pt = _c.Roads.Nearest(g.X, g.Z, out _); var rt = _c.Course.Routes[pt.Route]; s = rt.ToMain(pt.Index * rt.SampleStep); } share += s / _c.Course.Main.Length / _views.Count; }
            if (MathF.Abs(share - _share) > .0004f) { _share = share; _mood = Mood.Of(_c.Course, share); _mood.Send(); Wet(); foreach (var v in _views) v.Sent = new(9, 9, 9, 9); }
        }
        Projection pos = default, vel = default, zone = default; Vector3 mean = default;
        for (int i = 0; i < 4; i++) pos[i] = new(1e7f, 1e7f, 1e7f, 0);
        for (int i = 0; i < _views.Count && i < 4; i++)
        {
            var v = _views[i]; var p = v.Cam.GlobalPosition; var want = ZoneAt(v); v.Zone = v.First ? want : v.Zone.Lerp(want, 1 - MathF.Exp(-1.6f * dt)); var mv = v.Craft is { } k ? k.Vel.G() : v.First || dt < 1e-4f ? default : (p - v.Last) / dt; v.Vel = v.Vel.Lerp(mv, v.First ? 1 : 1 - MathF.Exp(-10 * dt)); v.Last = p; v.First = false; mean += v.Zone / Math.Min(4, _views.Count);
            var z = new Vector4(v.Zone.X, v.Zone.Y, v.Zone.Z, fl); pos[i] = new(p.X, p.Y, p.Z, 0); vel[i] = new(v.Vel.X, v.Vel.Y, v.Vel.Z, 0); zone[i] = z; if ((z - v.Sent).LengthSquared() > 1e-6f) { v.Sent = z; Air(v, z); }
            if (v.Lens is { } l)
            {
                float sp = v.Vel.Length(), b = Settings.MotionBlur ? MathX.SmoothStep(18, 118, sp) * .12f * (Settings.ReducedShake ? .4f : 1) : 0; if (v.Craft is { Boosting: true }) b *= 1.35f; v.Blur = Mathf.Lerp(v.Blur, b, 1 - MathF.Exp(-6 * dt)); if (_frames < 3) v.Blur = b;
                l.SetShaderParameter("blur", v.Blur); l.SetShaderParameter("grain", Settings.FilmGrain ? .050f : 0f); l.SetShaderParameter("zone", z);
            }
        }
        RenderingServer.GlobalShaderParameterSet("soot_view_pos", pos); RenderingServer.GlobalShaderParameterSet("soot_view_vel", vel); RenderingServer.GlobalShaderParameterSet("soot_view_zone", zone);
        var sc = new Vector3(1, .74f, .47f) * mean.X * .95f + new Vector3(.86f, .89f, .70f) * mean.Y * .95f + new Vector3(1, .85f, .60f) * mean.Z * 1.5f; sc *= _mood.Key; float e = MathF.Max(sc.X, MathF.Max(sc.Y, sc.Z)); if (e > 0) { _sun.LightColor = new(sc.X / e, sc.Y / e, sc.Z / e); _sun.LightEnergy = e; }
        // The Sump is lit by the pale sun itself, low enough to rake the swells and throw long shadows.
        _sun.LookAtFromPosition(Vector3.Zero, -new Vector3(_sunDir.X, Mathf.Lerp(.86f, .36f, mean.Z), _sunDir.Z)); CraftLights();
        Lamps(); Fit(); Pace((float)delta); Stats(dt); _frames++;
    }
    RaceView? _race;
    /// <summary>Tells the road and the sea where the burners are, using the poses on screen.</summary>
    void CraftLights()
    {
        if (_race == null) { Node? n = this; while (n != null && n is not RaceView) n = n.GetParent(); _race = n as RaceView; }
        if (_race == null) return; Projection pa = default, pb = default, ha = default, hb = default; for (int i = 0; i < 4; i++) pa[i] = pb[i] = new(0, 0, 0, -1);
        foreach (var v in _race.Visuals)
        {
            int i = v.Craft.Index; if (i > 7 || !v.Visible) continue; var p = v.Shown.Origin; var f = -v.Shown.Basis.Z; var c = new Color(Pilots.Get(v.PilotId).Flame).SrgbToLinear(); var pos = new Vector4(p.X, p.Y, p.Z, v.Burn); var hue = new Vector4(c.R, c.G, c.B, MathF.Atan2(f.Z, f.X));
            if (i < 4) { pa[i] = pos; ha[i] = hue; } else { pb[i - 4] = pos; hb[i - 4] = hue; }
        }
        RenderingServer.GlobalShaderParameterSet("soot_craft_a", pa); RenderingServer.GlobalShaderParameterSet("soot_craft_b", pb); RenderingServer.GlobalShaderParameterSet("soot_hue_a", ha); RenderingServer.GlobalShaderParameterSet("soot_hue_b", hb);
    }
    void Air(View v, Vector4 z)
    {
        v.Sky.SetShaderParameter("zone", z); var a = new Vector3(.44f, .375f, .30f) * z.X + new Vector3(.385f, .425f, .36f) * z.Y + new Vector3(.42f, .47f, .37f) * z.Z ; a *= Vector3.One * .45f + _mood.Low * .30f + _mood.High * .25f; a += new Vector3(1.3f, 1.4f, 2.0f) * z.W; float m = MathF.Max(a.X, MathF.Max(a.Y, a.Z));
        v.Env.AmbientLightColor = new(a.X / m, a.Y / m, a.Z / m); v.Env.AmbientLightEnergy = m; var h = new Vector3(.42f, .32f, .21f) * z.X + new Vector3(.15f, .165f, .11f) * z.Y + new Vector3(.30f, .29f, .21f) * z.Z; h *= _mood.Low; h += Vector3.One * z.W * .3f; m = MathF.Max(h.X, MathF.Max(h.Y, h.Z)); v.Env.FogLightColor = new(h.X / m, h.Y / m, h.Z / m); v.Env.FogLightEnergy = m; v.Env.FogDensity = (.0017f * z.X + .0014f * z.Y + .0009f * z.Z) * _mood.Haze;
    }

    /// <summary>A handful of real lights hop between the street lamps nearest each craft. The road paints its own lamp light, so nothing pops there.</summary>
    void Lamps()
    {
        int per = _views.Count == 0 ? 0 : _lights.Count / _views.Count; if (per == 0) return;
        for (int i = 0; i < _views.Count; i++)
        {
            var v = _views[i]; int rid = v.Craft?.RouteId ?? 0; var r = _c.Course.Routes[rid]; var L = _c.Lamps[rid]; int n = L.Count; int at = v.Craft is { } k ? (int)MathF.Round(k.S / r.Length * (r.Closed ? n : n - 1)) : 0; int got = 0;
            for (int d = 0; d < 7 && got < per; d++) { int j = at + (d % 2 == 0 ? -d / 2 : (d + 1) / 2) + (per > 2 ? 0 : 0); if (r.Closed) j = ((j % n) + n) % n; else if (j < 0 || j >= n) continue; if (L[j].Energy <= 0) continue; var o = _lights[i * per + got++]; o.GlobalPosition = L[j].Pos - Vector3.Up * .8f; bool cold = L[j].Energy < .9f; o.LightColor = cold ? new(.8f, .9f, 1) : new(1, .68f, .34f); o.LightEnergy = cold ? 2.2f : 5.5f; o.Visible = true; }
            for (; got < per; got++) _lights[i * per + got].Visible = false;
        }
    }
    void Stats(float dt)
    {
        if (!_stats) return; _stat += dt; if (_frames != 9 && _stat < 2) return; _stat = 0;
        for (int i = 0; i < _views.Count; i++)
        {
            var id = _views[i].Port.GetViewportRid(); int G(RenderingServer.ViewportRenderInfoType t, RenderingServer.ViewportRenderInfo k) => (int)RenderingServer.ViewportGetRenderInfo(id, t, k); const RenderingServer.ViewportRenderInfoType Vis = RenderingServer.ViewportRenderInfoType.Visible, Sh = RenderingServer.ViewportRenderInfoType.Shadow; const RenderingServer.ViewportRenderInfo D = RenderingServer.ViewportRenderInfo.DrawCallsInFrame, P = RenderingServer.ViewportRenderInfo.PrimitivesInFrame, O = RenderingServer.ViewportRenderInfo.ObjectsInFrame;
            GD.Print($"STATS view {i}: draws {G(Vis, D)} + {G(Sh, D)} shadow, triangles {G(Vis, P)} + {G(Sh, P)} shadow, objects {G(Vis, O)}, quality {_quality}, size {_views[i].Px}, scale {_views[i].Port.Scaling3DScale:0.00}, card {CardMs:0.0} ms, fps {Engine.GetFramesPerSecond():F0}");
        }
        double M(RenderingServer.RenderingInfo k) => RenderingServer.GetRenderingInfo(k) / 1048576.0; GD.Print($"STATS card memory {M(RenderingServer.RenderingInfo.VideoMemUsed):F0} MB: textures and targets {M(RenderingServer.RenderingInfo.TextureMemUsed):F0}, buffers {M(RenderingServer.RenderingInfo.BufferMemUsed):F0}");
    }
}
