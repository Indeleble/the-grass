using System;
using System.Linq;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Preview;

/// <summary>The way a trace of a ditch is walked. The one it was drawn in says nothing (hydraulic works rule 3): what
/// is done to a whole trace takes a way of its own, and each ditch the one the ground gives it.</summary>
internal static class DitchDirection
{
    /// <summary>The same trace walked the other way, each mouth with its end.</summary>
    public static DitchTrace Reversed(DitchTrace trace) => trace with
    {
        Stroke = Reversed(trace.Stroke),
        Profile = trace.Profile with
        {
            OpensAtStart = trace.Profile.OpensAtEnd,
            OpensAtEnd = trace.Profile.OpensAtStart,
        },
    };

    /// <summary>Whether the other way of a stroke starts in a cell of lower index, or else goes before it by what
    /// tells them apart. It holds for one of the two ways of a stroke at most.</summary>
    public static bool IsBackwards(Stroke stroke)
    {
        var other = Reversed(stroke);
        var byPoints = Compare(other.Points, stroke.Points, CompareByCell);

        return byPoints != 0
            ? byPoints < 0
            : Compare(other.Primitives, stroke.Primitives, (a, b) => a.SagittaMm.CompareTo(b.SagittaMm)) < 0;
    }

    private static Stroke Reversed(Stroke stroke) => new(
        [.. stroke.Points.ToArray().Reverse()],
        [.. stroke.Primitives.ToArray().Reverse().Select(part => new Primitive(-part.SagittaMm))]);

    // The index of a cell grows with its row and then with its column.
    private static int CompareByCell(StrokePoint a, StrokePoint b) => (
        a.Position.Z / GridResolve.CellSizeMm, a.Position.X / GridResolve.CellSizeMm, a.Position.Z, a.Position.X)
        .CompareTo((
            b.Position.Z / GridResolve.CellSizeMm, b.Position.X / GridResolve.CellSizeMm, b.Position.Z,
            b.Position.X));

    // Two spans of the same length, by the first item in which they differ.
    private static int Compare<T>(ReadOnlySpan<T> first, ReadOnlySpan<T> second, Comparison<T> compare)
    {
        for (var i = 0; i < first.Length; i++)
        {
            if (compare(first[i], second[i]) is var order && order != 0)
            {
                return order;
            }
        }

        return 0;
    }
}
