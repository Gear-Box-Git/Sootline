namespace Sootline.Core;

/// <summary>All courses by id. Each place has its own partial file.</summary>
public static partial class CourseLibrary
{
    static readonly Dictionary<string, Func<Course>> Makers = new()
    {
        ["stacks1"] = Stacks1, ["stacks2"] = Stacks2, ["stacks3"] = Stacks3,
        ["works1"] = Works1, ["works2"] = Works2, ["works3"] = Works3,
        ["sump1"] = Sump1, ["sump2"] = Sump2, ["sump3"] = Sump3,
        ["haul"] = Haul,
    };
    static readonly Dictionary<string, Course> Cache = [];
    public static IReadOnlyCollection<string> Ids => Makers.Keys;
    public static Course Get(string id)
    {
        lock (Cache) { if (!Cache.TryGetValue(id, out var c)) Cache[id] = c = id == "sumptest" ? SumpTest() : Makers[id](); return c; }
    }
}
