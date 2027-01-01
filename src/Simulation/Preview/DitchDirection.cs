using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Preview;

/// <summary>The way a trace of a ditch is walked. The one it was drawn in says nothing (hydraulic works rule 3): what
/// is done to a whole trace takes a way of its own, and each ditch the one the ground gives it.</summary>
internal static class DitchDirection
{
    /// <summary>A trace as it is built, with its order and what the rules say of it.</summary>
    internal readonly record struct Run(
        DitchTrace Trace, DitchTraceOrder Order, DitchSurveyResult Result, bool IsLevel)
    {
        /// <summary>Whether it leaves a step where it carries on from another ditch.</summary>
        public bool MissesJoint { get; init; }

        /// <summary>Whether its first bed, if it has one fixed, is there to meet the ditch it carries on from.</summary>
        public bool IsMatching { get; init; }

        /// <summary>The intake it was given to meet the ditch it carries on from; null if it was given none.</summary>
        public int? JointIntakeUnits =>
            IsMatching && Order.Pins is [var first] ? Result.RunGrounds[0].Units - first.Bed.Units : null;
    }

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
    // leaves no step at a joint, then at the one that digs less, and then at the one in the cell of lower index.
    // An intake chosen at a joint does not turn it: the player changes the one that was told.
    public static Run Downhill(DitchTrace trace, DitchSurvey survey, DitchJoints joints)
    {
        var ahead = RunOf(trace, survey, joints);
        var grounds = ahead.Result.RunGrounds;
        if (grounds.Count == 0 || grounds[0].Units > grounds[^1].Units)
        {
            return ahead;
        }

        var areAsHigh = grounds[0].Units == grounds[^1].Units;
        if (areAsHigh && !ahead.IsLevel && trace.IntakeDepthUnits is not null && joints.Of(trace).IsFixedByAnother)
        {
            var walked = Downhill(Untouched(trace), survey, joints).Trace;

            return RunOf(
                walked with { IntakeDepthUnits = trace.IntakeDepthUnits, AtLevel = trace.AtLevel }, survey, joints);
        }

        var back = RunOf(Reversed(trace), survey, joints);

        return !areAsHigh || CostOf(back).CompareTo(CostOf(ahead)) < 0 ? back : ahead;
    }

    /// <summary>The intake that meets the ditch a trace carries on from, whatever was chosen for it; null if there is
    /// none to meet.</summary>
    /// <param name="built">The trace as it is built.</param>
    public static int? JointIntakeOf(DitchTrace trace, Run built, DitchSurvey survey, DitchJoints joints)
    {
        if (!joints.Of(trace).IsFixedByAnother)
        {
            return null;
        }

        // With nothing chosen it may even be walked the other way.
        var isUntouched = trace.IntakeDepthUnits is null && !built.IsLevel;
        var untouched = isUntouched
            ? built
            : Downhill(Untouched(trace), survey, joints);

        return untouched.JointIntakeUnits;
    }

    // As it comes out with nothing chosen where it carries on from another: never level by itself.
    private static DitchTrace Untouched(DitchTrace trace) => trace with { IntakeDepthUnits = null, AtLevel = false };

    // A way that cannot be built costs more than any that can, and among those one that leaves a step at a joint.
    private static (bool IsRefused, bool MissesJoint, long ExcavatedCm3, bool IsBackwards) CostOf(Run run) =>
        (run.Result.Findings.Count > 0, run.MissesJoint, run.Result.Excavated.CubicCentimetres,
            IsBackwards(run.Trace.Stroke));

