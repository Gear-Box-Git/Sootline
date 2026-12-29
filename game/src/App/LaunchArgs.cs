namespace Sootline.Game;
/// <summary>Developer switches after "--": --race id, --class Rated, --players N, --shot file.png, --at seconds, --frames N --every seconds (a strip of shots), --fxdemo name (see FxDemo), --auto (computer drives player craft), --mode and --soak (see RaceStage). A switch may take several words.</summary>
public sealed class LaunchArgs
{
    readonly Dictionary<string, string> _v = [];
    public LaunchArgs(string[] a)
    {
        for (int i = 0; i < a.Length; i++)
            if (a[i].StartsWith("--")) { string k = a[i][2..], v = ""; while (i + 1 < a.Length && !a[i + 1].StartsWith("--")) v += (v == "" ? "" : " ") + a[++i]; _v[k] = v == "" ? "1" : v; }
    }
    public bool Has(string k) => _v.ContainsKey(k);
    public string Get(string k, string d) => _v.GetValueOrDefault(k, d);
    public float Num(string k, float d) => _v.TryGetValue(k, out var s) ? float.Parse(s, System.Globalization.CultureInfo.InvariantCulture) : d;
}
