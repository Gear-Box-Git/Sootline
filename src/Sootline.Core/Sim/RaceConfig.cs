namespace Sootline.Core;

public enum RaceMode : byte { Race, TimeAttack, Elimination, Teams, Duel, Practice }

public sealed class Entrant
{
    public required string PilotId { get; init; }
    public CraftStats Stats { get; init; } = new();
    /// <summary>Ids of the nine parts the stats came from, by slot, or null for a standard craft. The race never reads it; the picture of the craft does.</summary>
    public string[]? Parts { get; init; }
    /// <summary>Player number, or -1 for a computer pilot. 0 to 3 on one screen, up to 7 over a network.</summary>
    public int Player { get; init; } = -1;
    public int Team { get; init; } = -1;
    /// <summary>Everyone starts with half a tank. A correct duel bet starts you full.</summary>
    public bool FullTurboStart { get; init; }
    public bool HasMast { get; init; } = true;
}

public sealed class RaceConfig
{
    public required Course Course { get; init; }
    public SpeedClass Class { get; init; } = SpeedClass.Rated;
    public RaceMode Mode { get; init; } = RaceMode.Race;
    /// <summary>0 means the course default.</summary>
    public int Laps { get; init; }
    /// <summary>Grid order, front first.</summary>
    public required Entrant[] Entrants { get; init; }
    public bool Weapons { get; init; } = true;
    public ulong Seed { get; init; } = 1;
    public float Countdown { get; init; } = 3.6f;
    /// <summary>Someone who joins late in the race, or null. Used by The Long Haul.</summary>
    /// <summary>Craft that is learning the shield, or -1. If no rocket has come its way for a while from lap 2 on, a rival behind it fires one.</summary>
    public int Drill { get; init; } = -1;
    public HoldBack? Wait { get; init; }
}

/// <summary>
/// Craft waits off the course until Quarry has covered AppearAt (0 to 1) of the race. It then joins Lead metres ahead with Shots loaded
/// and from that tick on races under the same rules as everyone. Grudge is the score its driver holds against the quarry.
/// </summary>
public sealed record HoldBack(int Craft, int Quarry, float AppearAt, float Lead, int Shots, int Grudge);

public sealed record ResultRow(int Craft, string PilotId, int Player, int Place, float Time, float BestLap, int Points, bool DoubledByCharge, bool Finished, int HitsLanded, int Wrecks);
