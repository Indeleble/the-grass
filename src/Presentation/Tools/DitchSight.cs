using System;
using System.Collections.Generic;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.World.Terrain;

#pragma warning disable CS9113, CA1822 // Signatures only: the next commit gives them their behaviour.

namespace TheGrass.Presentation.Tools;

/// <summary>What the view draws of the plan of ditches.</summary>
/// <param name="IsPending">The plan is that of another tool than the open one.</param>
public sealed record DitchDrawing(PlanPieceSet Pieces, bool IsPending)
{
    public IReadOnlyList<PlanMark> Marks { get; init; } = [];
}

/// <summary>What is shown of a plan of ditches (story obras-hidraulicas 016b).</summary>
public sealed class DitchSight(DitchToolFeed feed, DitchOptions options, GridShape shape, QuantityFormatter quantities)
{
    public string? CursorText => null;

    public void Refresh()
    {
    }

    public DitchDrawing? TakeDrawing() => feed.TakeDrawing();
}
