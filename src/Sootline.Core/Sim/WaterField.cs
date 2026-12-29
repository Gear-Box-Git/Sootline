using System.Numerics;
using System.Runtime.CompilerServices;
namespace Sootline.Core;

/// <summary>
/// The Sump's surface: a small natural swell plus a persistent grid that craft carve. One field serves physics and
/// every camera, so all players see and feel the same water.
/// Fresh wake is tall and settles in about 20 seconds to a residue. Residue stays all race and builds with each lap,
/// so the leader meets the calmest water and the pack behind meets ramps.
/// </summary>
public sealed class WaterField
{
    public const int N = 1024;
    public readonly float Cell; public readonly Vector2 Origin; public readonly float BaseY;
    /// <summary>Metres of displacement relative to swell. Row-major [z*N+x]. Upload this to the GPU.</summary>
    public readonly float[] Total = new float[N * N];
    readonly float[] _fresh = new float[N * N], _keep = new float[N * N];
    readonly float _swellBase; public float SwellAmp { get; private set; }
    int _slice; const int Slices = 32;
    public struct Wall { public Vector2 Pos, Dir; public float Age; public int Owner; public bool Spent; }
    public readonly List<Wall> Walls = [];

    /// <summary>Swell: direction x,z, wavelength, share of SwellAmp. The shader uses the same table.</summary>
    public static readonly Vector4[] Swells = [new(.86f, .51f, 96f, .46f), new(-.42f, .91f, 61f, .28f), new(.31f, -.95f, 37f, .17f), new(-.97f, -.24f, 23f, .09f)];

    public WaterField(WaterSpec spec)
    {
        Cell = spec.Size / N; Origin = spec.Centre - new Vector2(spec.Size * .5f); BaseY = spec.BaseY; _swellBase = .55f * spec.Swell; SwellAmp = _swellBase;
    }

    /// <summary>Label for the HUD: 0 calm, 1 building, 2 heavy.</summary>
    public int SwellLevel { get; private set; }
    public void SetLeaderLap(int lap) { SwellAmp = _swellBase * (1f + .55f * Math.Max(0, lap - 1)); SwellLevel = Math.Clamp(lap - 1, 0, 2); }

    public static float Swell(float x, float z, float t, float amp)
    {
        float h = 0;
        foreach (var w in Swells)
        {
            float k = MathX.Tau / w.Z;
            h += w.W * MathF.Sin((x * w.X + z * w.Y) * k - MathF.Sqrt(9.8f * k) * t);
        }
        return h * amp;
    }

    public float WallHeight(float x, float z)
    {
        float h = 0;
        foreach (var w in Walls)
        {
            float dx = x - w.Pos.X, dz = z - w.Pos.Y;
            float along = dx * w.Dir.X + dz * w.Dir.Y, across = dx * -w.Dir.Y + dz * w.Dir.X;
            if (MathF.Abs(along) > Tuning.WallThickness * 3 || MathF.Abs(across) > Tuning.WallHalfWidth * 1.5f) continue;
            h = MathF.Max(h, WallAmp(w) * MathF.Exp(-along * along / (Tuning.WallThickness * Tuning.WallThickness)) * (1 - MathX.SmoothStep(Tuning.WallHalfWidth * .6f, Tuning.WallHalfWidth * 1.5f, MathF.Abs(across))));
        }
        return h;
    }
    /// <summary>Current crest height. A wall that has stopped someone sags into a ramp.</summary>
    public static float WallAmp(in Wall w) => Tuning.WallHeight * (w.Spent ? .55f : 1f) * MathX.SmoothStep(0, .28f, w.Age) * (1 - MathX.SmoothStep(Tuning.WallLife * .55f, Tuning.WallLife, w.Age));

