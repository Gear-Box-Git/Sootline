using System.Numerics;
namespace Sootline.Core;

public enum Place : byte { Stacks, Works, Sump, Haul }
public enum SpeedClass : byte { Rated, Overdue, Unsafe, Unlicensed }
/// <summary>Road has solid ground and walls. Water uses the wave field and soft edges. Gap has no ground (a jump).</summary>
public enum SurfaceKind : byte { Road, Water, Gap }

/// <summary>Cross-section of the course at one distance. Right = positive lateral.</summary>
public struct TrackFrame
{
    public Vector3 Pos, Fwd, Up, Right;
    public float Half;
    /// <summary>Signed 1/radius. Positive bends right.</summary>
    public float Curvature;
    public SurfaceKind Kind;
    public Place Zone;
}

/// <summary>A drivable ribbon sampled at even arc length. The main route defines race progress; branches rejoin it.</summary>
public sealed class Route
{
    public const float Step = 4f;
    public required int Id { get; init; }
    public required string Name { get; init; }
    public required bool Closed { get; init; }
    public required TrackFrame[] Samples { get; init; }
    public required float Length { get; init; }
    public float SampleStep => Length / (Closed ? Samples.Length : Samples.Length - 1);
    /// <summary>For a branch, the main-route distances where it leaves and rejoins. MainEnd may exceed the lap length.</summary>
    public float MainStart { get; init; }
    public float MainEnd { get; init; }
    /// <summary>Branch distances where its ribbon has fully left the main road and where it first touches it again, with the main-route distances there.</summary>
    public float JoinIn { get; init; }
    public float JoinOut { get; init; }
    public float MainIn { get; init; }
    public float MainOut { get; init; }
    public SpeedClass MinClass { get; init; }
    public bool IsMain => Id == 0;

    public TrackFrame At(float s)
    {
        int n = Samples.Length;
        float f;
        int i, j;
        if (Closed)
        {
            f = MathX.Wrap(s, Length) / SampleStep;
            i = (int)f; f -= i; i %= n; j = (i + 1) % n;
        }
        else
        {
            f = Math.Clamp(s, 0, Length) / SampleStep;
            i = Math.Min((int)f, n - 2); f -= i; j = i + 1;
        }
        ref readonly var a = ref Samples[i];
        ref readonly var b = ref Samples[j];
        TrackFrame r;
        r.Fwd = Vector3.Normalize(Vector3.Lerp(a.Fwd, b.Fwd, f));
        r.Up = Vector3.Normalize(MathX.Flatten(Vector3.Lerp(a.Up, b.Up, f), r.Fwd));
        r.Right = Vector3.Cross(r.Fwd, r.Up);
        // Hermite keeps the surface smooth between samples, so fast craft do not feel facets.
        float h = SampleStep, f2 = f * f, f3 = f2 * f;
        r.Pos = a.Pos * (2 * f3 - 3 * f2 + 1) + b.Pos * (3 * f2 - 2 * f3) + a.Fwd * (h * (f3 - 2 * f2 + f)) + b.Fwd * (h * (f3 - f2));
        if (!Closed && (s < 0 || s > Length)) r.Pos += r.Fwd * (s < 0 ? s : s - Length);
        r.Half = MathX.Lerp(a.Half, b.Half, f);
        r.Curvature = MathX.Lerp(a.Curvature, b.Curvature, f);
        r.Kind = a.Kind;
        r.Zone = a.Zone;
        return r;
    }

    /// <summary>Distance along the route nearest to p, searching locally from hint.</summary>
    public float Project(Vector3 p, float hint)
    {
        float s = hint;
        for (int k = 0; k < 4; k++)
        {
            var f = At(s);
            var d = p - f.Pos;
            float along = Vector3.Dot(d, f.Fwd);
            float denom = Math.Clamp(1f - Vector3.Dot(d, f.Right) * f.Curvature, .35f, 2.5f);
            float ds = Math.Clamp(along / denom, -30f, 30f);
            s += ds;
            if (MathF.Abs(ds) < .005f) break;
        }
        return Closed ? MathX.Wrap(s, Length) : s;
    }

    /// <summary>Global nearest search. Only for spawning and tools.</summary>
    public float ProjectGlobal(Vector3 p)
    {
        int best = 0; float bd = float.MaxValue;
        for (int i = 0; i < Samples.Length; i++)
        {
            float d = Vector3.DistanceSquared(p, Samples[i].Pos);
            if (d < bd) { bd = d; best = i; }
        }
        return Project(p, best * SampleStep);
    }

    /// <summary>Converts distance on this route to distance on the main route. Joins map metre for metre, so changing over never jumps the race order.</summary>
    public float ToMain(float s) => IsMain ? s : s < JoinIn ? Map(s, 0, JoinIn, MainStart, MainIn) : s <= JoinOut ? Map(s, JoinIn, JoinOut, MainIn, MainOut) : Map(s, JoinOut, Length, MainOut, MainEnd);
    /// <summary>Inverse of ToMain.</summary>
    public float FromMain(float m) => IsMain ? m : m < MainIn ? Map(m, MainStart, MainIn, 0, JoinIn) : m <= MainOut ? Map(m, MainIn, MainOut, JoinIn, JoinOut) : Map(m, MainOut, MainEnd, JoinOut, Length);
    static float Map(float v, float a, float b, float c, float d) => c + MathX.Clamp01((v - a) / MathF.Max(.01f, b - a)) * (d - c);
}
/// <summary>A rounded corner of an alternate route, in world metres.</summary>
public readonly record struct Turn(float X, float Z, float Y, float R = 200);
