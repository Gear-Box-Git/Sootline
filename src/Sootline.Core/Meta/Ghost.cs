using System.IO.Compression;
using System.Numerics;
namespace Sootline.Core;

public struct GhostPose { public Vector3 Pos, Fwd, Up; public bool Turbo, Shield, Airborne; }

/// <summary>A recorded run. Small enough to keep one per course and class: a three-minute race is a few tens of kilobytes.</summary>
public sealed class Ghost
{
    public const int SampleTicks = Tuning.TickRate / 20; public const float SampleTime = SampleTicks * Tuning.Dt;
    const uint Magic = 0x31474F53; const int MaxSamples = 20 * 60 * 30;
    public string CourseId { get; init; } = ""; public SpeedClass Class { get; init; } public float LapLength { get; init; } public int Laps { get; init; }
    public float Time { get; init; } public float BestLap { get; init; } public string PilotId { get; init; } = MetaRules.Seven; public string Paint { get; init; } = "yard";
    public GhostPose[] Samples { get; init; } = [];
    /// <summary>Race clock at every 100th sample and at the last. The sim's clock is a running float sum and drifts from 0.05 s steps, by a craft's length over a race.</summary>
    public float[] Marks { get; init; } = [];
    public const int MarkEvery = 100;
    float IndexAt(float clock)
    {
        if (Marks.Length < 2) return clock / SampleTime;
        int k = 0; while (k < Marks.Length - 2 && clock >= Marks[k + 1]) k++;
        int from = k * MarkEvery, to = Math.Min(from + MarkEvery, Samples.Length - 1);
        return MathF.Max(0, from + (clock - Marks[k]) / (Marks[k + 1] - Marks[k]) * (to - from));
    }
    /// <summary>Race clock at a sample index, the other way round.</summary>
    public float ClockAt(float index)
    {
        if (Marks.Length < 2) return index * SampleTime;
        int k = Math.Clamp((int)index / MarkEvery, 0, Marks.Length - 2), from = k * MarkEvery, to = Math.Min(from + MarkEvery, Samples.Length - 1);
        return Marks[k] + (index - from) / Math.Max(1, to - from) * (Marks[k + 1] - Marks[k]);
    }
    public int Count => Samples.Length;
    /// <summary>False once the course has been reshaped, or for another course, class or lap count.</summary>
    public bool Fits(Course c, SpeedClass cls, int laps) => c.Id == CourseId && cls == Class && laps == Laps && MathF.Abs(c.LapLength - LapLength) < 1;

    /// <summary>Pose at a race clock. Returns false before the start or after the end. No allocation.</summary>
    public bool Sample(float clock, out GhostPose p)
    {
        p = default; if (!(clock >= 0) || Samples.Length == 0) return false;
        float t = IndexAt(clock); if (t > Samples.Length - 1) { p = Samples[^1]; return false; }
        int i = (int)t; ref var a = ref Samples[i]; ref var b = ref Samples[Math.Min(i + 1, Samples.Length - 1)]; float f = t - i;
        // A long jump between samples is a rescue, not travel.
        if (Vector3.DistanceSquared(a.Pos, b.Pos) > 30 * 30) { p = f < .5f ? a : b; return true; }
        p = a; p.Pos = Vector3.Lerp(a.Pos, b.Pos, f); p.Fwd = MathX.SafeNormalize(Vector3.Lerp(a.Fwd, b.Fwd, f), a.Fwd); p.Up = MathX.SafeNormalize(Vector3.Lerp(a.Up, b.Up, f), a.Up); return true;
    }

