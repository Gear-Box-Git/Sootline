namespace Sootline.Core;

public enum RaceMode : byte { Race, TimeAttack, Elimination, Teams, Duel, Practice }

public sealed class Entrant
{
    public required string PilotId { get; init; }
    public CraftStats Stats { get; init; } = new();
    /// <summary>Local player 0-3, or -1 for a computer pilot.</summary>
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
}

public sealed record ResultRow(int Craft, string PilotId, int Player, int Place, float Time, float BestLap, int Points, bool DoubledByCharge, bool Finished, int HitsLanded, int Wrecks);
