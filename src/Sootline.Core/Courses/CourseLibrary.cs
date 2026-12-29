namespace Sootline.Core;

/// <summary>All courses by id. Each place has its own partial file.</summary>
public static partial class CourseLibrary
{
    static readonly Dictionary<string, Func<Course>> Makers = new()
    {
        ["stacks1"] = Stacks1,
        ["sumptest"] = SumpTest,
    };
    static readonly Dictionary<string, Course> Cache = [];
    public static IReadOnlyCollection<string> Ids => Makers.Keys;
    public static Course Get(string id)
    {
        lock (Cache) { if (!Cache.TryGetValue(id, out var c)) Cache[id] = c = Makers[id](); return c; }
    }
}