    // The command takes a bed, not a depth: a first survey tells the ground the depths are measured from.
    private static Run RunOf(DitchTrace trace, DitchSurvey survey, DitchJoints joints)
    {
        var order = BuildDitches.TraceOf(trace.Stroke, trace.TypeId, trace.Profile, trace.Slope, [], []);
        var result = survey.Examine(order, checksFaces: false);
        var grounds = result.RunGrounds;
        var joint = joints.Of(trace);
        var isLevel = IsLevel(trace, joint, grounds);
        if (grounds.Count == 0)
        {
            return new(trace, order, result, isLevel);
        }

        // The intake of the player rules over any joint.
        var isMatching = !isLevel && trace.IntakeDepthUnits is null;
        var bed = isLevel ? grounds.Min(ground => ground.Units) - trace.Profile.DepthUnits
            : isMatching ? joint.FirstBedOf(result, order.Slope, joints.MinIntakeUnitsOf(trace.TypeId))
            : grounds[0].Units - trace.IntakeDepthUnits!.Value;
        if (bed is { } first)
        {
            (order, result) = Pinned(order, first, isLevel, survey);
            result = Told(result, isLevel, isMatching);
        }

        // A level ditch takes no intake, so the ceiling holds for it whatever was chosen.
        if ((isLevel || isMatching) && joint.FirstBedUnderTheCeiling(result, order.Slope) is { } lowered)
        {
            (order, result) = Pinned(order, lowered, isLevel, survey);
            result = Told(result, isLevel, isMatching);
        }

        return new(trace, order, result, isLevel)
        {
            MissesJoint = isMatching && joint.IsMissedBy(result.Levels),
            IsMatching = isMatching,
        };
    }

    // As the player chose, or else by its ends: a ditch that carries on from another never is by itself. With a mouth
    // where it was cut it carries on from the water, not from the other ditch.
    private static bool IsLevel(DitchTrace trace, DitchJoint joint, IReadOnlyList<Elevation> grounds) =>
        trace.AtLevel ?? (!joint.Continues && IsLevelByItsEnds(trace, grounds));

    // At one height the ditch has no fall, so the bed of the first face is that of all of them.
    private static (DitchTraceOrder Order, DitchSurveyResult Result) Pinned(
        DitchTraceOrder order, int firstBed, bool isLevel, DitchSurvey survey)
    {
        var pinned = order with
        {
            Slope = isLevel ? new Ratio(0, 1) : order.Slope,
            Pins = [new PinnedBed(0, new Elevation(firstBed))],
        };
        var result = survey.Examine(pinned, checksFaces: false);

        return (pinned, result);
    }

    // An intake of the player out of its range is told as one; what the preview pins of its own only cuts too deep.
    private static DitchSurveyResult Told(DitchSurveyResult result, bool isLevel, bool isMatching) =>
        isLevel ? ToldByItsDeepestFace(result, result.RunGrounds)
        : isMatching ? ToldAsTooDeep(result)
        : result;

    // A joint pins the first face only where it cuts deeper than the least intake: what F1 can refuse is the cut.
    private static DitchSurveyResult ToldAsTooDeep(DitchSurveyResult result) => result with
    {
        Findings = [.. result.Findings.Select(finding => finding.Reason == DitchReasons.IntakeOutOfRange
            ? finding with { Reason = DitchReasons.TooDeep }
            : finding)],
    };

    // By its ends it comes out at one height only with nothing chosen and one mouth, at its lower end (rule 32).
    private static bool IsLevelByItsEnds(DitchTrace trace, IReadOnlyList<Elevation> grounds)
    {
        var (atStart, atEnd) = (trace.Profile.OpensAtStart, trace.Profile.OpensAtEnd);
        if (trace.IntakeDepthUnits is not null || trace.Slope.Numerator != 0 || atStart == atEnd || grounds.Count == 0)
        {
            return false;
        }

        var (mouth, other) = atStart ? (grounds[0], grounds[^1]) : (grounds[^1], grounds[0]);

        return mouth.Units < other.Units;
    }

    // The pinned first face is what F1 refuses, as an intake out of range: the player chose none, so it is told as a
    // cut too deep, at the face with the deepest one.
    private static DitchSurveyResult ToldByItsDeepestFace(DitchSurveyResult result, IReadOnlyList<Elevation> grounds)
    {
        var deepest = Enumerable.Range(0, grounds.Count).MaxBy(place => grounds[place].Units);

        return result with
        {
            Findings = [.. result.Findings.Select(finding =>
                finding.Reason is DitchReasons.TooDeep or DitchReasons.IntakeOutOfRange
                    ? new DitchFinding(DitchReasons.TooDeep, result.Chain!.Faces[deepest].Face, deepest)
                    : finding)],
        };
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
