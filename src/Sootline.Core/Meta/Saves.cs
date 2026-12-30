using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
namespace Sootline.Core;

/// <summary>The few file operations saving needs. Names are relative and use '/'.</summary>
public interface ISaveFiles
{
    /// <summary>Whole file, or null if it is not there.</summary>
    byte[]? Read(string name);
    /// <summary>Writes a new file and flushes it to the disk itself, not only to the system's cache.</summary>
    void WriteFlushed(string name, byte[] data);
    /// <summary>Replaces the target in one step.</summary>
    void Rename(string from, string to);
    void Delete(string name);
    IEnumerable<string> List(string prefix);
}
/// <summary>Real files under one folder.</summary>
public sealed class DiskFiles(string root) : ISaveFiles
{
    string P(string n) => Path.Combine(root, n);
    /// <summary>Virus scanners and cloud folders hold a file for a moment after it changed, so a locked one is asked for again before giving up.</summary>
    public byte[]? Read(string n) { for (int i = 0; ; i++) try { return File.Exists(P(n)) ? File.ReadAllBytes(P(n)) : null; } catch (IOException) when (i < 5) { Thread.Sleep(40); } }
    public void WriteFlushed(string n, byte[] d) { Directory.CreateDirectory(Path.GetDirectoryName(P(n))!); using var f = new FileStream(P(n), FileMode.Create, FileAccess.Write, FileShare.None); f.Write(d); f.Flush(true); }
    public void Rename(string a, string b) => File.Move(P(a), P(b), true);
    public void Delete(string n) { if (File.Exists(P(n))) File.Delete(P(n)); }
    public IEnumerable<string> List(string prefix) => !Directory.Exists(root) ? [] : Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(root, f).Replace('\\', '/')).Where(n => n.StartsWith(prefix, StringComparison.Ordinal)).Order(StringComparer.Ordinal).ToList();
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, UseStringEnumConverter = true, WriteIndented = false)]
[JsonSerializable(typeof(ProfileSave))]
[JsonSerializable(typeof(CrewsSave))]
public sealed partial class SaveJson : JsonSerializerContext;

/// <summary>Missing: nothing saved yet. Restored: the newest file was damaged and an older one was used. Lost: files exist but none is readable. TooNew: written by a later version. Busy: the disk or another program keeps the file from being read, so nothing is known about it and it must be left alone.</summary>
public enum LoadStatus : byte { Ok, Missing, Restored, Lost, TooNew, Busy }
public sealed record LoadResult<T>(T? Value, LoadStatus Status, string Message) where T : class;
public sealed record SaveResult(bool Ok, string Message);

/// <summary>Describes one kind of save. Migrations[n] turns version n data into version n+1.</summary>
public sealed record SaveKind<T>(string Name, int Version, JsonTypeInfo<T> Type, IReadOnlyDictionary<int, Func<JsonObject, JsonObject>> Migrations, Action<T>? Repair = null) where T : class;

public sealed class SaveStore(ISaveFiles files)
{
    public const int Backups = 3;
    public static readonly SaveKind<ProfileSave> ProfileKind = new("profile", 1, SaveJson.Default.ProfileSave, new Dictionary<int, Func<JsonObject, JsonObject>>(), SaveRepair.Profile);
    public static readonly SaveKind<CrewsSave> CrewsKind = new("crews", 1, SaveJson.Default.CrewsSave, new Dictionary<int, Func<JsonObject, JsonObject>>(), SaveRepair.Crews);
    static string Main(string n) => n + ".json"; static string Tmp(string n) => n + ".tmp"; static string Bak(string n, int i) => $"{n}.bak{i}";
    static string Sum(byte[] b) => Convert.ToHexString(SHA256.HashData(b));

    enum Health : byte { Absent, Damaged, TooNew, Good, Busy }
    readonly record struct Found(Health Health, int Version, long Seq, string Data);

    Found Open(string file, string kind, int version)
    {
        byte[]? b; try { b = files.Read(file); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return new(Health.Busy, 0, 0, ""); }
        if (b == null) return default;
        try
        {
            using var d = JsonDocument.Parse(b); var r = d.RootElement; string data = r.GetProperty("data").GetRawText(); int v = r.GetProperty("version").GetInt32(); long seq = r.GetProperty("seq").GetInt64();
            // The sum covers the header too, so a flipped version or order number is caught as well.
            if (r.GetProperty("kind").GetString() != kind || r.GetProperty("sum").GetString() != Sum(Encoding.UTF8.GetBytes($"{kind}|{v}|{seq}|{data}"))) return new(Health.Damaged, 0, 0, "");
            return new(v > version ? Health.TooNew : Health.Good, v, seq, data);
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or FormatException) { return new(Health.Damaged, 0, 0, ""); }
    }
    IEnumerable<string> Candidates(string n) { yield return Main(n); yield return Tmp(n); for (int i = 1; i <= Backups; i++) yield return Bak(n, i); }

