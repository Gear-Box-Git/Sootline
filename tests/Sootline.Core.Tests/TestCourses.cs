using System.Numerics;
namespace Sootline.Core.Tests;

/// <summary>Small stand-in courses that exercise storm, water, jumps, branches and open runs. Never shipped. Also linked into tools/Sim.</summary>
public static class TestCourses
{
    static readonly Dictionary<string, Course> Cache = [];
    public static readonly string[] Ids = ["t-works", "t-sump", "t-gaps", "t-haul"];
    public static Course Get(string id)
    {
        lock (Cache) return Cache.TryGetValue(id, out var c) ? c : Cache[id] = id switch { "t-works" => Works(), "t-sump" => Sump(), "t-gaps" => Gaps(), "t-haul" => Haul(), _ => CourseLibrary.Get(id) };
    }

    static Course Works() => new CourseBuilder("t-works", "Test Works", Place.Works, "Storm.")
        .Node3(0, 10, 400, 17).Node3(0, 10, -200, 17).Node3(120, 14, -620, 17).Node3(520, 22, -820, 17).Node3(940, 26, -640, 17)
        .Node3(1040, 24, -220, 16).Node3(820, 18, 120, 16).Node3(900, 14, 520, 17).Node3(720, 10, 900, 17).Node3(300, 10, 940, 17).Node3(60, 10, 760, 17)
        .PadRow(500, 7, PadKind.Slug, PadKind.Hound, PadKind.Slug).PadRow(1900, 7, PadKind.Turbo, PadKind.Slug).PadRow(3100, 7, PadKind.Hound, PadKind.Slug)
        .Block(2300, 3, 3, 12, "pylon").Storm().Build();

    static Course Sump() => new CourseBuilder("t-sump", "Test Sump", Place.Sump, "Water.")
        .Node3(0, 0, 400, 26).Node3(0, 0, -200, 26).Node3(200, 0, -640, 26).Node3(620, 0, -700, 24).Node3(860, 0, -360, 24)
        .Node3(700, 0, 60, 24).Node3(820, 0, 480, 26).Node3(560, 0, 840, 26).Node3(160, 0, 800, 26)
        .WithWater(new WaterSpec { Centre = new Vector2(430, 70), Size = 2400, BaseY = 0 })
        .Gate(700, -6, 8).Gate(1300, 7, 8).Gate(2100, -5, 8).Gate(2900, 6, 8).Gate(3500, 0, 8)
        .Block(1000, 4, 6, 20, "rig").Block(1750, -6, 5, 20, "rig").Block(3200, 8, 6, 20, "tanker")
        .PadRow(450, 8, PadKind.Slug, PadKind.Hound).PadRow(1950, 8, PadKind.Hound, PadKind.Turbo, PadKind.Slug).PadRow(3000, 8, PadKind.Slug).Build();

    /// <summary>A jump on the main road, a safe short cut and a risky one, and two tight corners that need brakes.</summary>
    static Course Gaps() => new CourseBuilder("t-gaps", "Test Gaps", Place.Stacks, "Jumps.")
        .Node3(0, 10, 400, 14).Node3(0, 10, 0, 14).Node3(0, 14, -400, 14).Node3(60, 12, -760, 13).Node3(140, 10, -850, 13).Node3(260, 10, -820, 13)
        .Node3(420, 10, -480, 13).Node3(700, 10, -300, 13).Node3(780, 10, 100, 13).Node3(520, 10, 400, 13).Node3(500, 10, 760, 13).Node3(250, 10, 900, 13).Node3(40, 10, 760, 13)
        .Surface(760, 785, SurfaceKind.Gap)
        .Branch("Short cut", 1960, 8, 2420, 9, 7, SpeedClass.Rated, new Vector3[] { new(665, 10, -300), new(740, 10, -170) })
        .Branch("Leap", 2560, 10, 3080, 9, 6, SpeedClass.Rated, new Vector3[] { new(712, 13, 230), new(590, 17, 345) }, (228, 268))
        .PadRow(500, 6, PadKind.Slug, PadKind.Hound).PadRow(1600, 6, PadKind.Slug, PadKind.Turbo).PadRow(3100, 6, PadKind.Hound, PadKind.Slug).Build();

    static Course Haul() => new CourseBuilder("t-haul", "Test Haul", Place.Haul, "One long run.", closed: false)
        .Node3(0, 10, 0, 15).Node3(0, 10, -800, 15).Node3(300, 20, -1500, 15).Node3(1000, 30, -1800, 15).Node3(1700, 20, -2300, 15).Node3(1800, 10, -3200, 15)
        .Node3(2400, 10, -3900, 15).Node3(3300, 10, -4100, 15).Node3(4000, 10, -4700, 15).Node3(4300, 10, -5600, 15).Node3(5000, 10, -6200, 15).Node3(6000, 10, -6300, 15)
        .PadRow(700, 6, PadKind.Slug, PadKind.Hound).PadRow(3000, 6, PadKind.Slug, PadKind.Hound).PadRow(6000, 6, PadKind.Turbo, PadKind.Hound).PadRow(8000, 6, PadKind.Slug, PadKind.Slug)
        .Storm().Zone(2500, 6000, Place.Works).Build();
}
