namespace Sootline.Core;

public static partial class CourseLibrary
{
    /// <summary>A platform the course runs under: four legs in the water, deck overhead. The mark is the deck, the blocks are the legs.</summary>
    static CourseBuilder Rig(this CourseBuilder b, float s, float gauge, string name) => b.Mark("rig", s, 0, gauge * 2 + 70, 0, name)
        .Block(s - 22, -gauge, 3.4f, 34, "rigleg").Block(s + 22, -gauge, 3.4f, 34, "rigleg").Block(s - 22, gauge, 3.4f, 34, "rigleg").Block(s + 22, gauge, 3.4f, 34, "rigleg");
    /// <summary>A sunk tanker lying along the course. Its hull is a row of solid sections 14 m apart.</summary>
    static CourseBuilder Hull(this CourseBuilder b, float s, float lat, int sections, float radius = 10)
    { for (int i = 0; i < sections; i++) b.Block(s + i * 14, lat, radius, 13, "hull"); return b; }

    static Course Sump1() => new CourseBuilder("sump1", "Slick Field", Place.Sump, "Open water, long lines, big skies. Learn to leave the surface and come back to it.").WithWater(new WaterSpec())
        .Via(.24f, 0, 60).Via(.4f, 0, 60)
        .Corner(-760, -790, 220, 0, 60).Corner(0, -470, 260, 0, 55).Corner(760, -790, 220, 0, 60)
        .Corner(720, 60, 260, 0, 58).Corner(0, 840, 210, 0, 58).Corner(-720, 60, 260, 0, 60)
        .Cut("Rig Alley", 1600, 2290, 1, 1, 16, SpeedClass.Rated, (.5f, -85, 0, 160))
        .Cut("Pump Row", 3290, 4050, 1, 1, 15, SpeedClass.Overdue, (.5f, -60, 0, 160))
        .Gate(250, 0, 22).Gate(560, 6, 20).Gate(560, 42, 9).Gate(1010, -4, 20).Gate(1230, 0, 18).Gate(1230, -36, 9).Gate(1500, 4, 20).Gate(1960, 0, 20).Gate(2440, -6, 20)
        .Gate(2660, 4, 18).Gate(2660, 38, 9).Gate(3130, 0, 20).Gate(3640, 0, 20).Gate(4150, 6, 20).Gate(4640, 0, 20).Gate(4640, 40, 9)
        .Rig(900, 34, "Old Faithful").Rig(3130, 36, "Number Six").Hull(2830, -36, 6)
        .PadRow(330, 9, PadKind.Slug, PadKind.Hound, PadKind.Slug).Pad(PadKind.Turbo, 575, 42).PadRow(1090, 9, PadKind.Slug, PadKind.Hound).Pad(PadKind.Turbo, 1245, -36).PadRow(1700, 10, PadKind.Hound, PadKind.Slug, PadKind.Hound)
        .Pad(PadKind.Turbo, 2675, 38).PadRow(2500, 10, PadKind.Slug, PadKind.Hound).PadRow(3380, 10, PadKind.Slug, PadKind.Hound, PadKind.Slug).Pad(PadKind.Slug, 380, 0, 1).Pad(PadKind.Turbo, 4655, 40).PadRow(4250, 9, PadKind.Slug, PadKind.Slug)
        .Mark("tanker", 1190, 140, 130, 90, "Marigold").Mark("lighthouse", 540, -110, 26, 0, "The Stump").Mark("flareboom", 1960, -105, 40, 0, "Candle").Mark("pumpjack", 2470, -82, 24).Mark("pumpjack", 2600, -82, 24).Mark("pumpjack", 3560, -92, 24)
        .Mark("sunkentank", 2850, 100, 50).Mark("crane", 3640, -100, 40, 0, "Bent Neck").Mark("wreckyard", 4640, -130, 110, 0, "The Raft").Mark("flareboom", 0, -95, 40)
        .Seed(31).Build();