    /// <summary>
    /// Writes a new file, flushes it, moves the old ones along, then renames it into place. A crash at any point leaves at least one good file.
    /// </summary>
    public SaveResult Save<T>(SaveKind<T> kind, string name, T value) where T : class
    {
        try
        {
            var found = Candidates(name).Select(f => (file: f, x: Open(f, kind.Name, kind.Version))).ToList();
            if (found.Exists(f => f.x.Health == Health.TooNew)) return new(false, "This save belongs to a newer version of the game. It was left alone.");
            // Without knowing what is in it, writing beside it could make an old save the newest.
            if (found[0].x.Health == Health.Busy || found[1].x.Health == Health.Busy) return new(false, "Could not save: another program is holding the save file. The game will try again at the next save.");
            long seq = found.Max(f => f.x.Seq) + 1; string data = JsonSerializer.Serialize(value, kind.Type);
            var bytes = Encoding.UTF8.GetBytes($"{{\"kind\":\"{kind.Name}\",\"version\":{kind.Version},\"seq\":{seq},\"sum\":\"{Sum(Encoding.UTF8.GetBytes($"{kind.Name}|{kind.Version}|{seq}|{data}"))}\",\"data\":{data}}}");
            // If the last save died before its rename, its finished file may be the only good copy. Put it away before reusing the name.
            var main = found[0].x; var tmp = found[1].x;
            if (tmp.Health == Health.Good && (main.Health != Health.Good || tmp.Seq > main.Seq)) { if (main.Health == Health.Good) Rotate(name); files.Rename(Tmp(name), Main(name)); main = tmp; }
            files.WriteFlushed(Tmp(name), bytes);
            // Only good files earn a backup place, or one bad disk day would push every good copy out.
            if (main.Health == Health.Good) Rotate(name); else if (main.Health == Health.Damaged) files.Rename(Main(name), name + ".damaged");
            files.Rename(Tmp(name), Main(name));
            return new(true, "Saved.");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return new(false, "Could not save: " + e.Message); }
    }
    void Rotate(string n)
    {
        for (int i = Backups - 1; i >= 1; i--) if (files.Read(Bak(n, i)) != null) files.Rename(Bak(n, i), Bak(n, i + 1));
        files.Rename(Main(n), Bak(n, 1));
    }

    /// <summary>Newest good copy, migrated and repaired. Tell the player Message whenever Status is Restored, Lost or TooNew.</summary>
    public LoadResult<T> Load<T>(SaveKind<T> kind, string name) where T : class
    {
        var all = Candidates(name).Select(f => (file: f, x: Open(f, kind.Name, kind.Version))).Where(f => f.x.Health != Health.Absent).ToList();
        if (all.Count == 0) return new(null, LoadStatus.Missing, "");
        if (all.Exists(f => f.x.Health == Health.TooNew)) return new(null, LoadStatus.TooNew, "This save was made by a newer version of the game. Update to open it.");
        bool sure = all.Exists(f => f.file == Main(name) && f.x.Health == Health.Good); if (all.Exists(f => f.x.Health == Health.Busy && (!sure || f.file == Tmp(name)))) return new(null, LoadStatus.Busy, "This save cannot be read right now, because another program is holding the file. It was left alone. Close other programs, or start the game again.");
        bool mainBad = !all.Exists(f => f.file == Main(name) && f.x.Health == Health.Good);
        foreach (var (file, x) in all.Where(f => f.x.Health == Health.Good).OrderByDescending(f => f.x.Seq))
        {
            if (Read(kind, x) is not { } v) { mainBad |= file == Main(name); continue; }
            // An unfinished rename that is still whole is simply the latest save.
            bool latest = file == Tmp(name) && !all.Exists(f => f.x.Health == Health.Damaged);
            return mainBad && !latest ? new(v, LoadStatus.Restored, "The latest save was damaged. The newest good backup was restored.") : new(v, LoadStatus.Ok, "");
        }
        return new(null, LoadStatus.Lost, "This save is damaged and no backup could be read. The files were kept.");
    }
    static T? Read<T>(SaveKind<T> kind, Found x) where T : class
    {
        try
        {
            string data = x.Data;
            if (x.Version < kind.Version)
            {
                var o = JsonNode.Parse(data)!.AsObject();
                for (int v = x.Version; v < kind.Version; v++) { if (!kind.Migrations.TryGetValue(v, out var up)) return null; o = up(o); }
                data = o.ToJsonString();
            }
            var t = JsonSerializer.Deserialize(data, kind.Type); if (t != null) kind.Repair?.Invoke(t); return t;
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or KeyNotFoundException or NotSupportedException or FormatException) { return null; }
    }

