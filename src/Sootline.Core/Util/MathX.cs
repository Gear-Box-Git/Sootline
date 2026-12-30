using System.Numerics;
namespace Sootline.Core;

public static class MathX
{
    public const float Tau = MathF.PI * 2f;
    public static float Clamp01(float v) => Math.Clamp(v, 0f, 1f);
    public static float Lerp(float a, float b, float t) => a + (b - a) * t;
    /// <summary>Frame-rate independent exponential approach.</summary>
    public static float Damp(float a, float b, float rate, float dt) => Lerp(a, b, 1f - MathF.Exp(-rate * dt));
    public static Vector3 Damp(Vector3 a, Vector3 b, float rate, float dt) => Vector3.Lerp(a, b, 1f - MathF.Exp(-rate * dt));
    public static float MoveToward(float a, float b, float step) => MathF.Abs(b - a) <= step ? b : a + MathF.Sign(b - a) * step;
    public static float SmoothStep(float a, float b, float x)
    {
        float t = Clamp01((x - a) / (b - a));
        return t * t * (3f - 2f * t);
    }
    public static Vector3 SafeNormalize(Vector3 v, Vector3 fallback)
    {
        float l = v.LengthSquared();
        return l > 1e-10f && float.IsFinite(l) ? v / MathF.Sqrt(l) : fallback;
    }
    /// <summary>Removes the component of v along unit n.</summary>
    public static Vector3 Flatten(Vector3 v, Vector3 n) => v - n * Vector3.Dot(v, n);
    public static Vector3 Rotate(Vector3 v, Vector3 axis, float angle) => Vector3.Transform(v, Quaternion.CreateFromAxisAngle(axis, angle));
    public static float Wrap(float v, float len)
    {
        v %= len;
        return v < 0 ? v + len : v;
    }
    /// <summary>Signed shortest difference b-a on a loop of length len.</summary>
    public static float LoopDelta(float a, float b, float len)
    {
        float d = (b - a) % len;
        if (d > len * .5f) d -= len;
        if (d < -len * .5f) d += len;
        return d;
    }
}

/// <summary>Small deterministic generator. The simulation must never use System.Random or wall-clock time.</summary>
public sealed class Rng
{
    ulong _s;
    public void Sync(StateIo io) => io.L(ref _s);
    public Rng(ulong seed) => Reset(seed);
    /// <summary>Starts over as if newly made with this seed.</summary>
    public void Reset(ulong seed) { _s = seed * 0x9E3779B97F4A7C15UL + 0xD1B54A32D192ED03UL; if (_s == 0) _s = 1; NextUlong(); NextUlong(); }
    public ulong NextUlong()
    {
        _s ^= _s >> 12; _s ^= _s << 25; _s ^= _s >> 27;
        return _s * 0x2545F4914F6CDD1DUL;
    }
    public float Next() => (NextUlong() >> 40) / (float)(1 << 24);
    public float Range(float a, float b) => a + (b - a) * Next();
    public int Int(int maxExclusive) => (int)(NextUlong() % (ulong)maxExclusive);
    public bool Chance(float p) => Next() < p;
    public float Gauss()
    {
        float u = MathF.Max(1e-7f, Next()), v = Next();
        return MathF.Sqrt(-2f * MathF.Log(u)) * MathF.Cos(MathX.Tau * v);
    }
}