    public float Grid(float x, float z)
    {
        float fx = (x - Origin.X) / Cell - .5f, fz = (z - Origin.Y) / Cell - .5f;
        int ix = (int)MathF.Floor(fx), iz = (int)MathF.Floor(fz);
        if (ix < 0 || iz < 0 || ix >= N - 1 || iz >= N - 1) return 0;
        fx -= ix; fz -= iz; int i = iz * N + ix;
        return (Total[i] * (1 - fx) + Total[i + 1] * fx) * (1 - fz) + (Total[i + N] * (1 - fx) + Total[i + N + 1] * fx) * fz;
    }
    /// <summary>Surface height in world Y. Combined wave size is capped to keep it fair.</summary>
    public float Height(float x, float z, float t)
    {
        float g = Grid(x, z) + Swell(x, z, t, SwellAmp);
        float cap = Tuning.WaveCap;
        g = cap * MathF.Tanh(g / cap);
        return BaseY + g + WallHeight(x, z);
    }
    public Vector3 Normal(float x, float z, float t)
    {
        const float e = 1.6f;
        return Vector3.Normalize(new(Height(x - e, z, t) - Height(x + e, z, t), 2 * e, Height(x, z - e, t) - Height(x, z + e, t)));
    }

    /// <summary>Carves a V wake behind a craft touching the water. Call each tick; strength scales with distance moved.</summary>
    public void StampWake(Vector3 pos, Vector3 vel, float dt)
    {
        var v = new Vector2(vel.X, vel.Z); float sp = v.Length();
        if (sp < 12) return;
        var d = v / sp; var side = new Vector2(-d.Y, d.X);
        // Ridges are broken into humps along the path, so crossing or following them gives ramps.
        float phase = (pos.X * d.X + pos.Z * d.Y) * (MathX.Tau / 46f);
        float hump = .55f + .45f * MathF.Sin(phase);
        float amt = MathF.Min(1.25f, sp / 70f) * sp * dt / 6f * 1.35f;
        var c = new Vector2(pos.X, pos.Z) - d * 4f;
        Splat(c + side * 5.2f, 3.4f, amt * hump); Splat(c - side * 5.2f, 3.4f, amt * hump); Splat(c, 2.8f, -amt * .55f);
    }
    public void Splat(Vector2 p, float radius, float amount)
    {
        float r2 = radius * radius * 2.6f; float reach = radius * 2.4f;
        int x0 = Math.Max(0, (int)((p.X - reach - Origin.X) / Cell)), x1 = Math.Min(N - 1, (int)((p.X + reach - Origin.X) / Cell) + 1);
        int z0 = Math.Max(0, (int)((p.Y - reach - Origin.Y) / Cell)), z1 = Math.Min(N - 1, (int)((p.Y + reach - Origin.Y) / Cell) + 1);
        const float cap = Tuning.WakeCap;
        for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++)
            {
                float dx = Origin.X + (x + .5f) * Cell - p.X, dz = Origin.Y + (z + .5f) * Cell - p.Y;
                float g = MathF.Exp(-(dx * dx + dz * dz) / r2);
                if (g < .02f) continue;
                int i = z * N + x;
                float a = amount * g, room = Math.Clamp(1 - MathF.Sign(a) * Total[i] / cap, 0, 1);
                _fresh[i] += a * .62f * room; _keep[i] += a * .38f * room;
                Total[i] = _fresh[i] + _keep[i];
            }
    }

    public void AddWall(Vector3 pos, Vector3 fwd, int owner)
    {
        var d = Vector2.Normalize(new(fwd.X, fwd.Z));
        if (Walls.Count >= 8) Walls.RemoveAt(0);
        Walls.Add(new Wall { Pos = new Vector2(pos.X, pos.Z) - d * 9f, Dir = d, Owner = owner });
    }

    /// <summary>Settles fresh wake a slice at a time, so cost is flat every tick.</summary>
    public void Step(float dt)
    {
        for (int i = Walls.Count - 1; i >= 0; i--) { var w = Walls[i]; w.Age += dt; if (w.Age > Tuning.WallLife) Walls.RemoveAt(i); else Walls[i] = w; }
        float k = MathF.Exp(-dt * Slices / 9f), kk = MathF.Exp(-dt * Slices / 400f);
        int a = N * N / Slices * _slice, len = N * N / Slices; _slice = (_slice + 1) % Slices;
        var f = _fresh.AsSpan(a, len); var r = _keep.AsSpan(a, len); var t = Total.AsSpan(a, len);
        int w8 = Vector<float>.Count; var vk = new Vector<float>(k); var vkk = new Vector<float>(kk);
        for (int i = 0; i < len; i += w8)
        {
            var vf = new Vector<float>(f[i..]) * vk; var vr = new Vector<float>(r[i..]) * vkk;
            vf.CopyTo(f[i..]); vr.CopyTo(r[i..]); (vf + vr).CopyTo(t[i..]);
        }
    }
}
