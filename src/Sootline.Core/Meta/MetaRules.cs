namespace Sootline.Core;

/// <summary>Every number outside the race itself: grudges, scrap, season, saves. Race numbers live in Tuning.</summary>
public static class MetaRules
{
    public const string Seven = "seven";

    // Solo grudges
    public const int MinScore = -3, MaxScore = 5, DuelAt = 4;
    /// <summary>A race can move one rival this far at most, counted from their score on the grid.</summary>
    public const int RaceSwing = 2;
    /// <summary>Taking a hit and not hitting back cools that rival by one after the race, down to here. Being shot makes no friends: going below takes a rocket stopped and not answered, a shield raised for them, a part given back, or a team race won together.</summary>
    public const int LetGoFloor = 0;
    /// <summary>Stopping a rival's rocket with the shield and not hitting them in that race is a deed, not luck, so it goes one step further.</summary>
    public const int HeldFloor = -1;
    /// <summary>Grudges below this cool by one after a race in which Seven left them alone. From here up they are remembered.</summary>
    public const int CoolBelow = 2;
    /// <summary>Races a rival waits after a duel before asking for another.</summary>
    public const int DuelCooldown = 2;
    /// <summary>Races after any duel that cannot end in another one.</summary>
    public const int DuelRest = 1;
    /// <summary>A duel settles the old score to zero. The choice about the part is then the new score.</summary>
    public const int SettledScore = 0, FitScore = 3, SellScore = 3, ReturnScore = -2, TieScore = 3;
    /// <summary>
    /// A rival's skill in a duel, by act. It falls because their craft improves by a part an act, the classes get faster and there is no pack to hold them up.
    /// Set so that an average player wins about three duels in five in every act.
    /// </summary>
    public static readonly float[] DuelSkill = [.67f, .52f, .43f, .31f];
    /// <summary>Added in every season after the first, the same step the races take.</summary>
    public const float DuelSkillLater = .2f;
    public const int MaxScars = 12, MaxScarsPerRacePair = 3, ScarSpots = 24;

    // Party grudges
    public const int MaxMarks = 3, PartyDuelAt = 2, PaybackPoints = 2, HitPoints = 1;
    /// <summary>Races that must be run between two party duels. The largest debt waits and only grows dearer.</summary>
    public const int PartyDuelRest = 1;
    public const float PaybackTurbo = .8f, PartyDuelLimit = 60f;

    // Scrap
    public static readonly int[] ActPurse = [140, 180, 220, 280];
    public static readonly float[] PlaceShare = [1f, .8f, .68f, .58f, .5f, .42f, .36f, .3f];
    public const float MissShare = .6f, ReplayShare = .4f, SellShare = .5f;
    public const int StartScrap = 120;

    // Season
    /// <summary>From the second miss on, every miss eases the target one place (or 4% of time).</summary>
    public const int EaseAfter = 1;
    /// <summary>After this many finished misses Marl signs you through. The finale eases instead.</summary>
    public const int VouchAfter = 3;
    public const float EaseTime = .04f;
    /// <summary>Place needed in The Long Haul after 0, 1 and 2 misses. After that, reaching the sea is enough. One run takes six minutes, so it eases fast.</summary>
    public static readonly int[] FinalePlaces = [1, 3, 5];
    public const int GridSlotSeven = 5;
}

/// <summary>How to talk about each racer. Seven and players are never given a pronoun beyond "they".</summary>
public static class Speech
{
    public const string Marl = "marl";
    static bool She(string id) => id is "vex" or "latch" or "nan" or Marl;
    static bool He(string id) => id is "doc" or "hob" or "silas" or "quill";
    public static string Subject(string id) => She(id) ? "she" : He(id) ? "he" : "they";
    public static string Object(string id) => She(id) ? "her" : He(id) ? "him" : "them";
    /// <summary>"her left engine" for Vex and "Vex's left engine", so a name is not said twice in one line. Other things keep their name.</summary>
    public static string Of(string id, string thing) => thing.StartsWith(Short(id) + "'s ") ? (She(id) ? "her" : He(id) ? "his" : "their") + thing[(Short(id).Length + 2)..] : thing;
    public static string Short(string id) => id == Marl ? "Marl" : Array.Find(Pilots.All, p => p.Id == id)?.Short ?? id;
    public static string Cap(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];
    public static string Signed(int v) => v > 0 ? "+" + v : v.ToString();
    /// <summary>"with a Hound", "with a slam".</summary>
    public static string Means(MarkKind k) => k switch
    {
        MarkKind.Slug => "with a Slug", MarkKind.Hound => "with a Hound", MarkKind.Slam => "with a slam",
        MarkKind.WaterWall => "with a wall of water", MarkKind.Charge => "with a live charge", _ => "with a rocket"
    };
}

public enum MarkKind : byte { Rocket, Slug, Hound, Slam, WaterWall, Charge, Favour, PartFitted, PartSold, PartReturned, Duel, Opening, LetGo, Cooled, Square }

/// <summary>Turns raw race events into hits that count. Shared by solo and party so both agree on what leaves a mark.</summary>
public sealed class HitReader
{
    readonly MarkKind[] _rocket = new MarkKind[128];
    /// <summary>True for a rocket, slam, water wall or passed charge that hurt someone. Bumps and lightning never count.</summary>
    public bool TryRead(in RaceEvent e, out MarkKind kind, out bool reflected)
    {
        kind = MarkKind.Rocket; reflected = false;
        switch (e.Kind)
        {
            // RocketHit only carries the rocket's id, so remember what was fired.
            case Ev.Fired when e.C >= 0: _rocket[e.C & 127] = (PadKind)(int)e.Value == PadKind.Hound ? MarkKind.Hound : MarkKind.Slug; return false;
            case Ev.RocketHit: reflected = e.Value >= .5f; if (e.C >= 0) kind = _rocket[e.C & 127]; if (reflected) kind = MarkKind.Rocket; break;
            case Ev.SlamHit: kind = MarkKind.Slam; break;
            case Ev.WaterWallHit: kind = MarkKind.WaterWall; break;
            case Ev.ChargeBurst: kind = MarkKind.Charge; break;
            default: return false;
        }
        return e.A >= 0 && e.B >= 0 && e.A != e.B;
    }
}
