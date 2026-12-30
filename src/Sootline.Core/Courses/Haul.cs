using System.Numerics;
namespace Sootline.Core;

public static partial class CourseLibrary
{
    static Course Haul()
    {
        var b = new CourseBuilder("haul", "The Long Haul", Place.Haul, "From the first gate to the last light. No laps, no pits, no turning back.", closed: false).Storm().Runoff(520);
        // The Stacks
        b.Corner(0, 9000, 0, 10, 15).Via(.4f, 10, 15).Corner(0, 7600, 220, 14, 13).Corner(640, 7150, 190, 28, 13).Corner(560, 6300, 170, 20, 13).Corner(-280, 6100, 230, 38, 13)
         .Corner(-420, 5200, 210, 22, 13).Corner(-1450, 4950, 200, 44, 13).Corner(-1700, 3500, 240, 24, 14)
         .Via(.2f, 20, 15).Via(.42f, 20, 15).Via(.445f, 27, 15).Via(.47f, 20, 15).Via(.7f, 22, 14).Corner(1650, 3500, 190, 26, 13).Corner(1650, 4100, 190, 38, 13).Corner(1080, 4100, 190, 52, 13).Via(.45f, 66, 13);
        // The Works
        b.Corner(1100, 2450, 300, 92, 19).Corner(-300, 1900, 380, 120, 19).Corner(-400, 700, 400, 104, 20).Corner(1300, 150, 400, 150, 19).Corner(1500, -1000, 300, 196, 19)
         .Via(.4f, 196, 20).Corner(0, -1400, 1900, 196, 20).Via(.6f, 196, 20).Corner(-1500, -1300, 300, 200, 19).Corner(-1600, -2700, 330, 250, 19).Corner(-300, -3100, 320, 236, 19).Corner(-100, -4000, 260, 262, 18)
         .Corner(860, -4400, 200, 250, 17);
        // The Drop
        b.Via(.2f, 246, 16).Corner(1320, -5080, 210, 190, 15).Via(.2f, 184, 15).Via(.75f, 112, 15).Corner(820, -5760, 220, 104, 15);
        // The Sump: a spiral that winds in on the lighthouse.
        const float cx = 0, cz = -7500; void S(float x, float z, float r, float half) => b.Corner(cx + x, cz - z, r, 0, half);
        b.Via(.12f, 98, 15).Via(.2f, 92, 15).Via(.34f, 40, 15).Via(.4f, 32, 15).Via(.54f, 4, 15).Via(.6f, 3, 15).Via(.68f, 0, 50);
        S(820, 820, 260, 56); S(-820, 820, 260, 56); S(-820, -790, 260, 56); S(490, -790, 230, 56); S(480, 470, 210, 60); S(-470, 450, 200, 64); S(-460, -420, 170, 58); S(350, -430, 0, 58);
        b.WithWater(new WaterSpec { Centre = new(cx, cz) }).Surface(28890, 99999, SurfaceKind.Water).Zone(0, 12600, Place.Stacks).Zone(12600, 27500, Place.Works).Zone(27500, 99999, Place.Sump);

        b.Cut("Slagway", 1800, 2510, -1, -1, 7.5f, SpeedClass.Rated, (.5f, 0, 36, 200)).Cut("Coke Row", 4290, 5080, -1, -1, 7.5f, SpeedClass.Overdue)
         .Cut("Cable Run", 13850, 14900, 1, 1, 9, SpeedClass.Rated, (.5f, 0, 128, 200)).Cut("Lineman's Cut", 16700, 17720, -1, -1, 8, SpeedClass.Unsafe)
         .Cut("Short Drop", 26060, 26960, -1, -1, 8, SpeedClass.Overdue).Cut("Drowned Street", 30860, 31890, -1, -1, 16, SpeedClass.Rated, (.5f, 135, 0, 200));
        // Pick-ups come in waves about nine seconds apart at Unsafe. Turbo always lies off the short line.
        for (int i = 0; i < 31; i++)
        {
            float s = 800 + i * 900;
            if (i % 3 == 1) b.PadRow(s, 6, PadKind.Hound, PadKind.Slug).Pad(PadKind.Turbo, s + 260, i % 2 == 0 ? 9 : -9); else b.PadRow(s, 6.5f, PadKind.Slug, i % 2 == 0 ? PadKind.Turbo : PadKind.Hound, PadKind.Slug);
        }
        for (float s = 29300; s < 36900; s += 850) b.PadRow(s, 9, PadKind.Hound, PadKind.Slug, PadKind.Turbo, PadKind.Slug, PadKind.Hound);
        // Gates. None between 34300 and 36700: that water is the stage for the last encounter.
        b.Gate(29200, 0, 24).Gate(30060, 0, 20).Gate(30060, -36, 9).Gate(30650, 0, 20).Gate(31370, 0, 20).Gate(32100, 0, 20).Gate(32870, 0, 20).Gate(32870, -36, 9).Gate(33500, 0, 20).Gate(34050, 0, 20).Gate(36880, 0, 22);
        b.Rig(30400, 36, "Gatepost").Hull(32200, 30, 7).Hull(32480, -30, 7).Rig(33650, 36, "Widowmaker");
        b.Mark("overpass", 500, 0, 44, 0, "Yard Gate").Mark("billboard", 1390, -52, 26, 0, "Last Chance Fuel").Mark("chimneys", 2150, 90, 70, 0, "The Clerks").Mark("silo", 2980, 65, 44).Mark("trussbridge", 3400, 0, 36).Mark("craneyard", 3810, -95, 100, 0, "Big Reach")
         .Mark("pipetunnel", 5300, 0, 34, 0, "The Gullet").Mark("tankfarm", 6300, 120, 120, 0, "Sweetwater Tanks").Mark("flarestack", 7700, 44, 16, 0, "Flare Mile").Mark("flarestack", 8100, 44, 16).Mark("flarestack", 8500, 44, 16).Mark("flarestack", 8900, 44, 16).Mark("flarestack", 9300, 44, 16)
         .Mark("trussbridge", 9700, 0, 40).Mark("silo", 11080, 160, 60, 0, "The Corkscrew").Mark("overpass", 12560, 0, 44, 0, "City Limit")
         .Mark("substation", 12900, 95, 80, 0, "First Hum").Mark("giantpylon", 13600, -62, 36).Mark("coolingtower", 14360, -115, 100, 0, "The Sisters").Mark("lightningarray", 15000, 0, 62, 0, "The Fence").Mark("transformeryard", 15500, -115, 110, 0, "Hum Yard Nine").Mark("coilring", 16400, 0, 56)
         .Mark("controlhouse", 18270, 60, 30, 0, "Dam Office").Mark("dam", 19700, 0, 1500, 0, "Mother Dam").Mark("giantpylon", 21150, -65, 36).Mark("lightningarray", 21900, 0, 60).Mark("coolingtower", 22480, -115, 100, 0, "Cold Kettle").Mark("coilring", 24200, 0, 54, 0, "Summit Ring").Mark("giantpylon", 25000, 60, 40, 0, "Highest Wire")
         .Mark("substation", 26530, 90, 80, 0, "Fall Line").Mark("crane", 28400, 0, 50, 0, "The Slipway").Mark("tanker", 29800, 145, 140, 0, "Unready")
         .Mark("flareboom", 31370, 105, 40).Mark("wreckyard", 32870, 125, 110, 0, "The Pile").Mark("pumpjack", 33400, 82, 24).Mark("lighthouse", 34490, 170, 40, 0, "The Last Light");
        return b.Seed(41).Build();
    }
}
