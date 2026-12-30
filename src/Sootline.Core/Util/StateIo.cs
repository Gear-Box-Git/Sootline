using System.Buffers.Binary;
using System.Numerics;
namespace Sootline.Core;

/// <summary>
/// Writes or reads plain values through one list of fields, so the two directions can never disagree. Bad data never throws and never reads past the
/// end: it sets Bad and leaves zeros, because the bytes may come from a stranger.
/// </summary>
public sealed class StateIo(int size = 8192)
{
    byte[] _b = new byte[size]; int _n, _end;
    public bool Reading { get; private set; }
    public bool Bad { get; private set; }
    public int Length => Reading ? _end : _n;
    public int Left => _end - _n;
    public ReadOnlySpan<byte> Bytes => _b.AsSpan(0, Length);
    public StateIo Write() { Reading = false; Bad = false; _n = _end = 0; return this; }
    /// <summary>Reads from a copy of these bytes.</summary>
    public StateIo Read(ReadOnlySpan<byte> from) { if (_b.Length < from.Length) _b = new byte[from.Length]; from.CopyTo(_b); return Again(from.Length); }
    /// <summary>Reads back what was just written.</summary>
    public StateIo Again() => Again(_n);
    StateIo Again(int n) { Reading = true; Bad = false; _n = 0; _end = n; return this; }
    Span<byte> Take(int n)
    {
        if (Reading) { if (Bad || _n + n > _end) { Bad = true; return default; } }
        else if (_n + n > _b.Length) Array.Resize(ref _b, Math.Max(_b.Length * 2, _n + n));
        var s = _b.AsSpan(_n, n); _n += n; return s;
    }
    /// <summary>The next n bytes as they are, or nothing when there are not that many.</summary>
    public ReadOnlySpan<byte> Raw(int n) => n < 0 ? Fail() : Take(n);
    ReadOnlySpan<byte> Fail() { Bad = true; return default; }
    public void Put(ReadOnlySpan<byte> s) => s.CopyTo(Take(s.Length));
    public void Y(ref byte v) { var s = Take(1); if (s.IsEmpty) v = 0; else if (Reading) v = s[0]; else s[0] = v; }
    public void B(ref bool v) { byte b = v ? (byte)1 : (byte)0; Y(ref b); v = b != 0; }
    public void H(ref ushort v) { var s = Take(2); if (s.IsEmpty) v = 0; else if (Reading) v = BinaryPrimitives.ReadUInt16LittleEndian(s); else BinaryPrimitives.WriteUInt16LittleEndian(s, v); }
    public void I(ref int v) { var s = Take(4); if (s.IsEmpty) v = 0; else if (Reading) v = BinaryPrimitives.ReadInt32LittleEndian(s); else BinaryPrimitives.WriteInt32LittleEndian(s, v); }
    public void L(ref ulong v) { var s = Take(8); if (s.IsEmpty) v = 0; else if (Reading) v = BinaryPrimitives.ReadUInt64LittleEndian(s); else BinaryPrimitives.WriteUInt64LittleEndian(s, v); }
    /// <summary>A small whole number, -128 to 127, in one byte.</summary>
    public void S(ref int v) { byte b = unchecked((byte)(sbyte)Math.Clamp(v, -128, 127)); Y(ref b); v = unchecked((sbyte)b); }
    public void F(ref float v) { int i = BitConverter.SingleToInt32Bits(v); I(ref i); v = BitConverter.Int32BitsToSingle(i); }
    public void D(ref double v) { ulong u = BitConverter.DoubleToUInt64Bits(v); L(ref u); v = BitConverter.UInt64BitsToDouble(u); }
    public void V(ref Vector3 v) { F(ref v.X); F(ref v.Y); F(ref v.Z); }
    public void V(ref Vector2 v) { F(ref v.X); F(ref v.Y); }
}