    // ---------------------------------------------------------------- profiles, crews, ghosts
    public const int ProfileSlots = 4;
    static string Slot(int s) => s is >= 1 and <= ProfileSlots ? $"profile{s}" : throw new ArgumentOutOfRangeException(nameof(s));
    public LoadResult<ProfileSave> LoadProfile(int slot) => Load(ProfileKind, Slot(slot));
    public SaveResult SaveProfile(int slot, ProfileSave p) => Save(ProfileKind, Slot(slot), p);
    /// <summary>Removes the profile, its backups and its ghosts. Crews are untouched.</summary>
    public SaveResult DeleteProfile(int slot)
    {
        try { foreach (var f in files.List(Slot(slot) + ".").Concat(files.List($"ghosts/{Slot(slot)}/")).ToList()) files.Delete(f); return new(true, "Deleted."); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return new(false, "Could not delete all of it: " + e.Message); }
    }
    /// <summary>A missing or unreadable crews file gives an empty list, so party play always works. Check Status before saving over it.</summary>
    public (CrewsSave crews, LoadStatus status, string message) LoadCrews() { var r = Load(CrewsKind, "crews"); return (r.Value ?? new(), r.Status, r.Message); }
    public SaveResult SaveCrews(CrewsSave c) => Save(CrewsKind, "crews", c);

