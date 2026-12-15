using System.Collections.Generic;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>
/// The cells of the ground meant for water, as generation hands them over (ADR-0009): beds and hollows, never the
/// water itself. Derived from the seed, so never saved. Every list is by cell index.
/// </summary>
public sealed record InitialStaticWater
{
    public IReadOnlyList<CellIndex> Channel { get; init; } = [];

    public IReadOnlyList<CellIndex> Wadis { get; init; } = [];

    public IReadOnlyList<CellIndex> Meanders { get; init; } = [];

    /// <summary>The hollow of the start pond with its connection to the channel.</summary>
    public IReadOnlyList<CellIndex> Pond { get; init; } = [];

    /// <summary>The cells of the edge where the channel comes in.</summary>
    public IReadOnlyList<CellIndex> Entries { get; init; } = [];

    /// <summary>The cells of the edge where the channel goes out.</summary>
    public IReadOnlyList<CellIndex> Exits { get; init; } = [];
}