    static Course Sump2() => new CourseBuilder("sump2", "Dead Fleet", Place.Sump, "Forty tankers went down here in one night. Thread them.").WithWater(new WaterSpec { Swell = .8f })
        .Via(.4f, 0, 46).Via(.65f, 0, 46)
        .Corner(700, 660, 160, 0, 46).Corner(660, -720, 130, 0, 46).Corner(300, 120, 135, 0, 45).Corner(-60, -700, 135, 0, 45).Corner(-420, 60, 150, 0, 45)
        .Corner(-720, 180, 110, 0, 46).Corner(-740, 660, 140, 0, 46)
        .Cut("Split Hull", 520, 1160, -1, -1, 13, SpeedClass.Rated)
        .Cut("Bilge Run", 3480, 4030, -1, -1, 12, SpeedClass.Unsafe)
        .Gate(200, 0, 18).Gate(460, -6, 15).Gate(830, 0, 18).Gate(1210, -5, 15).Gate(1420, 5, 15).Gate(1740, 0, 18).Gate(1740, -32, 8).Gate(2110, 0, 17).Gate(2110, 31, 8).Gate(2420, 5, 15)
        .Gate(2700, 0, 18).Gate(2700, -32, 8).Gate(3010, -5, 15).Gate(3230, 5, 15).Gate(3700, 0, 18).Gate(4180, 0, 18).Gate(4180, -33, 8).Gate(4500, 0, 18)
        .Hull(430, 26, 5).Hull(1180, 26, 6).Hull(1390, -26, 6).Hull(2380, -26, 5).Hull(2970, 26, 6).Hull(3190, -26, 6)
        .PadRow(300, 8, PadKind.Slug, PadKind.Hound, PadKind.Slug).Pad(PadKind.Turbo, 1290, 24).PadRow(1530, 8, PadKind.Hound, PadKind.Slug).Pad(PadKind.Turbo, 1755, -32).Pad(PadKind.Turbo, 2125, 31).PadRow(2300, 8, PadKind.Slug, PadKind.Hound)
        .Pad(PadKind.Turbo, 2715, -32).PadRow(3110, 8, PadKind.Slug, PadKind.Hound, PadKind.Slug).PadRow(3560, 8, PadKind.Hound, PadKind.Slug).Pad(PadKind.Slug, 330, 0, 1).Pad(PadKind.Turbo, 4195, -33).PadRow(4560, 8, PadKind.Slug, PadKind.Slug)
        .Mark("tanker", 480, -160, 150, 90, "Constance").Mark("tanker", 1300, 130, 140, 0, "Second Wife").Mark("wreckyard", 1760, 115, 110, 0, "Bow Stack").Mark("sunkentank", 2110, -85, 50).Mark("crane", 2700, 80, 40, 0, "The Gallows")
        .Mark("tanker", 3100, 135, 140, 0, "Patience").Mark("lighthouse", 3390, -80, 26, 0, "Dim Tom").Mark("flareboom", 3720, 85, 40).Mark("sunkentank", 4180, 95, 50).Mark("pumpjack", 0, 70, 24)
        .Seed(32).Build();

    static Course Sump3()
    {
        var b = new CourseBuilder("sump3", "Burnoff", Place.Sump, "Heavy swell, two decks to jump from, and the other lane close enough to spit at.").WithWater(new WaterSpec { Swell = 1.35f });
        // A dog-bone laid across the field corner to corner.
        CourseBuilder C(float u, float v, float r, float half) => b.Corner(u * .766f - v * .643f, u * .643f + v * .766f, r, 0, half);
        b.Via(.5f, 0, 52).Via(.7f, 0, 52);
        C(-300, -95, 260, 48); C(-940, -300, 170, 44); C(-940, 300, 170, 50); C(-300, 95, 260, 50);
        C(300, 95, 260, 48); C(940, 300, 170, 44); C(940, -300, 170, 50); C(300, -95, 260, 50);
        return b.Cut("Tanker Deck", 520, 1190, -1, -1, 11, SpeedClass.Rated, (.1f, 22, 0, 200), (.37f, 72, 9, 150), (.63f, 72, 10, 150), (.88f, 22, 0, 200)).BranchSurface(118, 300, SurfaceKind.Road).BranchSurface(300, 362, SurfaceKind.Gap)
            .Cut("Flare Deck", 2760, 3440, -1, -1, 11, SpeedClass.Overdue, (.1f, 22, 0, 200), (.37f, 72, 9, 150), (.63f, 72, 10, 150), (.88f, 22, 0, 200)).BranchSurface(118, 300, SurfaceKind.Road).BranchSurface(300, 362, SurfaceKind.Gap)
            .Gate(130, 0, 20).Gate(440, 0, 18).Gate(890, 0, 18).Gate(1310, 0, 20).Gate(1310, -36, 9).Gate(1720, 5, 18).Gate(2240, 0, 20).Gate(2680, 0, 18).Gate(3130, 0, 18).Gate(3570, 0, 20).Gate(3570, -36, 9).Gate(3960, 5, 18).Gate(4380, 0, 20)
            .Rig(1720, 32, "Hot Mary").Rig(3960, 32, "Cold Mary")
            .PadRow(200, 9, PadKind.Slug, PadKind.Hound, PadKind.Slug).PadRow(880, 9, PadKind.Hound, PadKind.Slug).Pad(PadKind.Turbo, 1325, -36).Pad(PadKind.Turbo, 262, 0, 1).PadRow(1560, 9, PadKind.Slug, PadKind.Hound)
            .PadRow(2200, 9, PadKind.Slug, PadKind.Turbo, PadKind.Slug).PadRow(3120, 9, PadKind.Hound, PadKind.Slug).Pad(PadKind.Turbo, 262, 0, 2).Pad(PadKind.Turbo, 3585, -36).PadRow(3820, 9, PadKind.Hound, PadKind.Slug).PadRow(4300, 9, PadKind.Slug, PadKind.Slug)
            .Mark("flareboom", 860, 95, 40, 0, "First Burner").Mark("flareboom", 1420, 100, 40).Mark("flareboom", 3100, 95, 40, 0, "Second Burner").Mark("flareboom", 3660, 100, 40).Mark("tanker", 2000, 140, 130, 0, "Lorelei").Mark("tanker", 4250, 140, 130, 0, "Dorothea")
            .Mark("lighthouse", 1100, 100, 26).Mark("crane", 2700, 90, 40).Mark("pumpjack", 420, 78, 24).Mark("wreckyard", 3340, 120, 100, 0, "The Teeth of It")
            .Seed(33).Build();
    }
}
