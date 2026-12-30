using System.Net;
namespace Sootline.Net;

/// <summary>
/// Where a game is, in fourteen letters that can be read out over the phone: address, port, a key, and a check that catches a wrong letter.
/// The letters I, L, O and U are not used. I and L are read as 1 and O as 0.
/// </summary>
public readonly record struct JoinCode(IPAddress Address, int Port, ushort Key)
{
    const string Letters = "0123456789ABCDEFGHJKMNPQRSTVWXYZ"; const int Size = 14;
    public IPEndPoint EndPoint => new(Address, Port);
    static uint Check(ulong v) { uint h = 2166136261; for (int i = 0; i < 8; i++) h = (h ^ (byte)(v >> i * 8)) * 16777619; return (h ^ h >> 15) & 63; }
    // Neighbouring addresses would give nearly the same letters, so the value is stirred first. That hides nothing, it only helps the ear.
    const ulong Stir = 0x9E3779B97F4A7C15, Back = 0xF1DE83E19937733D;
    public override string ToString()
    {
        var b = Address.GetAddressBytes(); ulong v = (ulong)b[0] << 56 | (ulong)b[1] << 48 | (ulong)b[2] << 40 | (ulong)b[3] << 32 | (ulong)(ushort)Port << 16 | Key; uint c = Check(v); v *= Stir; v ^= v >> 32;
        var s = new char[Size + 2]; UInt128 all = (UInt128)v << 6 | c; for (int i = Size - 1, at = s.Length - 1; i >= 0; i--) { s[at--] = Letters[(int)(uint)(all & 31)]; all >>= 5; if (i is 5 or 9) s[at--] = '-'; } return new(s);
    }
    public static bool TryParse(string? text, out JoinCode code)
    {
        code = default; UInt128 all = 0; int n = 0;
        foreach (char ch in text ?? "") { char c = char.ToUpperInvariant(ch); if (c is '-' or ' ' or '.') continue; c = c switch { 'I' or 'L' => '1', 'O' => '0', _ => c }; int k = Letters.IndexOf(c); if (k < 0 || ++n > Size) return false; all = all << 5 | (uint)k; }
        if (n != Size) return false; uint check = (uint)(all & 63); ulong v = (ulong)(all >> 6); v ^= v >> 32; v *= Back; if (Check(v) != check) return false;
        code = new(new IPAddress([(byte)(v >> 56), (byte)(v >> 48), (byte)(v >> 40), (byte)(v >> 32)]), (int)(v >> 16 & 0xFFFF), (ushort)v); return code.Port != 0;
    }
    /// <summary>A plain address such as 192.168.1.20 or 192.168.1.20:47624, for networks that do not pass the search on.</summary>
    public static bool TryAddress(string? text, out IPEndPoint at)
    {
        at = null!; var p = (text ?? "").Trim().Split(':'); if (p.Length > 2 || p[0].Count(c => c == '.') != 3 || !IPAddress.TryParse(p[0], out var a)) return false; int port = LanFinder.Ports[0]; if (p.Length == 2 && (!int.TryParse(p[1], out port) || port is < 1 or > 65535)) return false; at = new(a, port); return true;
    }
}
