using Godot;
namespace Sootline.Game;
/// <summary>Developer switches after "--": --race id, --class Rated, --players N, --shot file.png, --at seconds, --frames N --every seconds (a strip of shots), --fxdemo name (see FxDemo), --auto (computer drives player craft), --mode and --soak (see RaceStage). A switch may take several words.
/// --screen name opens one page with contents from a computer-played season (see ScreenDemo; an unknown name lists them), with --shot, --at seconds, --textscale 1.5 and --night 7. --walk plays through the menus by itself and reports (--events N, --party for the party part alone, --party 2, 3, 4 or all for whole nights with made-up pads, --party controls for keys, one hand, help and mouse).
/// --walk season --style rough plays a whole season (see WalkSeason), --walk duels and others prove one thing each (see WalkCases). --slot name gives a save folder, --real uses the player's own files. tools/walk.sh runs them all.
/// The shipped game ignores all of them unless the environment variable SOOTLINE_DEV is 1, because some write, replace or delete files.</summary>
public sealed class LaunchArgs
{
    readonly Dictionary<string, string> _v = [];
    /// <summary>Comfort settings for a staged race: --textscale 1.5, --safe colours, --calm for less flash and shake, --nosubs, --assist steer, brake or auto.</summary>
    public void Comfort()
    {
        Settings.TextScale = Num("textscale", Settings.TextScale); Settings.ColourSafe |= Has("safe"); if (Has("calm")) Settings.ReducedFlash = Settings.ReducedShake = true; if (Has("nosubs")) Settings.Subtitles = false;
        string help = Get("assist", ""); Settings.AssistSteer |= help.Contains("steer"); Settings.AssistBrake |= help.Contains("brake"); Settings.AutoAccelerate |= help.Contains("auto");
    }
    /// <summary>True in the editor's build, and in the shipped game only for our own tests.</summary>
    public static readonly bool Allowed = OS.IsDebugBuild() || System.Environment.GetEnvironmentVariable("SOOTLINE_DEV") == "1";
    /// <summary>A name that is safe to use for a folder: letters, digits, - and _ only. Anything else becomes d.</summary>
    public string Word(string k, string d) => Get(k, d) is { Length: <= 40 } s && s.All(ch => char.IsAsciiLetterOrDigit(ch) || ch is '-' or '_') ? s : d;
    public LaunchArgs(string[] a)
    {
        if (!Allowed) return;
        for (int i = 0; i < a.Length; i++)
            if (a[i].StartsWith("--")) { string k = a[i][2..], v = ""; while (i + 1 < a.Length && !a[i + 1].StartsWith("--")) v += (v == "" ? "" : " ") + a[++i]; _v[k] = v == "" ? "1" : v; }
    }
    public bool Has(string k) => _v.ContainsKey(k);
    public string Get(string k, string d) => _v.GetValueOrDefault(k, d);
    public float Num(string k, float d) => _v.TryGetValue(k, out var s) ? float.Parse(s, System.Globalization.CultureInfo.InvariantCulture) : d;
}
