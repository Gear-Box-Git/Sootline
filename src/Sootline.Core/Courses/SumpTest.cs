using System.Numerics;
namespace Sootline.Core;

public static partial class CourseLibrary
{
    /// <summary>Proving water for wakes, walls and Sump scenery. One open straight, one tight bend, a slalom and a wide S.</summary>
    static Course SumpTest() => new CourseBuilder("sumptest", "Proving water", Place.Sump, "Everything you throw at it is still there next lap.")
        .Node3(0, 0, 640, 52).Node3(0, 0, 300, 50).Node3(-10, 0, -60, 48).Node3(40, 0, -430, 46)
        .Node3(230, 0, -700, 48).Node3(540, 0, -780, 50).Node3(790, 0, -600, 48).Node3(760, 0, -300, 46)
        .Node3(560, 0, -80, 46).Node3(570, 0, 190, 48).Node3(770, 0, 420, 48).Node3(740, 0, 710, 50)
        .Node3(480, 0, 850, 52).Node3(180, 0, 830, 52)
        .WithWater(new WaterSpec { Centre = new Vector2(380, 40), Size = 2048, BaseY = 0, Swell = 1f })
        .Gate(420, -8, 17).Gate(860, 8, 17).Gate(1240, -6, 16).Gate(1640, 8, 17).Gate(2020, -8, 17).Gate(2360, 6, 16)
        .Gate(2740, -8, 17).Gate(3120, 8, 17).Gate(3560, 0, 18)
        .Block(700, 34, 3.2f, 40, "rigleg").Block(700, -34, 3.2f, 40, "rigleg").Block(745, 34, 3.2f, 40, "rigleg").Block(745, -34, 3.2f, 40, "rigleg")
        .Block(1480, -32, 9, 16, "tanker").Block(1500, -36, 9, 16, "tanker").Block(2200, 28, 1.6f, 9, "pile").Block(2212, 31, 1.6f, 7, "pile")
        .Block(2224, 28, 1.6f, 10, "pile").Block(2900, 30, 6, 8, "wreck").Block(3340, -30, 6, 8, "wreck")
        .PadRow(560, 8, PadKind.Slug, PadKind.Turbo, PadKind.Hound).PadRow(1800, 8, PadKind.Hound, PadKind.Slug).PadRow(3000, 8, PadKind.Slug, PadKind.Turbo)
        .Mark("rig", 723, 0, 80, 0, "Old Margaret").Mark("rig", 300, 230, 60, 20).Mark("rig", 1900, 260, 60, -30).Mark("rig", 3400, 210, 70, 10)
        .Mark("tanker", 250, -190, 190, 12, "Patient Wife").Mark("tanker", 1450, -150, 170, 60).Mark("tanker", 2600, -170, 160, -25)
        .Mark("crane", 950, -110, 55, 40).Mark("crane", 2300, 120, 50, -70).Mark("pumpjack", 500, 90, 14, 30).Mark("pumpjack", 1250, 95, 14, 120)
        .Mark("pumpjack", 2500, 90, 14, -50).Mark("tank", 1050, 120, 24).Mark("tank", 3200, -120, 28).Mark("tank", 3250, -165, 20)
        .Seed(61).Build();
}
