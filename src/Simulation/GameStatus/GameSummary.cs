using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Session;

/// <summary>What the final screen shows (partida/inicio-y-fin, rule 12): facts of the game, with no score.</summary>
public sealed record GameSummary
{
    public required string Seed { get; init; }

    public required int MapSizeM { get; init; }

    public required WorldDate ExtinctionDate { get; init; }

    public required long DaysLived { get; init; }

    public required int PeakPopulation { get; init; }

    /// <summary>Born during the game, founders aside.</summary>
    public required int Born { get; init; }

    /// <summary>Deceased, founders included.</summary>
    public required int Dead { get; init; }

    public required string LastSettlerName { get; init; }

    public required int LastSettlerAgeYears { get; init; }
}