    // Position is kept in centimetres as the change of the change, direction as octahedral steps. Smooth driving is nearly all zeros.
    public byte[] ToBytes()
    {
        using var ms = new MemoryStream(); using (var z = new DeflateStream(ms, CompressionLevel.Optimal, true)) using (var w = new BinaryWriter(z))
        {
            w.Write(Magic); w.Write(CourseId); w.Write((byte)Class); w.Write(LapLength); w.Write(Laps); w.Write(Time); w.Write(BestLap); w.Write(PilotId); w.Write(Paint); w.Write(Samples.Length); w.Write(Marks.Length); foreach (float m in Marks) w.Write(m);
            Span<int> was = stackalloc int[7], step = stackalloc int[3], now = stackalloc int[7];
            foreach (var s in Samples)
            {
                now[0] = Cm(s.Pos.X); now[1] = Cm(s.Pos.Y); now[2] = Cm(s.Pos.Z); (now[3], now[4]) = Oct(s.Fwd, 2047); (now[5], now[6]) = Oct(s.Up, 511);
                for (int k = 0; k < 3; k++) { int d = now[k] - was[k]; Zig(w, d - step[k]); step[k] = d; }
                for (int k = 3; k < 7; k++) Zig(w, now[k] - was[k]);
                now.CopyTo(was); w.Write((byte)((s.Turbo ? 1 : 0) | (s.Shield ? 2 : 0) | (s.Airborne ? 4 : 0)));
            }
        }
        return ms.ToArray();
    }
    /// <summary>Null for anything damaged or foreign. A ghost is never worth a crash.</summary>
    public static Ghost? FromBytes(byte[] data)
    {
        try
        {
            using var z = new DeflateStream(new MemoryStream(data), CompressionMode.Decompress); using var r = new BinaryReader(z);
            if (r.ReadUInt32() != Magic) return null;
            string course = r.ReadString(); var cls = (SpeedClass)r.ReadByte(); float len = r.ReadSingle(); int laps = r.ReadInt32(); float time = r.ReadSingle(), lap = r.ReadSingle(); string pilot = r.ReadString(), paint = r.ReadString(); int n = r.ReadInt32(), nm = r.ReadInt32();
            if (n is < 0 or > MaxSamples || !Enum.IsDefined(cls) || !float.IsFinite(time) || nm < 0 || nm > n / MarkEvery + 2) return null;
            var marks = new float[nm]; for (int i = 0; i < nm; i++) { marks[i] = r.ReadSingle(); if (!float.IsFinite(marks[i]) || i > 0 && marks[i] <= marks[i - 1]) return null; }
            var a = new GhostPose[n]; Span<int> v = stackalloc int[7], step = stackalloc int[3];
            for (int i = 0; i < n; i++)
            {
                for (int k = 0; k < 3; k++) { step[k] += Zag(r); v[k] += step[k]; }
                for (int k = 3; k < 7; k++) v[k] += Zag(r);
                byte f = r.ReadByte();
                a[i] = new() { Pos = new(v[0] * .01f, v[1] * .01f, v[2] * .01f), Fwd = Unoct(v[3], v[4], 2047), Up = Unoct(v[5], v[6], 511), Turbo = (f & 1) != 0, Shield = (f & 2) != 0, Airborne = (f & 4) != 0 };
            }
            return new() { CourseId = course, Class = cls, LapLength = len, Laps = laps, Time = time, BestLap = lap, PilotId = pilot, Paint = paint, Marks = marks, Samples = a };
        }
        catch (Exception e) when (e is IOException or InvalidDataException or FormatException or ArgumentException or OverflowException) { return null; }
    }
    static int Cm(float v) => (int)MathF.Round(Math.Clamp(v, -1e6f, 1e6f) * 100);
    static void Zig(BinaryWriter w, int v) => w.Write7BitEncodedInt((v << 1) ^ (v >> 31));
    static int Zag(BinaryReader r) { uint u = (uint)r.Read7BitEncodedInt(); return (int)(u >> 1) ^ -(int)(u & 1); }
    static (int, int) Oct(Vector3 n, int q)
    {
        float s = MathF.Abs(n.X) + MathF.Abs(n.Y) + MathF.Abs(n.Z); if (!(s > 1e-6f)) return (0, 0); n /= s;
        float x = n.X, y = n.Z; if (n.Y < 0) { x = (1 - MathF.Abs(n.Z)) * (n.X >= 0 ? 1 : -1); y = (1 - MathF.Abs(n.X)) * (n.Z >= 0 ? 1 : -1); }
        return ((int)MathF.Round(x * q), (int)MathF.Round(y * q));
    }
    static Vector3 Unoct(int a, int b, int q)
    {
        float x = a / (float)q, z = b / (float)q, y = 1 - MathF.Abs(x) - MathF.Abs(z);
        if (y < 0) { float ox = x; x = (1 - MathF.Abs(z)) * (ox >= 0 ? 1 : -1); z = (1 - MathF.Abs(ox)) * (z >= 0 ? 1 : -1); }
        return MathX.SafeNormalize(new(x, y, z), Vector3.UnitY);
    }
}

