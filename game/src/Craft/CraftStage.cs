using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>Craft artist's bench. Run res://scenes/craft_stage.tscn with: --shot out.png --view rear|front|side|top|chase|parts|yard, --pilot id, --yaw deg, --throttle n, --scars, --mast, --skids, --damage n, --lod.</summary>
public partial class CraftStage : Node3D
{
    public override void _Ready()
    {
        var a = new LaunchArgs(OS.GetCmdlineUserArgs()); string view = a.Get("view", "rear"), only = a.Get("pilot", ""); bool yard = view == "yard"; if (a.Has("quality")) Settings.Quality = (int)a.Num("quality", 2);
        AddChild(new DirectionalLight3D { RotationDegrees = new(-38, view is "front" or "side" or "yard" or "parts" ? 150 : 32, 0), LightEnergy = yard ? .5f : 1.5f, LightColor = new("ffe2b8"), ShadowEnabled = true });
        AddChild(new DirectionalLight3D { RotationDegrees = new(-20, view is "front" or "side" or "yard" or "parts" ? 20 : 200, 0), LightEnergy = .45f, LightColor = new("9fb4c4"), LightSpecular = 0 });
        var sky = new ProceduralSkyMaterial { SkyTopColor = new("4a4a46"), SkyHorizonColor = new("b79f78"), GroundBottomColor = new("1c1a18"), GroundHorizonColor = new("6d604c"), SunAngleMax = 0 };
        AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = sky }, AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightEnergy = .75f, TonemapMode = Godot.Environment.ToneMapper.Aces, TonemapExposure = 1.15f, GlowEnabled = true, GlowIntensity = .55f, GlowBloom = .04f, SsaoEnabled = true } });
        AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new(200, 200) }, Position = new(0, a.Has("skids") ? -1.24f : -.98f, 0), MaterialOverride = new StandardMaterial3D { AlbedoColor = new("4a463f"), Roughness = .55f } });
        var ids = only.Length > 0 ? only.Split(',') : Pilots.All.Select(p => p.Id).ToArray(); int per = ids.Length > 4 ? 4 : ids.Length; float thr = a.Num("throttle", yard ? 0 : 1);
        if (view == "poses") { Poses(); ids = ["x", "x", "x", "x", "x", "x", "x", "x"]; per = 4; }
        else for (int i = 0; i < ids.Length; i++)
        {
            var look = CraftLook.Default(ids[i]) with { HasMast = a.Has("mast"), HasSkids = a.Has("skids"), Nose = view == "parts" ? i % 3 : 0, Fin = view == "parts" ? i % 3 : 0, Pod = view == "parts" ? i % 3 : 0, Wing = view == "parts" ? i % 3 : 0, EngineFrom = a.Has("engine") ? a.Get("engine", "vex") : null };
            if (a.Has("scars")) look = look with { Left = new(Pilots.All[(i + 1) % 8].Paint, .8f), Right = new(Pilots.All[(i + 2) % 8].Paint, .5f) };
            var v = CraftVisual.CreateDisplay(ids[i], look); v.DisplayThrottle = thr; v.SetDamage(a.Num("damage", 0)); v.SetWetness(yard ? .05f : .55f); AddChild(v);
            v.Position = new((i % per - (per - 1) / 2f) * 5.4f, i / per * 3.6f, 0); v.RotationDegrees = new(0, a.Num("yaw", 0), 0);
            if (a.Has("lod")) { var l = GD.Load<PackedScene>($"res://assets/models/craft/{ids[i]}.glb").Instantiate<Node3D>(); foreach (var n in l.GetChildren()) if (n.Name != "LOD1") n.Free(); var m = l.GetNode<MeshInstance3D>("LOD1"); m.MaterialOverride = v.GetChild(0).GetNode<MeshInstance3D>("Hull").MaterialOverride; m.SetInstanceShaderParameter("part_offset", Vector3.Zero); v.GetChild<Node3D>(0).GetNode<Node3D>("Flames").Reparent(l, false); v.GetChild<Node3D>(0).Visible = false; v.AddChild(l); }
        }
        if (yard) { var e = CraftVisual.CreateEngine("vex"); e.Position = new(-1.2f, 2.3f, 2.5f); e.RotationDegrees = new(4, 70, 0); AddChild(e); AddChild(new OmniLight3D { Position = new(2.5f, 3.5f, -4), LightColor = new("ffc68c"), LightEnergy = 5, OmniRange = 14 }); }
        float w = per * 5.4f, d = ids.Length == 1 ? 7.2f : w * .60f, h = ids.Length > 4 ? 1.9f : .2f;
        var (from, to) = view switch
        {
            "front" => (new Vector3(-d * .10f, h + d * .10f, -d), new Vector3(0, h, 0)), "flames" => (new(-d * .55f, h + d * .28f, d * 1.05f), new(0, h - .3f, 2.2f)), "side" => (new(-d, h + d * .22f, -d * .35f), new(0, h, 0)), "top" => (new(0, d * 1.1f, .1f), new Vector3(0, 0, 0)),
            "chase" => (new(0, 3.3f, 8.6f), new Vector3(0, 2.1f, 0)), "yard" => (new(-4.2f, 1.9f, -6.2f), new(-.2f, .75f, 0)), "parts" => (new(-d * .62f, d * .42f, -d * .75f), new(0, 0, 0)), _ => (new Vector3(d * .04f, h + d * .20f, d), new Vector3(0, h, 0)),
        };
        if (a.Has("dist")) from = to + (from - to).Normalized() * a.Num("dist", 7);
        var cam = new Camera3D { Position = from, Fov = 48, Current = true }; AddChild(cam); cam.LookAt(to, Mathf.Abs((to - from).Normalized().Y) > .98f ? Vector3.Forward : Vector3.Up);
        if (a.Has("shot")) Shoot(a.Get("shot", "stage.png"));
    }
    /// <summary>Real racing craft frozen in telling moments. Top: protected, wrecked, storm charge, low hull with scars. Bottom: hard right, left air brake, slam, turbo.</summary>
    void Poses()
    {
        for (int i = 0; i < 8; i++)
        {
            var c = new Craft { Index = i, PilotId = Pilots.All[i].Id, Stats = new(), HasMast = i == 6, State = CraftState.Racing, Speed = 80, ForwardSpeed = 80, Pos = new((i % 4 - 1.5f) * 5.4f, i / 4 * 3.6f, 0) }; c.Input.Accel = 1; c.Hull = c.HullCapacity;
            switch (i) { case 0: c.Steer = 1; break; case 1: c.Input.AirLeft = 1; c.Steer = -.6f; break; case 2: c.SlamAnim = .25f; break; case 3: c.TurboOn = true; break; case 4: c.Protect = 1; break; case 5: c.State = CraftState.Wrecked; c.StateTime = 1; c.Hull = 0; break; case 6: c.Charged = true; break; case 7: c.Hull = 12; break; }
            var v = CraftVisual.Create(c); AddChild(v); if (i == 7) { v.AddScar(true, "#a5311c", .8f); v.AddScar(false, "#c8781e", .6f); }
            for (int k = 0; k < 33; k++) { v.BeginTick(); v.Present(1, 1 / 60f); }
        }
    }
    async void Shoot(string path)
    {
        for (int i = 0; i < 5; i++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng(path); GetTree().Quit();
    }
}
