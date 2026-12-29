using System.Numerics;
namespace Sootline.Core;

public static partial class CourseLibrary
{
    /// <summary>Flare Row: the first course. Long flowing curves, a pipework high road and a straight where turbo decides it.</summary>
    static Course Stacks1() => new CourseBuilder("stacks1", "Flare Row", Place.Stacks, "Fast, wet and honest. The long straight belongs to whoever saved their turbo.")
        .Node3(0, 10, 500, 14).Node3(0, 10, 100, 14).Node3(0, 10, -300, 14).Node3(60, 12, -640, 13)
        .Node3(300, 16, -860, 13).Node3(620, 20, -880, 13).Node3(860, 24, -700, 13).Node3(900, 26, -400, 14)
        .Node3(760, 24, -160, 13).Node3(700, 18, 100, 13).Node3(860, 14, 330, 13).Node3(1010, 12, 560, 13)
        .Node3(930, 10, 850, 13).Node3(640, 8, 960, 14).Node3(330, 8, 1010, 14).Node3(80, 9, 860, 13)
        .PadRow(520, 6, PadKind.Slug, PadKind.Hound, PadKind.Slug)
        .PadRow(1650, 6, PadKind.Hound, PadKind.Slug)
        .PadRow(2700, 6, PadKind.Slug, PadKind.Turbo, PadKind.Hound)
        .PadRow(3700, 6, PadKind.Slug, PadKind.Hound)
        .Build();
}