/// <summary>How far round a ghost was at each moment, so a live run can be compared with it at the same spot on the road.</summary>
public sealed class GhostPace
{
    readonly Ghost _g; readonly double[] _far;
    public GhostPace(Ghost ghost, Course course)
    {
        _g = ghost; _far = new double[ghost.Count]; var main = course.Main; float s = course.GridSlot(0).s; double far = main.Closed ? s - main.Length : s - 90;
        for (int i = 0; i < _far.Length; i++)
        {
            float now = On(course, ghost.Samples[i].Pos, s); far += main.Closed ? MathX.LoopDelta(s, now, main.Length) : now - s; s = now;
            _far[i] = i > 0 ? Math.Max(_far[i - 1], far) : far; // rescues step back; the comparison should not
        }
    }
    /// <summary>Main-road distance of a point the way the race counts it: along a side road while the craft is on one.</summary>
    static float On(Course course, Vector3 p, float hint)
    {
        var main = course.Main; float s = main.Project(p, hint); var f = main.At(s); if (MathF.Abs(Vector3.Dot(p - f.Pos, f.Right)) < f.Half - Tuning.CraftRadius * .5f && MathF.Abs(Vector3.Dot(p - f.Pos, f.Up)) < 6) return s;
        foreach (var r in course.Routes)
        {
            float rel = main.Closed ? MathX.LoopDelta(r.MainStart, hint, main.Length) : hint - r.MainStart; if (r.IsMain || rel < -20 || rel > r.MainEnd - r.MainStart + 20) continue;
            float b = r.Project(p, r.FromMain(r.MainStart + rel)); if (b <= 0 || b >= r.Length) continue;
            var g = r.At(b); if (MathF.Abs(Vector3.Dot(p - g.Pos, g.Right)) < g.Half + 1) return r.ToMain(b);
        }
        return s;
    }
    /// <summary>Race clock at which the ghost had come this far (Craft.Progress), or its finishing time beyond the end.</summary>
    public float ClockAt(double progress)
    {
        int n = _far.Length; if (n == 0 || progress >= _far[n - 1]) return _g.Time;
        int lo = 0, hi = n - 1; while (hi - lo > 1) { int m = (lo + hi) / 2; if (_far[m] <= progress) lo = m; else hi = m; }
        double span = _far[hi] - _far[lo]; return _g.ClockAt(lo + (span > 1e-6 ? (float)Math.Clamp((progress - _far[lo]) / span, 0, 1) : 0));
    }
}

/// <summary>Records one craft at 20 Hz. Call Tick after every RaceSim.Tick, then Finish once the craft is home.</summary>
public sealed class GhostRecorder(int craft)
{
    readonly List<GhostPose> _s = new(4096); readonly List<float> _marks = []; int _tick; float _latest;
    public void Tick(RaceSim sim)
    {
        if (!sim.Started) return; var c = sim.Craft[craft]; if (c.Finished && _s.Count > 0 && _s.Count * Ghost.SampleTime > c.FinishTime + Ghost.SampleTime) return;
        if (_tick++ % Ghost.SampleTicks != 0) return;
        _latest = sim.Clock; if (_s.Count % Ghost.MarkEvery == 0) _marks.Add(_latest);
        _s.Add(new() { Pos = c.Pos, Fwd = c.Fwd, Up = c.Up, Turbo = c.TurboOn, Shield = c.ShieldUp, Airborne = c.Airborne });
    }
    /// <summary>Null if the craft did not finish.</summary>
    public Ghost? Finish(RaceSim sim, string paint = "yard")
    {
        var c = sim.Craft[craft]; if (!c.Finished) return null;
        return new() { CourseId = sim.Course.Id, Class = sim.Config.Class, LapLength = sim.Course.LapLength, Laps = sim.Laps, Time = c.FinishTime, BestLap = float.IsFinite(c.BestLap) ? c.BestLap : c.FinishTime, PilotId = c.PilotId, Paint = paint, Marks = (_s.Count - 1) % Ghost.MarkEvery == 0 ? [.. _marks] : [.. _marks, _latest], Samples = [.. _s] };
    }
}
