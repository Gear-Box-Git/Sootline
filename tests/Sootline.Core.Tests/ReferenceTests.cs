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

    /// <summary>The brief asks for parts you can see: every part has a number of its own in Outfit and a model by that number, near and far.</summary>
    [Fact] public void EveryPartHasAModelOfItsOwn()
    {
        Assert.Equal(PartList.All.Length, PartList.All.Select(p => p.Look).Distinct().Count()); Assert.All(PartList.All, p => Assert.StartsWith(p.Slot.ToString().ToLowerInvariant() + "/", p.Look));
        var map = Regex.Matches(Read("game/src/Ui/Outfit.cs"), "\"(\\w+/\\w+)\" => (\\d)").ToDictionary(m => m.Groups[1].Value, m => int.Parse(m.Groups[2].Value)); Assert.All(map.Keys, k => Assert.Contains(PartList.All, p => p.Look == k));
        string glb = System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(Path.Combine(Root(), "game/assets/models/craft/seven.glb")));
        foreach (var slot in Enum.GetValues<PartSlot>())
        {
            var parts = PartList.All.Where(p => p.Slot == slot).ToArray(); Assert.All(parts.Where(p => !p.Essential), p => Assert.True(map.ContainsKey(p.Look), p.Look + " changes nothing on the craft"));
            // The one engine without a number is Vex's own, taken whole from Vex's model.
            var own = parts.Where(p => !p.Essential && !(slot == PartSlot.Main && p.Signature != null)).ToArray(); Assert.Equal(own.Length, own.Select(p => map[p.Look]).Distinct().Count());
            foreach (var p in own) { int n = map[p.Look]; Assert.True(n > 0, p.Look); foreach (var pre in new[] { "", "Far_" }) Assert.True(glb.Contains($"\"name\":\"{pre}{slot}_{n}\""), $"{p.Look}: no {pre}{slot}_{n} in seven.glb"); }
        }
        // Rivals: the pieces a duel can take must come off, and the rest must make way for bolted ones.
        foreach (var (who, nodes) in new[] { ("vex", "Second_0 Pod_0 Wing_0 Fin_0"), ("doc", "Own_Coil Second_0 Pod_0 Wing_0 Fin_0"), ("hob", "Second_0 Pod_0 Wing_0"), ("silas", "Second_0 Pod_0 Wing_0"), ("latch", "Nose_1 Second_0 Pod_0"), ("quill", "Own_Mast Second_0 Pod_0 Wing_0"), ("nan", "Second_0 Pod_0") })
        { string own = System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(Path.Combine(Root(), $"game/assets/models/craft/{who}.glb"))); foreach (var n in nodes.Split(' ')) foreach (var pre in new[] { "", "Far_" }) Assert.True(own.Contains($"\"name\":\"{pre}{n}\""), $"no {pre}{n} in {who}.glb"); }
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
        // The pattern of a paint is its place in the list, so a new paint needs a new case at the end.
        var shapes = Regex.Matches(Read("game/shaders/craft_paint.gdshader"), "case (\\d+):").Select(m => int.Parse(m.Groups[1].Value)); Assert.Equal(Enumerable.Range(1, Paints.All.Length - 1), shapes);
        Assert.Equal(Paints.All.Length, Paints.All.Select(p => p.Id).Distinct().Count());
        foreach (var src in Game())
        {
            foreach (Match m in Regex.Matches(src, "Paints\\.Get\\(\"(\\w+)\"\\)")) Assert.Contains(Paints.All, p => p.Id == m.Groups[1].Value);
            foreach (Match m in Regex.Matches(src, "PartList\\.(?:Get|Find)\\(\"([\\w.]+)\"\\)")) Assert.NotNull(PartList.Find(m.Groups[1].Value));
            foreach (Match m in Regex.Matches(src, "\"res://([^\"{}$]+\\.\\w+)\"")) Assert.True(Has("game/" + m.Groups[1].Value), m.Value);
        }
    }
}
