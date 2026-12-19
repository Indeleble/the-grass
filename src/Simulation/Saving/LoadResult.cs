using System.Collections.Generic;
using TheGrass.Simulation.Loop;

namespace TheGrass.Simulation.Saving;

/// <summary>Why a save can or cannot be loaded (partida/guardado, rule 25).</summary>
public enum LoadStatus
{
    Read,
    Damaged,
    NewerVersion,
    OlderVersionUnsupported,

    /// <summary>The save is in a new world, which can take the place of the one being played.</summary>
    Loaded,

    /// <summary>The save uses content this run does not have.</summary>
    MissingContent,

    /// <summary>The mods are not those of the save, and the load does not go on.</summary>
    ModsDiffer,

    /// <summary>The <c>data/</c> of this run is not that of the save, and the load does not go on.</summary>
    DataDiffers,
}

/// <summary>What reading or loading a save gave. Neither changes anything of the game being played.</summary>
/// <param name="File">Present if the file could be read.</param>
/// <param name="Detail">The technical reason of a rejection, for the folded detail of its message.</param>
public sealed record LoadResult(LoadStatus Status, SaveFile? File, string? Detail)
{
    /// <summary>The new world; present only if <see cref="Status"/> is <see cref="LoadStatus.Loaded"/>.</summary>
    public SimulationWorld? World { get; init; }

    /// <summary>The section that was rejected, if the rejection is of one.</summary>
    public string? Section { get; init; }

    public IReadOnlyList<MissingContentId> Missing { get; init; } = [];

    /// <summary>What differs; present only if <see cref="Status"/> is <see cref="LoadStatus.ModsDiffer"/>.</summary>
    public ModSetReport? Mods { get; init; }

    /// <summary>A loaded game starts paused, at 1x: the speed is the business of whoever runs the steps.</summary>
    public bool EntersPaused => Status == LoadStatus.Loaded;
}
