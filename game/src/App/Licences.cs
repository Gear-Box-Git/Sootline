using System.Text;
using Godot;
namespace Sootline.Game;

/// <summary>
/// Every licence text this download has to carry. The credits page shows them, and tools/export.sh has the game write the same texts into the
/// licences folder of the zip (--licences folder), so the two cannot differ. Godot's part comes from the engine itself and always fits its version.
/// </summary>
public static class Licences
{
    public static string Embedded(string name)
    {
        using var s = typeof(Licences).Assembly.GetManifestResourceStream(name) ?? throw new InvalidOperationException($"{name} is not in the build."); using var r = new StreamReader(s); return r.ReadToEnd().Replace("\r", "");
    }
    public static string Godot => "Sootline is made with Godot Engine " + Engine.GetVersionInfo()["string"].AsString() + ", https://godotengine.org\n\n" + Engine.GetLicenseText().Trim() + "\n";
    /// <summary>What others wrote inside the engine: name, copyright holders and licence, nothing left out.</summary>
    public static IEnumerable<(string name, string text)> EngineParts()
    {
        foreach (var d in Engine.GetCopyrightInfo())
            yield return (d["name"].AsString(), string.Join("\n", d["parts"].AsGodotArray<Godot.Collections.Dictionary>().Select(p => string.Join("\n", p["copyright"].AsStringArray().Select(c => "Copyright (c) " + c)) + "\nLicence: " + p["license"].AsString())));
    }
    /// <summary>The full texts of the licences named by EngineParts.</summary>
    public static IEnumerable<(string name, string text)> EngineTexts() { foreach (var (k, v) in Engine.GetLicenseInfo()) yield return (k.AsString(), v.AsString().Trim()); }
    public static readonly (string title, string file)[] DotNet = [(".NET licence", "dotnet-LICENSE.txt"), ("Parts of .NET by others", "dotnet-THIRD-PARTY-NOTICES.txt")];
    public static readonly (string title, string file)[] Fonts = [("Big Shoulders Stencil", "OFL-BigShouldersStencil.txt"), ("Barlow Condensed", "OFL-BarlowCondensed.txt")];

    /// <summary>Writes one file each into a folder. Throws if a licence is named and its text is not there.</summary>
    public static void Write(string folder)
    {
        Directory.CreateDirectory(folder); void Put(string name, string text) { if (text.Trim().Length < 200) throw new InvalidOperationException($"{name} is nearly empty."); File.WriteAllText(Path.Combine(folder, name), text.Trim().Replace("\n", "\r\n") + "\r\n", new UTF8Encoding(false)); }
        var parts = EngineParts().ToList(); var texts = EngineTexts().ToDictionary(t => t.name, t => t.text);
        foreach (var k in Engine.GetCopyrightInfo().SelectMany(d => d["parts"].AsGodotArray<Godot.Collections.Dictionary>()).SelectMany(p => p["license"].AsString().Split([" and ", " or "], StringSplitOptions.TrimEntries)).Distinct()) if (!texts.ContainsKey(k)) throw new InvalidOperationException($"The engine names the licence {k} but has no text for it.");
        var b = new StringBuilder("Parts of Godot Engine written by others\n\n"); foreach (var (n, t) in parts) b.Append(n).Append('\n').Append(t).Append("\n\n"); b.Append("\nThe licences named above\n\n"); foreach (var (n, t) in texts) b.Append("==== ").Append(n).Append(" ====\n\n").Append(t).Append("\n\n");
        Put("godot-LICENSE.txt", Godot); Put("godot-THIRD-PARTY.txt", b.ToString()); foreach (var (_, f) in DotNet.Concat(Fonts)) Put(f, Embedded(f)); Put("CREDITS.txt", Embedded("CREDITS.md"));
        GD.Print($"STATS licences: {parts.Count} engine parts, {texts.Count} licence texts, written to {folder}");
    }
}
