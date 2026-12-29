namespace Sootline.Core;

public static partial class CourseLibrary
{
    static Course Works1() => new CourseBuilder("works1", "Long Acre", Place.Works, "One long bend after another. Room to line up a mast, and nowhere to hide from one.").Storm()
        .Via(.5f, 20, 22).Via(.7f, 20, 22)
        .Corner(-600, -680, 480, 36, 21).Via(.55f, 56, 20).Corner(660, -960, 150, 40, 21).Via(.5f, 20, 20).Corner(-60, 0, 560, 44, 20)
        .Via(.42f, 24, 20).Via(.47f, 32, 20).Via(.52f, 24, 20).Corner(660, 960, 150, 30, 21).Via(.5f, 14, 21).Corner(-600, 680, 480, 20, 21)
        .Cut("Cable Cut", 1270, 1910, 1, 1, 8, SpeedClass.Overdue, (.5f, -100, 38, 105))
        .Cut("Ridge Line", 2010, 2990, -1, -1, 9, SpeedClass.Rated, (.5f, 0, 62, 200))
        .PadRow(260, 9, PadKind.Slug, PadKind.Hound, PadKind.Slug).Pad(PadKind.Turbo, 1080, -16).PadRow(1360, 9, PadKind.Hound, PadKind.Slug).PadRow(1900, 9, PadKind.Slug, PadKind.Hound, PadKind.Slug)
        .Pad(PadKind.Turbo, 2500, -15).Pad(PadKind.Turbo, 520, 0, 2).PadRow(3230, 9, PadKind.Hound, PadKind.Slug, PadKind.Hound).Pad(PadKind.Turbo, 3900, 16).PadRow(4400, 10, PadKind.Slug, PadKind.Slug)
        .Mark("controlhouse", 60, 52, 28, 0, "Gate Office").Mark("giantpylon", 480, -62, 34).Mark("giantpylon", 760, -62, 34).Mark("lightningarray", 1020, 0, 64, 0, "The Harp").Mark("coolingtower", 1570, -115, 100, 0, "Big Kettle")
        .Mark("giantpylon", 2300, 75, 40).Mark("giantpylon", 2620, 75, 40, 0, "Long Tom").Mark("coilring", 3180, 0, 60, 0, "First Ring").Mark("transformeryard", 3500, -115, 110, 0, "Hum Yard").Mark("substation", 4450, -90, 80, 0, "Number Four")
        .Seed(21)
        .Build();
    static Course Works2() => new CourseBuilder("works2", "The Coil", Place.Works, "Wound right-handed, twice round and under itself. The charge always comes back.").Storm()
        .Via(.4f, 20, 19).Via(.6f, 20, 19)
        .Corner(0, -375, 220, 34, 18).Corner(700, -450, 220, 62, 18).Corner(800, 260, 200, 86, 18).Corner(160, 330, 170, 90, 18)
        .Corner(200, -130, 165, 68, 18).Corner(540, -170, 165, 46, 18).Via(.25f, 42, 18).Via(.6f, 12, 18).Corner(570, 760, 170, 12, 18).Corner(0, 760, 200, 14, 18)
        .Cut("Short Circuit", 1500, 2160, 1, 1, 8, SpeedClass.Unsafe)
        .Cut("Earth Wire", 3690, 4250, 1, 1, 8, SpeedClass.Rated, (.5f, 0, 27, 200))
        .PadRow(330, 8, PadKind.Slug, PadKind.Hound, PadKind.Slug).Pad(PadKind.Turbo, 950, -14).PadRow(1580, 8, PadKind.Hound, PadKind.Slug).PadRow(2210, 8, PadKind.Slug, PadKind.Turbo, PadKind.Slug)
        .Pad(PadKind.Turbo, 2820, -14).PadRow(3380, 8, PadKind.Hound, PadKind.Slug, PadKind.Hound).PadRow(3960, 8, PadKind.Slug, PadKind.Hound).Pad(PadKind.Turbo, 235, 0, 2).Pad(PadKind.Turbo, 4640, 14)
        .Mark("giantpylon", 250, -58, 34).Mark("controlhouse", 640, -62, 28, 0, "Watch Hut").Mark("substation", 1210, -88, 80, 0, "Outer Feed").Mark("transformeryard", 1850, -100, 100, 0, "Cinder Yard")
        .Mark("coilring", 2170, 0, 52, 0, "Upper Ring").Mark("coolingtower", 2690, 155, 100, 0, "The Core").Mark("lightningarray", 3300, 0, 56, 0, "The Teeth").Mark("coilring", 3640, 0, 52, 0, "Lower Ring").Mark("giantpylon", 4420, -62, 34)
        .Seed(22)
        .Build();
    static Course Works3() => new CourseBuilder("works3", "Spillway", Place.Works, "Climb to the top of the dam, count to three, fall off it.").Storm()
        .Via(.4f, 20, 18).Via(.65f, 20, 18)
        .Corner(-60, -420, 260, 40, 17).Corner(150, -1000, 150, 110, 17).Corner(-620, -1000, 150, 110, 17).Via(.25f, 107, 17).Via(.8f, 26, 18).Corner(-640, -160, 200, 24, 18)
        .Corner(-980, 220, 170, 40, 17).Corner(-700, 680, 150, 20, 17).Via(.34f, 20, 17).Via(.415f, 28, 17).Via(.49f, 20, 17).Corner(0, 820, 160, 20, 18)
        .Cut("Gantry Stair", 1000, 1550, -1, -1, 8, SpeedClass.Overdue)
        .Cut("Penstock", 1720, 2230, -1, -1, 8, SpeedClass.Unsafe).BranchSurface(195, 240, SurfaceKind.Gap)
        .Cut("Switchyard", 2980, 3490, -1, -1, 8, SpeedClass.Rated, (.5f, 0, 22, 200))
        .PadRow(300, 8, PadKind.Slug, PadKind.Hound, PadKind.Slug).Pad(PadKind.Turbo, 870, 13).PadRow(1640, 7, PadKind.Hound, PadKind.Slug, PadKind.Hound).Pad(PadKind.Turbo, 2140, 13)
        .PadRow(2620, 8, PadKind.Slug, PadKind.Hound).Pad(PadKind.Turbo, 3250, 12).Pad(PadKind.Slug, 225, 0, 3).PadRow(3660, 7, PadKind.Slug, PadKind.Hound).Pad(PadKind.Turbo, 4240, -12).PadRow(4780, 8, PadKind.Slug, PadKind.Slug)
        .Mark("lightningarray", 480, 0, 50, 0, "The Comb").Mark("controlhouse", 1290, 58, 28, 0, "Sluice House").Mark("dam", 1640, 0, 460, 0, "Mercy Dam").Mark("giantpylon", 1970, 60, 34).Mark("giantpylon", 2450, 58, 34)
        .Mark("substation", 2760, -85, 80, 0, "Wet Feed").Mark("transformeryard", 3260, 95, 100, 0, "Switchyard Two").Mark("coilring", 3920, 0, 48).Mark("coolingtower", 4430, 105, 100, 0, "The Urn")
        .Seed(23)
        .Build();
}
