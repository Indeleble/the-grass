using System;
using System.Collections.Immutable;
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
    public int CompareTo(ClosingEdgeId other) =>
        Kind != other.Kind ? Kind.CompareTo(other.Kind) : Cell.Value.CompareTo(other.Cell.Value);

    public static bool operator <(ClosingEdgeId left, ClosingEdgeId right) => left.CompareTo(right) < 0;

    public static bool operator >(ClosingEdgeId left, ClosingEdgeId right) => left.CompareTo(right) > 0;

    public static bool operator <=(ClosingEdgeId left, ClosingEdgeId right) => left.CompareTo(right) <= 0;

    public static bool operator >=(ClosingEdgeId left, ClosingEdgeId right) => left.CompareTo(right) >= 0;
}

/// <summary>A border left as it is: the cells of the order beside it, ascending.</summary>
public sealed record OpenStep(ClosingEdgeId Edge, OpenStepCause Cause, ImmutableArray<CellIndex> Cells);

internal static class OpenSteps
{
    /// <summary>Whether a drop is steeper than the steepest earth stands at: 25.00 degrees is not vertical, 25.01
    /// is.</summary>
    /// <param name="riseUnits">In units of elevation.</param>
    public static bool HasVerticalDrop(double riseUnits, double runM, double limitDeg) =>
        riseUnits > ColumnGround.RisePerM(limitDeg) * runM;
}
