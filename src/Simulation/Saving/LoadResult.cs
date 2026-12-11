namespace TheGrass.Simulation.Saving;

/// <summary>Why a save can or cannot be loaded (partida/guardado, rule 25).</summary>
public enum LoadStatus
{
    Read,
    Damaged,
    NewerVersion,
    OlderVersionUnsupported,
}

/// <summary>What reading a save gave. Reading changes nothing of the game being played.</summary>
/// <param name="File">Present only if <paramref name="Status"/> is <see cref="LoadStatus.Read"/>.</param>
/// <param name="Detail">The technical reason of a rejection, for the folded detail of its message.</param>
public sealed record LoadResult(LoadStatus Status, SaveFile? File, string? Detail);
