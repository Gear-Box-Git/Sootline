using System.Numerics;
using System.Runtime.CompilerServices;
namespace Sootline.Core;

/// <summary>
/// The Sump's surface: a small natural swell plus a persistent grid that craft carve. One field serves physics and
/// every camera, so all players see and feel the same water.
/// Each pass leaves two marks. A fresh wake shows at once and settles in about 9 s. A deep share spreads wide, surfaces
/// slowly and stays all race as long rollers. So the leader meets only settled water, the pack meets that plus fresh
/// wake, and every lap is bigger than the last: a flat sea, then low hills, then hills that hide the road ahead.
/// Roller crests sit at fixed distances along the course. Every pass pulls the water a share of the way toward the same
/// full-grown hills, so many passes make them taller but never steeper, sharper or noisier.
/// </summary>
public sealed partial class WaterField
{
    public const int N = 1024;
    public readonly float Cell; public readonly Vector2 Origin; public readonly float BaseY;
    /// <summary>Metres of displacement relative to swell. Row-major [z*N+x]. Upload this to the GPU.</summary>
    public readonly float[] Total;
    /// <summary>Foam cover 0..1 for the renderer. Never read by physics.</summary>
    public readonly float[] Foam;
    readonly float[] _fresh, _keep, _deep;
    readonly float _swellBase; float _swellTo; public float SwellAmp { get; private set; }
    float[]? _laid;
    int _slice; const int Slices = 32;
    public struct Wall { public Vector2 Pos, Dir; public float Age; public int Owner; public bool Spent; public float SpentAge; }
    public readonly List<Wall> Walls = [];

    /// <summary>Swell: direction x,z, wavelength, share of SwellAmp. The shader uses the same table.</summary>
    public static readonly Vector4[] Swells = [new(.86f, .51f, 142f, .46f), new(-.42f, .91f, 91f, .28f), new(.31f, -.95f, 57f, .17f), new(-.97f, -.24f, 34f, .09f)];

    public WaterField(WaterSpec spec) : this(spec, null) { }
    /// <summary>With a lender this field looks at the lender's grid and never writes to it. It has walls and a swell of its own.</summary>
    WaterField(WaterSpec spec, WaterField? lender)
    {
        _borrowed = lender != null; Total = lender?.Total ?? new float[N * N]; Foam = lender?.Foam ?? new float[N * N]; _fresh = lender?._fresh ?? new float[N * N]; _keep = lender?._keep ?? new float[N * N]; _deep = lender?._deep ?? new float[N * N];
        Cell = spec.Size / N; Origin = spec.Centre - new Vector2(spec.Size * .5f); BaseY = spec.BaseY; _swellBase = Tuning.SwellBase * spec.Swell; SwellAmp = _swellTo = _swellBase;
    }

    /// <summary>The sea as it was before the start: smooth, or with the hills that earlier traffic left (Lay).</summary>
    public void Reset()
    {
        Walls.Clear(); if (_borrowed) { _slice = 0; SwellAmp = _swellTo = _swellBase; SwellLevel = 0; return; }
        Array.Clear(Foam); Array.Clear(_fresh); _slice = 0; SwellAmp = _swellTo = _swellBase; SwellLevel = 0;
        foreach (var a in (float[][])[Total, _keep, _deep]) if (_laid != null) Array.Copy(_laid, a, a.Length); else Array.Clear(a);
    }
    /// <summary>Keeps the rollers stamped so far as this sea's starting state.</summary>
    public void Lay() { if (_borrowed) return; _laid = (float[])_deep.Clone(); Reset(); }

    /// <summary>Forgets every hill, for pictures of a quiet sea.</summary>
    public void Calm() { _laid = null; Reset(); }

    /// <summary>Label for the HUD: 0 calm, 1 building, 2 heavy.</summary>
    public int SwellLevel { get; private set; }
    /// <summary>The natural swell grows with the race. It eases to its new size, so no craft is ever lifted by a step.</summary>
    public void SetLeaderLap(int lap) { _swellTo = _swellBase * (1f + Tuning.SwellPerLap * Math.Clamp(lap - 1, 0, 2)); SwellLevel = Math.Clamp(lap - 1, 0, 2); }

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

