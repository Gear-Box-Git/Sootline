using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>Pick-up pads: a lit plate on the deck and an icon standing over it. Shape tells the kind, colour repeats it. Spent pads go dark and swell back.</summary>
public sealed class PadSet
{
    readonly RaceSim _sim; readonly MultiMesh? _mm; readonly float[] _shown = [];
    public PadSet(WorldContext c)
    {
        _sim = c.Sim; var pads = c.Course.Pads; if (pads.Length == 0) return; _shown = new float[pads.Length]; Array.Fill(_shown, -1);
        _mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = Kit.Card, InstanceCount = pads.Length * 2 };
        for (int i = 0; i < pads.Length; i++)
        {
            var p = pads[i]; var f = c.Course.Routes[p.Route].At(p.S); float w = f.Kind == SurfaceKind.Water ? 1.2f : 0; Vector3 r = f.Right.G(), u = f.Up.G(), a = f.Fwd.G();
            _mm.SetInstanceTransform(i * 2, new(new Basis(r * 4.4f, a * 7.4f, u), WorldBuilder.On(f, p.Lat, .10f + w))); _mm.SetInstanceTransform(i * 2 + 1, new(new Basis(r * 2.7f, Vector3.Up * 2.7f, u), WorldBuilder.On(f, p.Lat, 2.5f + w)));
        }
        c.Root.AddChild(new MultiMeshInstance3D { Multimesh = _mm, MaterialOverride = Kit.Mat("pad"), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, SortingOffset = 2 }); Update(0);
    }
    public void Update(float dt)
    {
        if (_mm == null) return;
        for (int i = 0; i < _shown.Length; i++)
        {
            float t = _sim.PadTimers[i], want = t > 0 ? 0 : 1; if (_shown[i] == want) continue;
            _shown[i] = _shown[i] < 0 || want == 0 ? want : MathF.Min(1, _shown[i] + dt * 2.5f); float k = (float)_sim.Course.Pads[i].Kind;
            _mm.SetInstanceCustomData(i * 2, new(k, _shown[i], 0, i)); _mm.SetInstanceCustomData(i * 2 + 1, new(k, _shown[i], 1, i));
        }
    }
}
