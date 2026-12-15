using System;
using System.Collections.Generic;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>What the closing of a cancelled order finds around it, which the order does not own.</summary>
internal interface IClosingSurroundings
{
    bool IsRoad(CellIndex cell);

    /// <summary>A building, a road or the footprint of another order, which a batter may not tread.</summary>
    bool IsOccupied(CellIndex cell);

    /// <summary>Water at the level of entry of rule 14: a cut may not be done there.</summary>
    bool IsUnderWater(CellIndex cell);

    bool HasWetStockpile(CellIndex cell);
}

/// <param name="Kept">The cells of the order whose ground stays: those of its finished segments.</param>
/// <param name="Unfinished">The cells of the order that were not done.</param>
/// <param name="EarthCm3">The earth the stores hold, once what the order had reserved is back.</param>
internal sealed record ClosingRequest(
    IReadOnlySet<CellIndex> Kept, IReadOnlySet<CellIndex> Unfinished, StandingWalls Walls, long EarthCm3);

/// <param name="TakesCm3">The earth a fill reserves whole.</param>
/// <param name="GivesCm3">The earth a cut brings to the stockpile.</param>
internal sealed record ClosingBatter(
    ClosingEdgeId Edge, IReadOnlyList<PlannedCell> Cells, long TakesCm3, long GivesCm3);

internal sealed record ClosingPlan(IReadOnlyList<ClosingBatter> Batters, IReadOnlyList<OpenStep> OpenSteps);

/// <summary>The batters that close the borders a cancelled order leaves between what is done and what is not.
/// </summary>
internal sealed class ClosingBatters(
    ITerrainReader terrain,
    IReadOnlyList<Substrate> substrates,
    TerraformingParameters parameters,
    IClosingSurroundings around)
{
    public ClosingPlan Plan(ClosingRequest request)
    {
        _ = (terrain, substrates, parameters, around);
        throw new NotImplementedException();
    }
}
