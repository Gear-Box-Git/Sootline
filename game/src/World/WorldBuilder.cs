using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>Builds the scenery for a course. Purely visual: the simulation never depends on it.</summary>
public static class WorldBuilder
{
    public static Node3D Build(RaceSim sim)
    {
        if (sim.Water != null && sim.Course.Routes.Any(r => r.Samples.Any(s => s.Kind == SurfaceKind.Water))) return SumpWorld.Build(sim);
        var root = new Node3D { Name = "Course" };
        root.AddChild(new DirectionalLight3D { RotationDegrees = new(-40, 40, 0), LightEnergy = 1.2f });
        root.AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new("8a7f6c"), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new("b0a080"), AmbientLightEnergy = .6f } });
        foreach (var r in sim.Course.Routes) root.AddChild(Ribbon(r));
        return root;
    }
    static MeshInstance3D Ribbon(Route r)
    {
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
        int n = r.Samples.Length;
        for (int i = 0; i < (r.Closed ? n : n - 1); i++)
        {
            var a = r.Samples[i]; var b = r.Samples[(i + 1) % n];
            Vector3 al = (a.Pos - a.Right * a.Half).G(), ar = (a.Pos + a.Right * a.Half).G(), bl = (b.Pos - b.Right * b.Half).G(), br = (b.Pos + b.Right * b.Half).G();
            var c = i / 5 % 2 == 0 ? new Color("4a4640") : new Color("57534c");
            foreach (var v in new[] { al, bl, br, al, br, ar }) { st.SetColor(c); st.SetNormal(a.Up.G()); st.AddVertex(v); }
        }
        return new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = .4f } };
    }
}
