using System.Text.RegularExpressions;
using Xunit;
namespace Sootline.Core.Tests;

/// <summary>Directory.Build.props has the version. The engine's files cannot read it, so they repeat it, and this keeps them honest.</summary>
public class VersionTests
{
    static readonly string Root = Find();
    static string Find() { var d = new DirectoryInfo(AppContext.BaseDirectory); while (d != null && !File.Exists(Path.Combine(d.FullName, "Directory.Build.props"))) d = d.Parent; return d?.FullName ?? throw new DirectoryNotFoundException("the repository"); }
    static string Get(string file, string pattern) { var m = Regex.Match(File.ReadAllText(Path.Combine(Root, file)), pattern, RegexOptions.Multiline); Assert.True(m.Success, $"{file} has no {pattern}"); return m.Groups[1].Value; }
    [Fact] public void EveryFileNamesTheSameVersion()
    {
        string v = Get("Directory.Build.props", "<Version>(.+)</Version>"), four = v.Split('-')[0] + ".0"; Assert.Matches(@"^\d+\.\d+\.\d+(-[a-z]+\.\d+)?$", v); Assert.Equal(v, Get("game/project.godot", "^config/version=\"(.+)\""));
        foreach (var p in new[] { "<AssemblyVersion>(.+)</AssemblyVersion>", "<FileVersion>(.+)</FileVersion>" }) Assert.Equal(four, Get("Directory.Build.props", p));
        foreach (var k in new[] { "file_version", "product_version" }) Assert.Equal(four, Get("game/export_presets.cfg", $"^application/{k}=\"(.+)\""));
    }
    [Fact] public void TheChangelogKnowsThisVersion() => Assert.Contains($"## {Get("Directory.Build.props", "<Version>(.+)</Version>").Split('-')[0]}", File.ReadAllText(Path.Combine(Root, "CHANGELOG.md")));
}
