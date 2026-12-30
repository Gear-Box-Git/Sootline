using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>Mist torn off the crest of each water wall. Position and size follow from the wall's age, so every view and replay agrees.</summary>
public partial class WallSpray : MultiMeshInstance3D
{
    const int PerWall = 44, Walls = 8;
    readonly WaterView _view;
    public WallSpray(WaterView view)
    {
        _view = view; Name = "WallSpray"; CastShadow = ShadowCastingSetting.Off;
        Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = new QuadMesh { Size = new(2, 2) }, InstanceCount = PerWall * Walls, VisibleInstanceCount = 0 };
        MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/water_spray.gdshader") };
        CustomAabb = new Aabb(new(-4000, -50, -4000), new(8000, 200, 8000));
    }
    static float Hash(int i) { uint h = (uint)i * 2654435761u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; return (h & 0xffffff) / 16777216f; }
    public override void _Process(double delta)
    {
        int n = 0; var f = _view.Field;
        foreach (var w in f.Walls)
        {
            float amp = WaterField.WallAmp(w); if (amp < .4f) continue;
            var dir = new Vector3(w.Dir.X, 0, w.Dir.Y); var across = new Vector3(-w.Dir.Y, 0, w.Dir.X);
            for (int i = 0; i < PerWall && n < PerWall * Walls; i++)
            {
                float a = Hash(i * 3 + 1), b = Hash(i * 3 + 2), c = Hash(i * 3 + 3), life = .5f + .5f * c, t = (w.Age / life + b) % 1f;
                if (w.Age < b * life * .5f) continue;
                float x = (a * 2 - 1) * Tuning.WallHalfWidth * 1.15f; var p = new Vector3(w.Pos.X, 0, w.Pos.Y) + across * (x * (1 + t * .1f)) - dir * (t * 3.2f - .4f);
                // Leaves the lip, arcs up and falls down the back.
                p.Y = f.BaseY + f.WallHeight(w.Pos.X + across.X * x, w.Pos.Y + across.Z * x) + t * (4.5f + 4 * c) - 7.5f * t * t;
                float size = (.7f + 1.5f * t + c * .8f) * (.5f + amp * .12f);
                Multimesh.SetInstanceTransform(n, new Transform3D(Basis.Identity.Scaled(new(size, size, size)), p));
                Multimesh.SetInstanceCustomData(n++, new Color(t, a, c, Mathf.Min(1, amp / 3f)));
            }
        }
        Multimesh.VisibleInstanceCount = n;
    }
}
