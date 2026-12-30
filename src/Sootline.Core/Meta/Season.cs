namespace Sootline.Core;

public enum Skill : byte { Steer, AirBrake, Turbo, Rockets, Shield, Reflect, Elimination, Slam, Strike, PassCharge, Teams, Cover, DoubleCharge, GroundCharge, Swell, Gates, WaterWall, Wake, Everything, LongHaul, Duel, Throttle }

/// <summary>
/// One taught thing. Prompt goes on screen with {action} tokens replaced by the player's own button.
/// The prompt clears once DoneOn has happened Times times to Seven (as A, or as B for a strike), or after Seconds.
/// </summary>
public sealed record Lesson(Skill Skill, string Prompt, Ev DoneOn, int Times = 1, float Seconds = 25)
{
    /// <summary>True when this event shows that the craft has done the thing taught. A strike happens to you, everybody sees somebody go out, all else you do yourself.</summary>
    public bool Shows(in RaceEvent e, int me)
    {
        // A rocket thrown back was stopped as well. A slam or a wall of water met with the shield is something else.
        if (DoneOn == Ev.RocketBlocked) return e.A == me && (e.Kind == Ev.RocketReflected || e.Kind == Ev.RocketBlocked && e.Value == 0);
        return e.Kind == DoneOn && (DoneOn == Ev.Strike ? e.B == me : DoneOn is Ev.Eliminated or Ev.Go || e.A == me);
    }
}

public enum GoalKind : byte { Place, Time, TeamPlace }
/// <summary>For Time the target is lap length over class speed times Pace, so it holds for any course shape.</summary>
public sealed record Goal(GoalKind Kind, int Place = 0, float Pace = 0);
public sealed record BonusGoal(Stat Stat, int Count, int Scrap, string Text, bool AtMost = false)
{
    public bool Met(RaceTally t) => AtMost ? t[Stat] <= Count : t[Stat] >= Count;
}
public sealed record SeasonEvent(int Number, int Act, string Name, string CourseId, RaceMode Mode, SpeedClass Class, int Laps, Goal Goal, BonusGoal Bonus, Lesson[] Lessons, float RivalSkill, bool Weapons = true)
{
    public bool Solo => Mode == RaceMode.TimeAttack;
}

