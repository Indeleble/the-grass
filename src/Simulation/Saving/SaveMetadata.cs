namespace TheGrass.Simulation.Saving;

public enum SaveKind : byte
{
    Manual,
    Automatic,
}

/// <summary>
/// What the list of saves needs and the header lacks (partida/guardado, "metadata"). It is not part of the state
/// and nothing of it enters the hash.
/// </summary>
public sealed record SaveMetadata
{
    public required string Name { get; init; }

    public required SaveKind Kind { get; init; }

    /// <summary>Made by the host: the simulation neither creates nor reads it.</summary>
    public required string GameId { get; init; }

    public required long Year { get; init; }

    /// <summary>Stable text id of the season.</summary>
    public required string SeasonId { get; init; }

    public required int Day { get; init; }

    public required int SecondOfDay { get; init; }

    /// <summary>Living settlers.</summary>
    public required int Population { get; init; }
}
