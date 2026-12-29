using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Xunit;
namespace Sootline.Core.Tests;

/// <summary>Names cross from Core data into game code and files as plain strings, so nothing but these tests notices a wrong one.</summary>
public class ReferenceTests
{
    static string Root([CallerFilePath] string me = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(me)!, "../.."));
    static string Read(string path) => File.ReadAllText(Path.Combine(Root(), path));
    static bool Has(string path) => File.Exists(Path.Combine(Root(), path));
    static IEnumerable<string> Game() => Directory.EnumerateFiles(Path.Combine(Root(), "game/src"), "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText);
    static string[] Quoted(string text) => [.. Regex.Matches(text, "\"([^\"]*)\"").Select(m => m.Groups[1].Value)];

    /// <summary>
    /// Parts whose craft looks the same with or without them. The brief asks for visible parts, so this list may only get shorter:
    /// model the part, map its look in Outfit, then take it out of here.
    /// </summary>
    static readonly string[] NotModelled = ["main/kettle", "main/long", "main/twinring", "second/pump", "second/siren", "second/battered", "coil/triple", "coil/clinic", "coil/bare", "rack/rail", "rack/tubes", "rack/padded", "rack/bare"];
    [Fact] public void EveryPartLookIsMappedOrListedAsMissing()
    {
        Assert.Equal(PartList.All.Length, PartList.All.Select(p => p.Look).Distinct().Count()); Assert.All(PartList.All, p => Assert.StartsWith(p.Slot.ToString().ToLowerInvariant() + "/", p.Look));
        string outfit = Read("game/src/Ui/Outfit.cs"); var mapped = Quoted(outfit); bool mast = outfit.Contains("HasMast"), engine = outfit.Contains("EngineFrom = main.Signature");
        bool Shown(Part p) => mapped.Contains(p.Look) || p.Slot == PartSlot.Mast && mast || p.Slot == PartSlot.Main && p.Signature != null && engine;
        Assert.Equal(NotModelled.Order(), PartList.All.Where(p => !p.Essential && !Shown(p)).Select(p => p.Look).Order());
        Assert.All(mapped.Where(m => m.Contains('/')), m => Assert.Contains(PartList.All, p => p.Look == m));
    }
    [Fact] public void EveryPilotHasACraftAPortraitAnEngineAndAVoice()
    {
        foreach (var p in Pilots.All)
        {
            Assert.True(Has($"game/assets/models/craft/{p.Id}.glb"), p.Id); foreach (var rev in new[] { "low", "mid", "high" }) Assert.True(Has($"game/assets/audio/engine/{p.Id}_{rev}.wav"), p.Id + rev);
            if (p.Id != MetaRules.Seven) { Assert.True(Has($"game/assets/audio/music/rival_{p.Id}.ogg"), p.Id); Assert.NotNull(PartList.Signature(p.Id)); Assert.NotEmpty(RivalLoadouts.Wish(p.Id)); foreach (var id in RivalLoadouts.Wish(p.Id)) Assert.NotNull(PartList.Find(id)); }
        }
        foreach (var who in Pilots.All.Select(p => p.Id).Append(Speech.Marl)) { Assert.True(Has($"game/assets/textures/portraits/{who}.png"), who); foreach (var mood in new[] { "hostile", "neutral", "friendly" }) for (int i = 0; i < 4; i++) Assert.True(Has($"game/assets/audio/radio/{who}_{mood}_{i}.ogg"), who + mood); }
        Assert.Equal(Pilots.All.Length, Pilots.All.Select(p => p.Id).Distinct().Count());
    }
    [Fact] public void EveryLineHasASpeakerAndEveryMomentHasALine()
    {
        var who = Pilots.All.Skip(1).Select(p => p.Id).ToArray(); Assert.All(Lines.All, l => Assert.Contains(l.Speaker, who.Append(Speech.Marl)));
        foreach (var m in Enum.GetValues<Moment>())
        {
            if (m is Moment.Before or Moment.After) { foreach (var e in SeasonPlan.Events) Assert.NotEmpty(Lines.For(Speech.Marl, m, e.Number)); continue; }
            if (m == Moment.Lesson) { foreach (var s in Enum.GetValues<Skill>()) Assert.True(Lines.For(Speech.Marl, m, (int)s).Length > 0, s.ToString()); continue; }
            if (m >= Moment.Missed) { Assert.True(Lines.For(Speech.Marl, m).Length > 0, m.ToString()); continue; }
            foreach (var w in who) Assert.True(new LinePicker(1).Pick(w, m) != null, $"{w} has nothing to say at {m}");
        }
    }
    [Fact] public void EveryCourseIdResolves()
    {
        Assert.Equal(SeasonPlan.CourseIds.Order(), CourseLibrary.Ids.Order());
        foreach (var id in CourseLibrary.Ids) { Assert.Equal(id, CourseLibrary.Get(id).Id); foreach (var c in Enum.GetValues<SpeedClass>()) Assert.Equal(id == "haul" ? "stacks1" : id, CourseLibrary.Get(Modes.DuelCourse(id)).Id); }
        Assert.All(SeasonPlan.Events, e => Assert.Contains(e.CourseId, CourseLibrary.Ids));
    }
    [Fact] public void EveryLandmarkAndObstacleHasAModel()
    {
        string land = Read("game/src/World/Landmarks.cs"), sea = Read("game/src/World/SumpWorld.cs"); var looks = Quoted(Regex.Match(land, @"string\[\] Looks = \[(.*?)\];", RegexOptions.Singleline).Groups[1].Value); var alias = Regex.Matches(land, "\\(\"(\\w+)\", \"(\\w+)\"\\)").Select(m => (from: m.Groups[1].Value, to: m.Groups[2].Value)).ToArray();
        Assert.True(looks.Length > 30 && alias.Length > 20); Assert.All(alias, a => Assert.Contains(a.to, looks)); var marks = Regex.Matches(sea, "case \"(\\w+)\"").Select(m => m.Groups[1].Value).ToArray();
        foreach (var id in CourseLibrary.Ids)
        {
            var c = CourseLibrary.Get(id);
            foreach (var l in c.Landmarks) { string look = new([.. l.Look.ToLowerInvariant().Where(char.IsLetter)]); bool water = c.Main.At(l.S).Kind == SurfaceKind.Water; Assert.True(water ? marks.Contains(l.Look) : looks.Any(look.Contains) || alias.Any(a => look.Contains(a.from)), $"{id}: {l.Look} at {l.S:F0} {(water ? "on water" : "")}"); }
            foreach (var o in c.Obstacles) Assert.True(sea.Contains($"\"{o.Look}\""), $"{id}: obstacle {o.Look}");
        }
    }
    [Fact] public void EverySoundNamedInTheGameIsAFile()
    {
        string bank = Read("game/src/Audio/SoundBank.g.cs"); int n = 0;
        foreach (Match m in Regex.Matches(bank, "\\(\"(\\w+)\", (\\d+), \"(\\w+)\", (?:true|false), (?:true|false)\\)")) { n++; int v = int.Parse(m.Groups[2].Value); for (int i = 1; i <= v; i++) { string f = $"game/assets/audio/sfx/{m.Groups[1].Value}{(v > 1 ? "_" + i : "")}.{m.Groups[3].Value}"; Assert.True(Has(f), f); } }
        Assert.True(n > 60); var music = new List<string>();
        foreach (Match m in Regex.Matches(bank, "\\(\"(\\w+)\", \\[([^\\]]*)\\], [\\d.]+f")) { music.Add(m.Groups[1].Value); foreach (var stem in Quoted(m.Groups[2].Value)) Assert.True(Has($"game/assets/audio/music/{m.Groups[1].Value}_{stem}.ogg"), m.Groups[1].Value + stem); }
        var cues = Quoted(Regex.Match(bank, @"Cues = \[(.*?)\]").Groups[1].Value); Assert.All(cues, c => Assert.True(Has($"game/assets/audio/music/{c}.ogg"), c)); var names = Regex.Matches(bank, "\\(\"(\\w+)\", \\d+, \"").Select(m => m.Groups[1].Value).ToHashSet(); music.Add("yard");
        foreach (var src in Game())
        {
            foreach (Match m in Regex.Matches(src, "\\bUi\\(\"(\\w+)\"")) Assert.True(names.Contains("ui_" + m.Groups[1].Value) || names.Contains(m.Groups[1].Value), m.Value);
            foreach (Match m in Regex.Matches(src, "PlayMusic\\(\"(\\w+)\"")) Assert.Contains(m.Groups[1].Value, music.Concat(cues));
            foreach (Match m in Regex.Matches(src, "Sting\\(\"(\\w+)\"\\)")) Assert.Contains(m.Groups[1].Value, cues);
        }
    }
    [Fact] public void EveryPaintAndResourcePathResolves()
    {
        Assert.Equal(Paints.All.Length, Paints.All.Select(p => p.Id).Distinct().Count());
        foreach (var src in Game())
        {
            foreach (Match m in Regex.Matches(src, "Paints\\.Get\\(\"(\\w+)\"\\)")) Assert.Contains(Paints.All, p => p.Id == m.Groups[1].Value);
            foreach (Match m in Regex.Matches(src, "PartList\\.(?:Get|Find)\\(\"([\\w.]+)\"\\)")) Assert.NotNull(PartList.Find(m.Groups[1].Value));
            foreach (Match m in Regex.Matches(src, "\"res://([^\"{}$]+\\.\\w+)\"")) Assert.True(Has("game/" + m.Groups[1].Value), m.Value);
        }
    }
}