public static class SeasonPlan
{
    public static readonly string[] CourseIds = ["stacks1", "stacks2", "stacks3", "works1", "works2", "works3", "sump1", "sump2", "sump3", "haul"];
    public static readonly string[] ActNames = ["The Stacks", "The Works", "The Sump", "The Long Haul"];
    const SpeedClass R = SpeedClass.Rated, O = SpeedClass.Overdue, U = SpeedClass.Unsafe;
    static Goal Top(int n) => new(GoalKind.Place, n);
    public static readonly SeasonEvent[] Events =
    [
        new(1, 1, "First light", "stacks1", RaceMode.Race, R, 0, Top(6), new(Stat.WallKnocks, 6, 30, "Knock the barriers 6 times or fewer", true),
            [new(Skill.Throttle, "Hold {accelerate} to go", Ev.LapDone), new(Skill.Steer, "Steer with {steer}", Ev.LapDone), new(Skill.AirBrake, "Hold {airleft} or {airright} to bite into a tight turn", Ev.LapDone, 1)], 0f, false),
        new(2, 1, "Against the bell", "stacks1", RaceMode.TimeAttack, R, 3, new(GoalKind.Time, Pace: .925f), new(Stat.WallKnocks, 3, 30, "Knock the barriers 3 times or fewer", true),
            [new(Skill.Turbo, "Hold {turbo} on the straight. The tank refills every lap", Ev.TurboOn, 3)], 0, false),
        new(3, 1, "Loose cargo", "stacks2", RaceMode.Race, R, 0, Top(6), new(Stat.RocketHits, 2, 30, "Land 2 rockets"),
            [new(Skill.Rockets, "Fly over a pad, then {fire}. A Slug goes straight, a Hound follows", Ev.Fired, 2)], 0),
        new(4, 1, "Return to sender", "stacks2", RaceMode.Race, O, 0, Top(5), new(Stat.Reflects, 1, 40, "Throw back 1 rocket"),
            [new(Skill.Shield, "Hold {shield} to stop a rocket", Ev.RocketBlocked), new(Skill.Reflect, "Press {shield} as the ring closes to throw it back", Ev.RocketReflected, 1, 40)], .2f),
        new(5, 1, "Last one pays", "stacks3", RaceMode.Elimination, O, 5, Top(5), new(Stat.SlamHits, 2, 40, "Land 2 slams"),
            [new(Skill.Elimination, "Each time the leader starts a lap, last place is out", Ev.Eliminated, 1), new(Skill.Slam, "{slam} shoves everyone beside you", Ev.Slammed, 2)], .38f),
        new(6, 2, "Live wires", "works1", RaceMode.Race, O, 0, Top(5), new(Stat.Passes, 1, 40, "Pass on a charge"),
            [new(Skill.Strike, "Struck! You are faster now, but it bursts at zero", Ev.Strike, 1, 60), new(Skill.PassCharge, "Line up with a rival and {fire} to pass it on", Ev.ChargePassed, 1, 60)], .42f),
        new(7, 2, "Two to a wire", "works2", RaceMode.Teams, O, 0, new(GoalKind.TeamPlace, 2), new(Stat.Covers, 1, 50, "Shield anyone from a rocket"),
            [new(Skill.Teams, "Your points and your partner's count together", Ev.LapDone, 1), new(Skill.Cover, "Hold {shield} beside your partner to cover both", Ev.RocketCovered)], .32f),
        new(8, 2, "Hold your nerve", "works2", RaceMode.Race, O, 0, Top(4), new(Stat.ChargedFinishes, 1, 60, "Finish with a live charge"),
            [new(Skill.DoubleCharge, "Cross the line charged and your points double", Ev.Strike, 1, 60)], .45f),
        new(9, 2, "Lights out", "works3", RaceMode.Elimination, O, 5, Top(5), new(Stat.Grounded, 1, 40, "Ground a charge with a slam"),
            [new(Skill.GroundCharge, "No one to pass to? {slam} grounds the charge", Ev.ChargeGrounded, 1, 60)], .52f),
        new(10, 3, "Bad water", "sump1", RaceMode.Race, O, 0, Top(5), new(Stat.AirTenths, 80, 40, "Spend 8 seconds in the air"),
            [new(Skill.Swell, "Leave a crest flat out to fly. The air is faster than the water", Ev.Launched, 4)], .48f),
        new(11, 3, "The buoy book", "sump1", RaceMode.TimeAttack, O, 3, new(GoalKind.Time, Pace: .935f), new(Stat.GatesMissed, 0, 50, "Miss no buoy gates", true),
            [new(Skill.Gates, "Pass between the red buoys. A miss costs speed", Ev.GatePassed, 4)], 0, false),
        new(12, 3, "Wall to wall", "sump2", RaceMode.Race, O, 0, Top(4), new(Stat.WaterHits, 1, 50, "Catch a rival with a wall of water"),
            [new(Skill.WaterWall, "{slam} on water throws up a wall behind you", Ev.WaterWall, 2)], .5f),
        new(13, 3, "Flat calm, they said", "sump3", RaceMode.Teams, O, 0, new(GoalKind.TeamPlace, 3), new(Stat.Covers, 2, 50, "Shield others twice"),
            [new(Skill.Wake, "Wakes pile up lap by lap. The leader finds smooth water", Ev.LapDone, 1)], .56f),
        new(14, 4, "Old scores", "stacks3", RaceMode.Race, U, 0, Top(4), new(Stat.Wrecks, 0, 50, "Finish without a wreck", true),
            [new(Skill.Everything, "Unsafe class. Brake earlier than you think", Ev.LapDone, 1, 12)], .66f),
        new(15, 4, "Permit night", "works3", RaceMode.Elimination, U, 5, Top(4), new(Stat.Blocks, 2, 50, "Block 2 rockets"), [], .68f),
        new(16, 4, "The Long Haul", "haul", RaceMode.Race, U, 1, Top(1), new(Stat.Overtakes, 10, 80, "Overtake 10 times"),
            [new(Skill.LongHaul, "One run, no laps. Turbo refills at every quarter", Ev.LapDone, 1, 20)], .36f),
    ];
    public static SeasonEvent Get(int number) => Events[number - 1];
    /// <summary>Lesson shown before a first duel.</summary>
    public static readonly Lesson DuelLesson = new(Skill.Duel, "One lap. The loser hands over a part", Ev.Go);

