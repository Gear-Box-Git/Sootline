namespace Sootline.Core;

public enum Difficulty : byte { Easy, Normal, Hard }

/// <summary>
/// How well a pilot does things, 0 to 1. Physics never changes with it. Around .3 is a beginner, .6 a decent player, .9 an ace.
/// </summary>
public readonly record struct PilotSkill(float Drive, float Aim, float Shield, float Water, float Storm, float Nerve)
{
    public static PilotSkill Flat(float v) => new(v, v, v, v, v, v);
}

/// <summary>
/// Who a rival is. PilotSkill offsets are added to the difficulty's base level. Temper values are 0 to 1 and choose what
/// the pilot wants, never what the craft can do.
/// </summary>
public sealed record RivalProfile
{
    public required string Id { get; init; }
    /// <summary>Offsets from the difficulty's level.</summary>
    public PilotSkill Edge { get; init; }
    /// <summary>Set for test autopilots: ignore difficulty and use exactly this.</summary>
    public PilotSkill? Fixed { get; init; }
    /// <summary>The place this pilot knows best, and how much it adds to Drive there.</summary>
    public Place? Home { get; init; }
    public float HomeEdge { get; init; }

    /// <summary>Wants to shoot and slam at all.</summary>
    public float Aggression { get; init; } = .5f;
    /// <summary>How strongly grudges and debts pick the target, and how long shots are saved for it.</summary>
    public float Vengeance { get; init; } = .4f;
    /// <summary>Likes being beside others and slamming them.</summary>
    public float Slam { get; init; } = .35f;
    /// <summary>Blocks the lane of whoever is behind.</summary>
    public float Defend { get; init; } = .3f;
    /// <summary>Covers and stays near allies.</summary>
    public float Loyalty { get; init; } = .5f;
    /// <summary>Takes dangerous routes and jumps. .5 judges them coldly.</summary>
    public float Daring { get; init; } = .5f;
    /// <summary>Tries for the perfect block instead of the safe early one.</summary>
    public float Showman { get; init; } = .3f;
    /// <summary>Raises the shield on suspicion, and keeps a reserve.</summary>
    public float Caution { get; init; } = .4f;
    /// <summary>How far pressure shakes this pilot.</summary>
    public float Panic { get; init; } = .4f;
    /// <summary>Mistakes made with no pressure at all.</summary>
    public float Sloppy { get; init; } = .4f;
    /// <summary>0 spends turbo by plan, 1 burns it the moment there is some.</summary>
    public float Impulse { get; init; } = .2f;
    /// <summary>Saves the whole tank and lets it go in one long burn on the straightest road of the lap, instead of many short ones.</summary>
    public bool Hoards { get; init; }
    /// <summary>Appetite for pick-ups off the line.</summary>
    public float Greed { get; init; } = .5f;
    /// <summary>Where this pilot likes to shoot from. .5 takes what comes, 1 waits for the long clean shot.</summary>
    public float Range { get; init; } = .5f;
    /// <summary>How often this pilot throws up a wall of water, as a multiple of what the others do.</summary>
    public float Waves { get; init; } = 1;
    /// <summary>How far this pilot trusts the air brakes. 0 lifts instead.</summary>
    public float AirBrake { get; init; } = 1;
    /// <summary>Holds a storm charge late for the boost and the pass.</summary>
    public float ChargeNerve { get; init; } = .5f;

