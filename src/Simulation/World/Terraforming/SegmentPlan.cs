using System;
using System.Collections.Generic;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>A cell of an order: the level it has and the level the order asks for.</summary>
public readonly record struct PlannedCell(CellIndex Cell, Elevation Current, Elevation Target);

public enum SegmentKind
{
    Cut,
    Fill,
}

/// <summary>A part of an order that changes the ground in one go (terraforming, rule 3).</summary>
/// <param name="Id">Its position in the plan.</param>
/// <param name="Cells">In canonical order, only those that change.</param>
public sealed record PlannedSegment(int Id, SegmentKind Kind, IReadOnlyList<PlannedCell> Cells);

/// <summary>The segments of an order.</summary>
public sealed class SegmentPlan
{
    public IReadOnlyList<PlannedSegment> Segments => throw new NotImplementedException();

    public static SegmentPlan Of(
        GridShape shape, TerraformingParameters parameters, ReadOnlySpan<PlannedCell> cells) =>
        throw new NotImplementedException();
}