    /// <summary>Second season and later: one class faster, one place stricter, sharper rivals. Later seasons stay at that level.</summary>
    public static SeasonEvent ForSeason(SeasonEvent e, int season) => season <= 1 ? e : e with
    {
        Class = (SpeedClass)Math.Min((int)SpeedClass.Unlicensed, (int)e.Class + 1), RivalSkill = Math.Min(1, e.RivalSkill + .2f),
        Goal = e.Goal.Kind == GoalKind.Time ? e.Goal with { Pace = e.Goal.Pace + .03f } : e.Goal with { Place = Math.Max(1, e.Goal.Place - 1) }
    };
    /// <summary>True once the finale asks for nothing but to get there.</summary>
    public static bool JustArrive(SeasonEvent e, int misses) => e.CourseId == "haul" && misses >= MetaRules.FinalePlaces.Length;
    public static int NeededPlace(SeasonEvent e, int misses) => e.CourseId == "haul" && misses > 0 ? JustArrive(e, misses) ? 8 : MetaRules.FinalePlaces[misses] : Math.Min(e.Goal.Kind == GoalKind.TeamPlace ? 4 : 8, e.Goal.Place + Math.Max(0, misses - MetaRules.EaseAfter));
    public static float NeededTime(SeasonEvent e, float lapLength, int laps, int misses) =>
        lapLength * laps / (Tuning.ClassSpeed[(int)e.Class] * e.Goal.Pace) * (1 + MetaRules.EaseTime * Math.Max(0, misses - MetaRules.EaseAfter));
}

public enum EncounterKind : byte { WorstEnemy, BestAlly }
/// <summary>
/// Who waits near the end of The Long Haul. They hold station until Seven reaches AppearAt of the distance, Lead metres ahead,
/// then race for real to the line under normal rules.
/// </summary>
public sealed record Encounter(string Rival, EncounterKind Kind, int Score, float AppearAt, float Lead, int Shots, Attitude Attitude, string Title, string Card)
{
    public static Encounter Pick(GrudgeState g)
    {
        var rows = g.Rows(); var worst = rows[0]; var best = rows[^1];
        bool ally = worst.Score < 3 && -best.Score > worst.Score;
        // Nobody cares either way: Vex always cares.
        string id = ally ? best.Rival : worst.Score > 0 ? worst.Rival : "vex"; int score = g.Score(id); string name = Speech.Short(id);
        return ally
            ? new(id, EncounterKind.BestAlly, score, .82f, 90, 2, Attitude.For(MetaRules.MinScore), $"{name} waited", $"{name} is holding back to run the last stretch with you.")
            : new(id, EncounterKind.WorstEnemy, score, .82f, 120, 3, Attitude.For(MetaRules.MaxScore), $"{name} is waiting", $"{name} let the pack go by. {Speech.Cap(Speech.Subject(id))} only wants you.");
    }
}

public enum Ending : byte { None, Feuds, Allies, Balanced }
public static class Endings
{
    /// <summary>Rivals it takes. Friends are harder to come by than enemies, so fewer will do.</summary>
    public const int Many = 4, Friends = 3;
    public static int Feuds(GrudgeState g) => g.Rivals.Values.Count(r => r.Score >= 2);
    public static int Allies(GrudgeState g) => g.Rivals.Values.Count(r => r.Score <= -1);
    public static Ending Pick(GrudgeState g) => Feuds(g) >= Many ? Ending.Feuds : Allies(g) >= Friends ? Ending.Allies : Ending.Balanced;
    /// <summary>What the season is heading for, in one line.</summary>
    public static string Outlook(GrudgeState g) => Pick(g) switch
    {
        Ending.Feuds => "Finish now and you finish among enemies.", Ending.Allies => "Finish now and you finish among friends.", _ => "Finish now and the sums come out even."
    };
    public static (string title, string text) Card(Ending e) => e switch
    {
        Ending.Feuds => ("Nobody waves", "The Soot Line is open. Freight runs again, and every hauler on it knows your paint from the marks it left. Yard 9 adds a second lock."),
        Ending.Allies => ("The long bench", "The Soot Line is open. Seven crews share one yard on Fridays, and nobody hauls the Sump alone. Marl buys a bigger kettle."),
        Ending.Balanced => ("Square enough", "The Soot Line is open. You owe some, some owe you, and the ledger closes near nought. In Carrow Reach that counts as peace."),
        _ => ("", "")
    };
}
