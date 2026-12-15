using System;
using System.Collections.Generic;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>Why a border that needed a closing batter is left as an open step (terraforming, rule 12).</summary>
public enum OpenStepCause : byte
{
    BetweenRoads,
    NotLanding,
    Treads,
    LosesSupport,
    UnderWater,
    NoEarth,
}

/// <summary>A border: the kept cell it grows from and whether its batter cuts or fills. Cuts go before fills,
/// each by cell: the order the closings are worked out in.</summary>
public readonly record struct ClosingEdgeId(CellIndex Cell, SegmentKind Kind) : IComparable<ClosingEdgeId>
{
    public int CompareTo(ClosingEdgeId other) => throw new NotImplementedException();

    public static bool operator <(ClosingEdgeId left, ClosingEdgeId right) => left.CompareTo(right) < 0;

    public static bool operator >(ClosingEdgeId left, ClosingEdgeId right) => left.CompareTo(right) > 0;

    public static bool operator <=(ClosingEdgeId left, ClosingEdgeId right) => left.CompareTo(right) <= 0;

    public static bool operator >=(ClosingEdgeId left, ClosingEdgeId right) => left.CompareTo(right) >= 0;
}

/// <summary>A border left as it is: the cells of the order beside it.</summary>
internal sealed record OpenStep(ClosingEdgeId Edge, OpenStepCause Cause, IReadOnlyList<CellIndex> Cells);

internal static class OpenSteps
{
    public static bool HasVerticalDrop(double riseUnits, double runM, double limitDeg) =>
        throw new NotImplementedException();
}