    static readonly Dictionary<string, RivalProfile> All = new RivalProfile[]
    {
        // Proud and precise. Shoots from far off, saves everything for whoever wronged them, and lets nobody by.
        new() { Id = "vex", Edge = new(.06f, .2f, .05f, 0, .05f, .1f), Aggression = .4f, Vengeance = 1, Slam = .3f, Defend = 1, Range = 1, Loyalty = .2f, Daring = .45f, Showman = .3f, Caution = .35f, Panic = .15f, Sloppy = .2f, Impulse = .05f, Greed = .6f, ChargeNerve = .65f },
        // Calm: rarely errs, rarely attacks, always has shield left for a friend.
        new() { Id = "doc", Edge = new(.05f, -.1f, .28f, .02f, .05f, .3f), Aggression = .2f, Vengeance = .15f, Slam = .1f, Defend = .1f, Loyalty = .9f, Daring = .2f, Showman = .1f, Caution = .95f, Panic = 0, Sloppy = .05f, Impulse = 0, Greed = .35f, ChargeNerve = .4f },
        // Quick when left alone. Falls apart with someone behind.
        new() { Id = "hob", Edge = new(.14f, -.05f, -.05f, 0, -.35f, -.3f), Aggression = .35f, Vengeance = .2f, Slam = .15f, Defend = .15f, Loyalty = 1, Daring = .15f, Showman = 0, Caution = .8f, Panic = 1, Sloppy = .45f, Impulse = .45f, Greed = .5f, ChargeNerve = 0 },
        // Takes the jump because the crowd is watching, and waves at it after every pass.
        new() { Id = "silas", Edge = new(.06f, 0, .12f, .03f, 0, .15f), Aggression = .5f, Vengeance = .25f, Slam = .25f, Defend = .3f, Loyalty = .3f, Daring = 1, Showman = 1, Caution = .1f, Panic = .2f, Sloppy = .4f, Impulse = .35f, Greed = .45f, ChargeNerve = .95f },
        // Fast, rude and often in a wall.
        new() { Id = "latch", Edge = new(.07f, -.1f, -.2f, 0, -.1f, .1f), Aggression = 1, Vengeance = .4f, Slam = 1, Defend = .5f, Loyalty = .15f, Daring = .75f, Showman = .15f, Caution = .05f, Panic = .35f, Sloppy = .9f, Impulse = .9f, Greed = .8f, ChargeNerve = .7f },
        // Waits like the weather, then lets the whole tank go in one long burn. In the storm, a master.
        new() { Id = "quill", Hoards = true, Edge = new(0, .05f, .05f, -.08f, .4f, .2f), Home = Place.Works, HomeEdge = .16f, Aggression = .4f, Vengeance = .3f, Slam = .2f, Defend = .3f, Loyalty = .4f, Daring = .4f, Showman = .2f, Caution = .45f, Panic = .1f, Sloppy = .25f, Impulse = .1f, Greed = .4f, ChargeNerve = 1 },
        // Ordinary on dry land. Reads water like print, and throws it at whoever follows.
        new() { Id = "nan", Edge = new(.02f, .05f, .08f, .4f, -.05f, .25f), Home = Place.Sump, HomeEdge = .17f, Waves = 3, Aggression = .45f, Vengeance = .35f, Slam = .45f, Defend = .25f, Loyalty = .5f, Daring = .5f, Showman = .15f, Caution = .4f, Panic = .1f, Sloppy = .25f, Impulse = .1f, Greed = .45f, ChargeNerve = .5f },
        // Stand-ins for a person at the pad. Difficulty does not touch them.
        SevenAverage(), SevenGood(),
    }.ToDictionary(p => p.Id);

    /// <summary>Autopilot that plays like an average person.</summary>
    static RivalProfile SevenAverage() => new() { Id = "seven", Fixed = PilotSkill.Flat(.6f) };
    /// <summary>Autopilot that plays like a good one.</summary>
    static RivalProfile SevenGood() => new() { Id = "seven-good", Fixed = PilotSkill.Flat(.8f), Sloppy = .25f, Panic = .2f };

    /// <summary>Profile by pilot id. Unknown ids drive like an average Seven.</summary>
    public static RivalProfile Get(string id) => All.TryGetValue(id, out var p) ? p : All["seven"];

    /// <summary>Base skill of a rival at each difficulty.</summary>
    public static float Level(Difficulty d) => d switch { Difficulty.Easy => .36f, Difficulty.Normal => .50f, _ => .6f };

    /// <summary>
    /// Base skill for a season event. rivalSkill is SeasonEvent.RivalSkill, 0 to 1: how far into the story the field is.
    /// The player's difficulty shifts the whole season; on Normal the first event is gentler than a quick race on Easy.
    /// </summary>
    public static float Level(float rivalSkill, Difficulty d) => Math.Clamp(.22f + .4f * MathX.Clamp01(rivalSkill) + d switch { Difficulty.Easy => -.16f, Difficulty.Normal => 0, _ => .14f }, .08f, .92f);

    public PilotSkill SkillAt(Difficulty d, Place place) => SkillAt(Level(d), place);
    /// <summary>The seat's skills at this base level and place.</summary>
    public PilotSkill SkillAt(float level, Place place)
    {
        if (Fixed is { } f) return f;
        float b = level; static float C(float v) => Math.Clamp(v, .05f, 1f);
        float home = Home == place ? HomeEdge : 0;
        return new(C(b + Edge.Drive + home), C(b + Edge.Aim), C(b + Edge.Shield), C(b + Edge.Water), C(b + Edge.Storm), C(b + Edge.Nerve));
    }
}

/// <summary>What a rival brings into one race. The meta layer fills it from grudges; arrays are indexed by craft.</summary>
public sealed class RivalMind
{
    /// <summary>Same number and meaning as the grudge list: -3 (firm ally) to +5 (feud).</summary>
    public float[] Grudge { get; }
    /// <summary>Hits this rival still means to land on each craft. Goes up when hit and down when repaid.</summary>
    public float[] Debt { get; }
    public Difficulty Difficulty { get; init; } = Difficulty.Normal;
    /// <summary>Base skill for this race, 0 to 1. Null takes the difficulty's own level. Season races set it from SeasonEvent.RivalSkill.</summary>
    public float? Level { get; set; }
    public RivalMind(int craft, Difficulty difficulty = Difficulty.Normal) { Grudge = new float[craft]; Debt = new float[craft]; Difficulty = difficulty; }

    /// <summary>At or below this a rival holds fire and offers cover.</summary>
    public const float AllyAt = -1.5f;
    public bool Ally(int craft) => Grudge[craft] <= AllyAt;
}