    static string GhostFile(int slot, string course, SpeedClass cls) => $"ghosts/{Slot(slot)}/{course}-{cls.ToString().ToLowerInvariant()}.ghost";
    public Ghost? LoadGhost(int slot, Course course, SpeedClass cls, int laps)
    {
        try
        {
            if (files.Read(GhostFile(slot, course.Id, cls)) is not { Length: > 32 } b || !b.AsSpan(0, 32).SequenceEqual(SHA256.HashData(b.AsSpan(32)))) return null;
            return Ghost.FromBytes(b[32..]) is { } g && g.Fits(course, cls, laps) ? g : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }
    /// <summary>False if the last ghost offered was a best one and could not be written.</summary>
    public bool GhostKept { get; private set; } = true;
    /// <summary>Keeps the ghost only if it beats the stored one. Also writes the best time into the profile. Returns true for a new best.</summary>
    public bool OfferGhost(int slot, Ghost g, Course course, ProfileSave p)
    {
        GhostKept = true; var old = LoadGhost(slot, course, g.Class, g.Laps); if (old != null && old.Time <= g.Time) return false;
        // A lost ghost file does not lose the time that went with it.
        string key = $"{g.CourseId}/{g.Class}"; bool best = !p.BestTimes.TryGetValue(key, out float t) || g.Time < t; if (best) p.BestTimes[key] = g.Time;
        try { var b = g.ToBytes(); var f = GhostFile(slot, g.CourseId, g.Class); files.WriteFlushed(f + ".tmp", [.. SHA256.HashData(b), .. b]); files.Rename(f + ".tmp", f); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { GhostKept = false; }
        return best;
    }
}

/// <summary>Brings readable but nonsensical data back inside the rules: unknown parts, impossible scores, missing pieces.</summary>
public static class SaveRepair
{
    public static void Profile(ProfileSave p)
    {
        p.Name ??= "Seven"; p.Season = Math.Max(1, p.Season); p.Events ??= []; p.Grudges ??= GrudgeState.New(); p.Garage ??= new(); p.Totals ??= []; p.Courses ??= []; p.BestTimes ??= []; p.LessonsSeen ??= []; p.TopClass = Math.Clamp(p.TopClass, 0, 3);
        foreach (var k in p.Events.Where(e => e.Value == null || !int.TryParse(e.Key, out int n) || n < 1 || n > SeasonPlan.Events.Length).Select(e => e.Key).ToList()) p.Events.Remove(k);
        foreach (var e in p.Events.Values) { e.Rows = [.. (e.Rows ?? []).Where(r => r != null && Known(r.Id))]; e.Misses = Math.Max(0, e.Misses); }
        p.DuelRest = Math.Max(0, p.DuelRest); foreach (var k in p.Totals.Where(t => t.Value < 0).Select(t => t.Key).ToList()) p.Totals[k] = 0;
        if (!p.Courses.Contains("stacks1")) p.Courses.Add("stacks1"); p.Courses.RemoveAll(c => !SeasonPlan.CourseIds.Contains(c));
        var g = p.Grudges; g.Rivals ??= []; g.Scars ??= []; var fresh = GrudgeState.New();
        foreach (var k in g.Rivals.Where(r => r.Value == null || !fresh.Rivals.ContainsKey(r.Key)).Select(r => r.Key).ToList()) g.Rivals.Remove(k);
        foreach (var (id, r) in fresh.Rivals) g.Rivals.TryAdd(id, r);
        foreach (var r in g.Rivals.Values) { r.Score = Math.Clamp(r.Score, MetaRules.MinScore, MetaRules.MaxScore); r.Reason ??= ""; }
        g.Scars.RemoveAll(s => s == null || !Known(s.On) || !Known(s.By));
        var a = p.Garage; a.Owned = [.. (a.Owned ?? []).Where(id => PartList.Find(id) is { Essential: false }).Distinct()]; a.Fitted ??= []; a.RivalLost ??= []; a.RivalWon ??= []; a.Shelf ??= []; a.Paints ??= []; a.Scrap = Math.Max(0, a.Scrap);
        foreach (var l in a.RivalLost.Values.Concat(a.RivalWon.Values)) l?.RemoveAll(id => PartList.Find(id) == null);
        foreach (var d in new[] { a.RivalLost, a.RivalWon }) foreach (var k in d.Where(x => x.Value == null).Select(x => x.Key).ToList()) d.Remove(k);
        a.Shelf.RemoveAll(id => PartList.Find(id)?.Signature == null || a.Owned.Contains(id));
        if (!a.Paints.Contains("yard")) a.Paints.Insert(0, "yard"); if (!a.Paints.Contains(a.Paint)) a.Paint = "yard";
        if (p.Duel != null && (!Known(p.Duel.Rival) || p.Duel.Rival == MetaRules.Seven || p.Duel.Event < 1 || p.Duel.Event > SeasonPlan.Events.Length)) p.Duel = null;
        // The duel itself can still be run. Lost stakes are chosen again when it ends.
        if (p.Duel is { } due) { if (!SeasonPlan.CourseIds.Contains(due.CourseId)) due.CourseId = SeasonPlan.Get(due.Event).CourseId; if (PartList.Find(due.RivalStake) == null) due.RivalStake = null; if (PartList.Find(due.SevenStake) == null) due.SevenStake = null; due.Reason ??= ""; }
        if (p.Part != null && (PartList.Find(p.Part.PartId) == null || !fresh.Rivals.ContainsKey(p.Part.Rival ?? ""))) p.Part = null;
    }
    static bool Known(string? id) => id != null && Array.Exists(Pilots.All, p => p.Id == id);
    public static void Crews(CrewsSave c)
    {
        c.Crews = [.. (c.Crews ?? []).Where(x => x is { Members: not null, Id: not null }).DistinctBy(x => x.Id)];
        foreach (var x in c.Crews) x.Members.RemoveAll(m => m == null);
        c.Crews.RemoveAll(x => x.Members.Count is < 2 or > 4);
        foreach (var x in c.Crews)
        {
            // Two people cannot share a craft or an id: the first keeps it, the other gets the next free one.
            var craft = new HashSet<string>(); var ids = new HashSet<string>(); int n = 1; x.Name ??= "Crew"; x.Nights = Math.Max(0, x.Nights);
            foreach (var m in x.Members)
            {
                m.Name ??= "Player"; if (!Known(m.Pilot) || !craft.Add(m.Pilot)) craft.Add(m.Pilot = Pilots.All.First(p => !craft.Contains(p.Id) && !x.Members.Exists(o => o != m && o.Pilot == p.Id)).Id);
                if (m.Id == null || !ids.Add(m.Id)) { while (x.Members.Exists(o => o.Id == $"{x.Id}.{n}")) n++; ids.Add(m.Id = $"{x.Id}.{n}"); }
            }
            // Newest first, so a pair that somehow owes both ways, or twice, keeps its latest debt.
            x.Book ??= new(); var pairs = new HashSet<(string, string)>(); var kept = new List<Debt>();
            foreach (var d in (x.Book.Debts ?? []).Where(d => d is { From: not null, To: not null, Marks: > 0 } && d.From != d.To).OrderByDescending(d => d.Stamp))
                if (pairs.Add(string.CompareOrdinal(d.From, d.To) < 0 ? (d.From, d.To) : (d.To, d.From))) { d.Marks = Math.Min(d.Marks, MetaRules.MaxMarks); d.Reason ??= ""; kept.Add(d); }
            kept.Reverse(); x.Book.Debts = kept;
        }
        // A new crew must never get the id, and so the debts, of an old one.
        foreach (var x in c.Crews) if (x.Id.StartsWith("crew") && int.TryParse(x.Id.AsSpan(4), out int k) && k >= c.NextId) c.NextId = k + 1;
    }
}
