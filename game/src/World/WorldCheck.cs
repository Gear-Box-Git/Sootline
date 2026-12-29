using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>Developer check behind --stats: fills the space craft use with probe points and reports every solid part that contains one.</summary>
public static class WorldCheck
{
    public static void Run(WorldContext c, IEnumerable<(Mesh mesh, Material mat, Transform3D t)> parts)
    {
        const float S = 8; var grid = new Dictionary<(int, int), List<(Vector3 p, int route, float s)>>();
        foreach (var r in c.Course.Routes)
            for (float s = 0; s < r.Length; s += 1.5f)
            {
                var f = r.At(s); if (f.Kind == SurfaceKind.Water) continue;
                // A locked branch is closed ground, and its shutter stands in it.
                if (!r.IsMain && r.MinClass > c.Sim.Config.Class) break;
                for (int k = -4; k <= 4; k++) for (float h = .7f; h < 5.6f; h += .8f) { var p = WorldBuilder.On(f, k / 4f * (f.Half - .3f), h); var key = ((int)MathF.Floor(p.X / S), (int)MathF.Floor(p.Z / S)); if (!grid.TryGetValue(key, out var l)) grid[key] = l = []; l.Add((p, r.Id, s)); }
            }
        int bad = 0; var seen = new List<string>();
        foreach (var (mesh, mat, t) in parts)
        {
            if (mat == c.Kit.Halo || mat == c.Kit.Flare) continue; var box = mesh.GetAabb(); var w = t * box; Transform3D inv = default; bool have = false, hit = false;
            for (int x = (int)MathF.Floor(w.Position.X / S); x <= (int)MathF.Floor(w.End.X / S) && !hit; x++)
                for (int z = (int)MathF.Floor(w.Position.Z / S); z <= (int)MathF.Floor(w.End.Z / S) && !hit; z++)
                {
                    if (!grid.TryGetValue((x, z), out var l)) continue;
                    foreach (var (p, route, s) in l)
                    {
                        if (p.Y < w.Position.Y || p.Y > w.End.Y || p.X < w.Position.X || p.X > w.End.X || p.Z < w.Position.Z || p.Z > w.End.Z) continue; if (!have) { inv = t.AffineInverse(); have = true; }
                        if (!box.HasPoint(inv * p) || (mesh == Kit.Ball && (inv * p).Length() > .5f)) continue; hit = true; bad++; if (seen.Count < 12) seen.Add($"route {route} s {s:F0} at {t.Origin} size {t.Basis.Scale} along {t.Basis.Z.Normalized():0.00}"); break;
                    }
                }
        }
        GD.Print($"STATS road check {c.Course.Id}: {bad} parts in the way{(bad > 0 ? "\nSTATS   " + string.Join("\nSTATS   ", seen) : "")}");
    }

    /// <summary>The same question for the sea: no scenery may stand in a water route, apart from the obstacles the course declares.</summary>
    public static void Sea(WorldContext c, Node3D sea)
    {
        float y0 = c.Sim.Water!.BaseY; int bad = 0; var seen = new List<string>(); var wet = c.Roads.Points.Where(p => p.Kind == SurfaceKind.Water).ToArray();
        foreach (var n in sea.GetChildren())
        {
            if (n is not MeshInstance3D m || m.Mesh is not ArrayMesh mesh) continue; var t = m.Transform; var box = t * mesh.GetAabb(); var mid = box.GetCenter(); float rad = new Vector2(box.Size.X, box.Size.Z).Length() / 2;
            var near = wet.Where(p => new Vector2(p.P.X - mid.X, p.P.Z - mid.Z).Length() < p.Half + rad).ToArray(); if (near.Length == 0) continue; var v = (Vector3[])mesh.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex]; bool hit = false;
            for (int i = 0; i < v.Length && !hit; i += 2)
            {
                var p = t * v[i]; if (p.Y < y0 + .2f || p.Y > y0 + 6 || c.Course.Obstacles.Any(o => new Vector2(o.Pos.X - p.X, o.Pos.Z - p.Z).Length() < o.Radius + (o.Look == "hull" ? 5 : 1.5f))) continue;
                foreach (var q in near) if (new Vector2(q.P.X - p.X, q.P.Z - p.Z).Length() < q.Half - 1.5f) { hit = true; bad++; if (seen.Count < 8) seen.Add($"route {q.Route} index {q.Index} at {p}, piece at {t.Origin} size {box.Size}"); break; }
            }
        }
        GD.Print($"STATS sea check {c.Course.Id}: {bad} pieces in the way{(bad > 0 ? "\nSTATS   " + string.Join("\nSTATS   ", seen) : "")}");
    }
}
