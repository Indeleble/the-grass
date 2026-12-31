using System;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Preview;

/// <summary>The way a trace of a ditch is walked. The one it was drawn in says nothing (hydraulic works rule 3): what
/// is done to a whole trace takes a way of its own, and each ditch the one the ground gives it.</summary>
internal static class DitchDirection
{
    /// <summary>A trace as it is built, with its order and what the rules say of it.</summary>
    internal readonly record struct Run(DitchTrace Trace, DitchTraceOrder Order, DitchSurveyResult Result);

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

    /// <summary>The ditch of a trace, the way the ground gives it (rule 3).</summary>
    // The bed only falls from the first face, so a ditch starts at its higher end; with both as high, at the one that
    // digs less, and then at the one in the cell of lower index.
    public static Run Downhill(DitchTrace trace, DitchSurvey survey)
    {
        var ahead = RunOf(trace, survey);
        var grounds = ahead.Result.RunGrounds;
        if (grounds.Count == 0 || grounds[0].Units > grounds[^1].Units)
        {
            return ahead;
        }

        var back = RunOf(Reversed(trace), survey);

        return grounds[0].Units < grounds[^1].Units || CostOf(back).CompareTo(CostOf(ahead)) < 0 ? back : ahead;
    }

    // A way that cannot be built costs more than any that can.
    private static (bool IsRefused, long ExcavatedCm3, bool IsBackwards) CostOf(Run run) =>
        (run.Result.Findings.Count > 0, run.Result.Excavated.CubicCentimetres, IsBackwards(run.Trace.Stroke));

    private static Run RunOf(DitchTrace trace, DitchSurvey survey)
    {
        var (order, result) = Surveyed(trace, survey);

        return new(trace, order, result);
    }

    // The command takes a bed, not a depth: a first survey tells the shore the intake is measured from.
    private static (DitchTraceOrder Order, DitchSurveyResult Result) Surveyed(DitchTrace trace, DitchSurvey survey)
    {
        var order = BuildDitches.TraceOf(trace.Stroke, trace.TypeId, trace.Profile, trace.Slope, [], []);
        var result = survey.Examine(order, checksFaces: false);
        if (trace.IntakeDepthUnits is not { } intake || result.RunGrounds is not [var shore, ..])
        {
            return (order, result);
        }

        order = order with { Pins = [new PinnedBed(0, new Elevation(shore.Units - intake))] };

        return (order, survey.Examine(order, checksFaces: false));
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