    /// <summary>Height of the water walls alone. The crest is widest in the middle and falls away at both ends.</summary>
    public float WallHeight(float x, float z)
    {
        float h = 0;
        foreach (var w in Walls)
        {
            float dx = x - w.Pos.X, dz = z - w.Pos.Y;
            float along = dx * w.Dir.X + dz * w.Dir.Y, across = dx * -w.Dir.Y + dz * w.Dir.X, th = WallThick(w);
            if (MathF.Abs(along) > th * 3 || MathF.Abs(across) > Tuning.WallHalfWidth * 1.5f) continue;
            h = MathF.Max(h, WallAmp(w) * Crest(w, across) * MathF.Exp(-along * along / (th * th)) * (1 - MathX.SmoothStep(Tuning.WallHalfWidth * .6f, Tuning.WallHalfWidth * 1.5f, MathF.Abs(across))));
        }
        return h;
    }
    /// <summary>Current crest height. A wall that has stopped someone sags into a ramp.</summary>
    public static float WallAmp(in Wall w) => MathX.Lerp(Tuning.WallHeight, Tuning.RampHeight, Sag(w)) * MathX.SmoothStep(0, .28f, w.Age) * (1 - MathX.SmoothStep(Tuning.WallLife * .55f, Tuning.WallLife, w.Age));
    /// <summary>Current half thickness along the direction of travel. It spreads as the wall sags, which makes the ramp gentle.</summary>
    public static float WallThick(in Wall w) => MathX.Lerp(Tuning.WallThickness, Tuning.RampThickness, Sag(w));
    /// <summary>Uneven crest line, so a wall reads as water. Differs for each wall and matches the shader.</summary>
    static float Crest(in Wall w, float across) => 1 + .1f * MathF.Sin(across * .47f + w.Pos.X) + .05f * MathF.Sin(across * 1.13f + w.Pos.Y);
    static float Sag(in Wall w) => w.Spent ? MathX.SmoothStep(0, .3f, w.SpentAge) : 0;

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
        return BaseY + Roll(x, z, t) + WallHeight(x, z);
    }
    /// <summary>The hills without anybody's wall, for the camera: a wall is something to look at, not to tip over with.</summary>
    public float Roll(float x, float z, float t) { float g = Grid(x, z) + Swell(x, z, t, SwellAmp); return Tuning.WaveCap * MathF.Tanh(g / Tuning.WaveCap); }
    public Vector3 Normal(float x, float z, float t)
    {
        const float e = 1.6f;
        return Vector3.Normalize(new(Height(x - e, z, t) - Height(x + e, z, t), 2 * e, Height(x, z - e, t) - Height(x, z + e, t)));
    }

    /// <summary>What a craft's skids feel: the surface averaged over its own length, so chop smaller than the craft never kicks it.</summary>
    public (float h, Vector3 n) Ride(Vector3 pos, Vector3 fwd, float t)
    {
        var f = new Vector2(fwd.X, fwd.Z); float l = f.Length(); f = l > .01f ? f / l : new(0, -1); var r = new Vector2(-f.Y, f.X);
        float x = pos.X, z = pos.Z; const float A = Tuning.RideReach, B = Tuning.RideReach * .7f;
        float c = Height(x, z, t), a = Height(x + f.X * A, z + f.Y * A, t), b = Height(x - f.X * A, z - f.Y * A, t);
        float p = Height(x + r.X * B, z + r.Y * B, t), q = Height(x - r.X * B, z - r.Y * B, t);
        float sf = Math.Clamp((a - b) / (2 * A), -Tuning.RideSlope, Tuning.RideSlope), sr = Math.Clamp((p - q) / (2 * B), -Tuning.RideSlope, Tuning.RideSlope);
        return (c * .4f + (a + b) * .2f + (p + q) * .1f, Vector3.Normalize(new(-f.X * sf - r.X * sr, 1, -f.Y * sf - r.Y * sr)));
    }

    /// <summary>Roller shape along the course: +1 at a rounded crest, about -.6 in the long trough, zero on average.</summary>
    public static float Roller(float phase) => (MathF.Exp(1.1f * (MathF.Cos(phase) - 1)) - .441f) / .559f;

    /// <summary>
    /// A pass pulls the water toward the full-grown rollers of this place, far to both sides, so that hills span the
    /// course and not only the track of one craft. Call every few ticks with the metres covered since the last call.
    /// phase is the craft's place in the roller pattern, perMetre how fast that grows along its path, height the
    /// crests that wakes work toward here. The hills surface over DeepRise seconds.
    /// </summary>
    public void StampRoller(Vector2 at, Vector2 dir, float phase, float perMetre, float height, float metres, float take)
    {
        if (_borrowed) return;
        const float A = Tuning.RollerBlur, W = Tuning.RollerWide, ReachA = A * 2, ReachW = W * 2, Reach = ReachW + 4;
        float k = take * metres / (A * 1.7724539f); if (!(k > 1e-5f)) return;
        int x0 = Math.Max(0, (int)((at.X - Reach - Origin.X) / Cell)), x1 = Math.Min(N - 1, (int)((at.X + Reach - Origin.X) / Cell) + 1);
        int z0 = Math.Max(0, (int)((at.Y - Reach - Origin.Y) / Cell)), z1 = Math.Min(N - 1, (int)((at.Y + Reach - Origin.Y) / Cell) + 1);
        for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++)
            {
                float dx = Origin.X + (x + .5f) * Cell - at.X, dz = Origin.Y + (z + .5f) * Cell - at.Y, along = dx * dir.X + dz * dir.Y;
                if (MathF.Abs(along) > ReachA) continue;
                float across = dx * -dir.Y + dz * dir.X; if (MathF.Abs(across) > ReachW) continue;
                float w = k * MathF.Exp(-along * along / (A * A) - across * across / (W * W)) * (1 - MathX.SmoothStep(ReachW * .8f, ReachW, MathF.Abs(across)));
                ref float q = ref _deep[z * N + x]; q += (Roller(phase + along * perMetre) * height - q) * MathF.Min(1, w);
            }
    }

    /// <summary>
    /// Carves the fresh wake of a craft touching the water. Call each tick. phase is the craft's place in the course's roller
    /// pattern in radians and set (0..1) how strong the pattern is there. Depth depends on metres covered, not on tick count.
    /// </summary>
    public void StampWake(Vector3 pos, Vector3 vel, float phase, float dt, float set = 1)
    {
        var v = new Vector2(vel.X, vel.Z); float sp = v.Length();
        if (sp < 12 || _borrowed) return;
        var d = v / sp; const float R = 4.6f, R2 = R * R * 2.6f, ReachA = 11f, Side = 5.2f, V2 = 9f, Wide2 = R2 * 3f, ReachC = 17f, Reach = 20f;
        // Total depth of one pass is spread over the splat's own length along the path.
        float amt = MathF.Min(1.25f, sp / 70f) * sp * dt / MathF.Sqrt(MathF.PI * R2), foam = MathF.Min(1f, sp / 60f) * sp * dt * .075f;
        float roll = Roller(phase) * set, fresh = amt * roll * Tuning.WakeFresh, vee = amt * Tuning.WakeVee;
        var c = new Vector2(pos.X, pos.Z) - d * 4f;
        int x0 = Math.Max(0, (int)((c.X - Reach - Origin.X) / Cell)), x1 = Math.Min(N - 1, (int)((c.X + Reach - Origin.X) / Cell) + 1);
        int z0 = Math.Max(0, (int)((c.Y - Reach - Origin.Y) / Cell)), z1 = Math.Min(N - 1, (int)((c.Y + Reach - Origin.Y) / Cell) + 1);
        for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++)
            {
                float dx = Origin.X + (x + .5f) * Cell - c.X, dz = Origin.Y + (z + .5f) * Cell - c.Y;
                float along = dx * d.X + dz * d.Y, across = MathF.Abs(dx * -d.Y + dz * d.X);
                if (MathF.Abs(along) > ReachA || across > ReachC) continue;
                float ga = MathF.Exp(-along * along / R2), wide = ga * MathF.Exp(-across * across / Wide2);
                float e = across - Side, ridge = ga * MathF.Exp(-e * e / V2), keel = ga * MathF.Exp(-across * across / V2);
                int i = z * N + x;
                _fresh[i] = Add(_fresh[i], fresh * wide + vee * (ridge - .8f * keel), Tuning.FreshCap);
                Total[i] = _fresh[i] + _keep[i];
                Foam[i] += (.85f - Foam[i]) * MathF.Min(1, foam * (MathF.Exp(-e * e / 3.5f) * ga + keel * .55f));
            }
        // Growth slows as it nears the cap, so a hundred passes are no taller than the rules allow.
        static float Add(float now, float a, float cap) => now + a * Math.Clamp(1 - MathF.Sign(a) * now / cap, 0, 1);
    }

    public void AddWall(Vector3 pos, Vector3 fwd, int owner)
    {
        var d = new Vector2(fwd.X, fwd.Z); float l = d.Length(); if (!(l > 1e-4f)) return; d /= l;
        if (Walls.Count >= 8) Walls.RemoveAt(0);
        Walls.Add(new Wall { Pos = new Vector2(pos.X, pos.Z) - d * 9f, Dir = d, Owner = owner });
    }

    /// <summary>Settles fresh wake and surfaces deep rollers a slice at a time, so cost is flat every tick.</summary>
    public void Step(float dt)
    {
        for (int i = Walls.Count - 1; i >= 0; i--)
        {
            var w = Walls[i]; w.Age += dt; if (w.Spent) w.SpentAge += dt;
            if (w.Age > Tuning.WallLife) Walls.RemoveAt(i); else Walls[i] = w;
        }
        SwellAmp = MathX.Damp(SwellAmp, _swellTo, .22f, dt);
        if (_borrowed) return;
        float ds = dt * Slices;
        var k = new Vector<float>(MathF.Exp(-ds / Tuning.FreshSettle));
        var up = new Vector<float>(1 - MathF.Exp(-ds / Tuning.DeepRise)); var kf = new Vector<float>(MathF.Exp(-ds / 5f));
        int a = N * N / Slices * _slice, len = N * N / Slices; _slice = (_slice + 1) % Slices;
        var f = _fresh.AsSpan(a, len); var r = _keep.AsSpan(a, len); var q = _deep.AsSpan(a, len); var t = Total.AsSpan(a, len); var o = Foam.AsSpan(a, len);
        for (int i = 0; i < len; i += Vector<float>.Count)
        {
            var vf = new Vector<float>(f[i..]) * k; var vq = new Vector<float>(q[i..]); var vr = new Vector<float>(r[i..]); vr += (vq - vr) * up;
            vf.CopyTo(f[i..]); vr.CopyTo(r[i..]); (vf + vr).CopyTo(t[i..]); (new Vector<float>(o[i..]) * kf).CopyTo(o[i..]);
        }
    }
}
