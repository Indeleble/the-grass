using System;
using System.Collections.Immutable;
using System.IO;
using TheGrass.Simulation.Hashing;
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
    public static void Save(ICanonicalWriter writer, ImmutableArray<OpenStep> steps)
    {
        writer.WriteCount(steps.Length);
        foreach (var (edge, cause, cells) in steps)
        {
            writer.Write(edge.Cell.Value);
            writer.Write((byte)edge.Kind);
            writer.Write((byte)cause);
            writer.WriteCount(cells.Length);
            foreach (var cell in cells)
            {
                writer.Write(cell.Value);
            }
        }
    }

    /// <exception cref="InvalidDataException">No save writes this.</exception>
    public static ImmutableArray<OpenStep> Load(ICanonicalReader reader)
    {
        var steps = new OpenStep[reader.ReadCount()];
        for (var at = 0; at < steps.Length; at++)
        {
            var cell = reader.ReadInt32();
            var kind = (SegmentKind)reader.ReadByte();
            var cause = (OpenStepCause)reader.ReadByte();
            var cells = new CellIndex[reader.ReadCount()];
            for (var i = 0; i < cells.Length; i++)
            {
                cells[i] = CellAt(reader.ReadInt32());
            }

            if (!Enum.IsDefined(kind) || !Enum.IsDefined(cause))
            {
                throw new InvalidDataException($"An open step has no such kind ({kind}) or cause ({cause}).");
            }

            steps[at] = new OpenStep(new ClosingEdgeId(CellAt(cell), kind), cause, [.. cells]);
        }

        return [.. steps];
    }

    private static CellIndex CellAt(int value) => value >= 0
        ? new CellIndex(value)
        : throw new InvalidDataException($"{value} is not a cell of an open step.");

    /// <summary>Whether a drop is steeper than the steepest earth stands at: 25.00 degrees is not vertical, 25.01
    /// is.</summary>
    /// <param name="riseUnits">In units of elevation.</param>
    public static bool HasVerticalDrop(double riseUnits, double runM, double limitDeg) =>
        riseUnits > ColumnGround.RisePerM(limitDeg) * runM;
}
