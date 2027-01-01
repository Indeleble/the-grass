using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>What of a section the minimum radius does not reject: its lines and arcs, and its points.</summary>
internal readonly record struct TightMarks(ImmutableArray<bool> Arcs, ImmutableArray<bool> Points)
{
    public bool HasArc(int primitive) => !Arcs.IsDefault && Arcs[primitive];

    public bool HasPoint(int point) => !Points.IsDefault && Points[point];
}

/// <summary>
/// The kinks of a plan under the minimum radius because the arcs of two in a row have no room on the leg they share (rule 11
/// of the tool, «Dos quiebros muy juntos»; roads rule 2). Told by the geometry of the whole plan, whoever writes it: an order
/// has no field to ask for it.
/// </summary>
/// <remarks>
/// The clicks are worked out from the arcs, so the rule of <see cref="StraightStroke"/> is checked within what rounding to the
/// grid may have moved them.
/// </remarks>
internal static class TightKinks
{
    /// <summary>The plan with the marks of its tight kinks, whatever it had.</summary>
    public static RoadPlan Marked(RoadPlan plan, IRoadRulesReader rules)
    {
        var marks = plan.Sections
            .Select(section => (Arcs: new bool[section.Stroke.Primitives.Length], Points: new bool[section.Stroke.Points.Length]))
            .ToArray();
        if (plan.Sections.Any(section => MayHaveOne(section, rules)))
        {
            foreach (var row in new PlanRows(plan, rules).All())
            {
                var section = plan.Sections[row.Steps[0].Section];
                Mark(new KinkRow(row, section.WidthMm, rules.StrokeLimitsOf(section.TypeId)), marks);
            }
        }

        return new([.. plan.Sections.Select((section, i) => section with
        {
            Tight = new([.. marks[i].Arcs], [.. marks[i].Points]),
        })]);
    }

    // Without a tight arc or a point left as drawn there is nothing to excuse.
    private static bool MayHaveOne(RoadPlanSection section, IRoadRulesReader rules)
    {
        var points = section.Stroke.Points;
        var primitives = section.Stroke.Primitives;
        for (var i = 0; i < primitives.Length; i++)
        {
            var isALine = primitives[i].SagittaMm == 0;
            if ((isALine && i > 0 && primitives[i - 1].SagittaMm == 0)
                || !ArcRadius.IsAtLeast(
                    points[i].Position, points[i + 1].Position, primitives[i].SagittaMm, rules.Types[section.TypeId].MinCurveRadiusMm))
            {
                return true;
            }
        }

        return false;
    }

    private static void Mark(KinkRow row, (bool[] Arcs, bool[] Points)[] marks)
    {
        foreach (var kink in row.Excused())
        {
            foreach (var step in kink.Arc)
            {
                marks[step.Section].Arcs[step.Primitive] = true;
            }

            if (kink.Arc.IsEmpty)
            {
                marks[kink.Before.Section].Points[kink.Before.EndPoint] = true;
                marks[kink.After.Section].Points[kink.After.StartPoint] = true;
            }
        }
    }
}

/// <summary>A click of a row: a kink rounded with an arc, or a point left as drawn, between two lines or beside an arc that
/// is not tangent there.</summary>
/// <param name="Arc">The arc, or its two halves; empty for a point.</param>
/// <param name="AtError">How far from the click that was drawn it may be, for the rounding to the grid.</param>
/// <param name="Reach">How far from the click the arc starts, in millimetres.</param>
/// <param name="Slope">The tangent of half the turn: the reach over the radius.</param>
/// <param name="SlopeError">How far from it the slope of the clicks may be, for the rounding to the grid.</param>
internal readonly record struct RowKink(
    ImmutableArray<RowStep> Arc, RowStep Before, RowStep After, (double X, double Z) At, double AtError, double Reach, double Slope,
    double SlopeError)
{
    /// <summary>How far the arc of that radius is from the click left as drawn, or that of the point, had it one.</summary>
    public double SagittaWith(double radius) => radius * (1 - (1 / DetMath.Sqrt(1 + (Slope * Slope))));
}

/// <summary>The clicks of a row and which of them the rule excuses from the minimum radius.</summary>
internal sealed class KinkRow
{
    // Technical values: what rounding to the grid moves a sagitta, a point and a length.
    private const double SagittaErrorMm = 1.5;
    private const double PointErrorMm = 1;
    private const double LengthErrorMm = 3;

    // Towards the click before and towards the one after.
    private static readonly int[] Ways = [-1, 1];

    private readonly List<RowStep> _steps;
    private readonly bool _isClosed;
    private readonly int _widthMm;
    private readonly StraightStrokeLimits _limits;
    private readonly List<RowKink> _kinks = [];

    public KinkRow(PlanRow row, int widthMm, StraightStrokeLimits limits)
    {
        (_isClosed, _widthMm, _limits) = (row.IsClosed, widthMm, limits);
        _steps = row.IsClosed ? FromTheStartOfAnArcOrLine(row.Steps) : row.Steps;
        AddArcsAndPoints();
        for (var i = 0; i < _kinks.Count; i++)
        {
            if (_kinks[i].Arc.IsEmpty)
            {
                _kinks[i] = WithItsTurn(i);
            }
        }
    }

    private int MinRadiusMm => _limits.Curve.MinRadiusMm;

    public IEnumerable<RowKink> Excused() => Enumerable.Range(0, _kinks.Count).Where(IsExcused).Select(i => _kinks[i]);

    // A ring may be written from the node in the middle of an arc: its halves would be at both ends of the row.
    private static List<RowStep> FromTheStartOfAnArcOrLine(List<RowStep> ring)
    {
        var first = Math.Max(0, Enumerable.Range(0, ring.Count).ToList().FindIndex(i => WholeOf(ring[i == 0 ? ^1 : i - 1], ring[i]) is null));

        return [.. ring[first..], .. ring[..first]];
    }

    private void AddArcsAndPoints()
    {
        for (var i = 0; i < _steps.Count; i++)
        {
            RowStep? before = i > 0 ? _steps[i - 1] : _isClosed ? _steps[^1] : null;
            if (before is { } arriving && !GoesOnAlongTheTangent(arriving, _steps[i]))
            {
                _kinks.Add(new([], arriving, _steps[i], (_steps[i].Start.X, _steps[i].Start.Z), 0, 0, 0, 0));
            }

            if (_steps[i].SagittaMm == 0)
            {
                continue;
            }

            if (i + 1 < _steps.Count && WholeOf(_steps[i], _steps[i + 1]) is { } whole)
            {
                AddArc([_steps[i], _steps[i + 1]], whole);
                i++;
            }
            else
            {
                AddArc([_steps[i]], _steps[i].SagittaMm);
            }
        }
    }

    private bool GoesOnAlongTheTangent(RowStep one, RowStep other) =>
        (one.SagittaMm != 0 || other.SagittaMm != 0) && StraightStroke.AreTangent(one.AtItsEnd, other.AtItsStart, _limits.Curve);

    // Two that go out and come back to the same point, as in a ring of two sections, have no chord to be halves over.
    private static int? WholeOf(RowStep one, RowStep other) =>
        one.Start == other.End ? null : Biarc.WholeOf(one.Start, PartOf(one), PartOf(other));

    private static FittedPart PartOf(RowStep step) => new(step.End, new(step.SagittaMm), false);

    // The click is where the tangents at both ends of the arc meet, on the side it bulges to. Half a turn has none.
    private void AddArc(ImmutableArray<RowStep> steps, int sagittaMm)
    {
        var (start, end) = (steps[0].Start, steps[^1].End);
        var (x, z) = ((double)end.X - start.X, (double)end.Z - start.Z);
        var halfChord = DetMath.Sqrt((x * x) + (z * z)) / 2;

        // The sagitta over half the chord is the tangent of a quarter of the turn.
        var quarter = sagittaMm / halfChord;
        var opening = 1 - (quarter * quarter);
        if (opening <= 0)
        {
            return;
        }

        var slope = 2 * Math.Abs(quarter) / opening;
        var slopeError = slope * SagittaErrorMm / Math.Abs(sagittaMm) * (1 + (quarter * quarter)) / opening;
        var toItsLeft = quarter / opening;
        _kinks.Add(new(
            steps, steps[0], steps[^1],
            (start.X + (x / 2) + (z * toItsLeft), start.Z + (z / 2) - (x * toItsLeft)),
            PointErrorMm + (halfChord * slopeError),
            halfChord * DetMath.Sqrt(1 + (slope * slope)),
            slope,
            slopeError));
    }

    // A point turns between the clicks beside it, which are only as good as what they were worked out from.
    private RowKink WithItsTurn(int i)
    {
        var (before, at, after) = (Neighbour(i, -1), _kinks[i].At, Neighbour(i, 1));
        var (inX, inZ, outX, outZ) = (at.X - before.At.X, at.Z - before.At.Z, after.At.X - at.X, after.At.Z - at.Z);
        var (lengthIn, lengthOut) = (DetMath.Sqrt((inX * inX) + (inZ * inZ)), DetMath.Sqrt((outX * outX) + (outZ * outZ)));
        var divisor = (lengthIn * lengthOut) + (inX * outX) + (inZ * outZ);
        if (divisor <= 0)
        {
            return _kinks[i];
        }

        var slope = Math.Abs((inX * outZ) - (inZ * outX)) / divisor;
        var turnError = (before.Error / lengthIn) + (after.Error / lengthOut);

        return _kinks[i] with { Slope = slope, SlopeError = turnError * (1 + (slope * slope)) / 2 };
    }

    // The click beside that one or, past the last of a row that is not a ring, the end of the row.
    private ((double X, double Z) At, double Error, int? Kink) Neighbour(int i, int way)
    {
        var next = _isClosed && _kinks.Count > 1 ? (i + way + _kinks.Count) % _kinks.Count : i + way;
        if (next >= 0 && next < _kinks.Count)
        {
            return (_kinks[next].At, _kinks[next].AtError, next);
        }

        var end = way < 0 ? _steps[0].Start : _steps[^1].End;

        return ((end.X, end.Z), 0, null);
    }

    // On each leg it does not share, a kink needs the room of the minimum radius, as any other. Of those it shares without
    // room, one at least, it takes no less than its part of the one that gives it less.
    private bool IsExcused(int i)
    {
        var kink = _kinks[i];
        foreach (var way in Ways)
        {
            var (at, _, neighbour) = Neighbour(i, way);
            if ((neighbour is not { } other || !SharesItsLegs(other))
                && Distance(kink.At, at) + LengthErrorMm + (MinRadiusMm * kink.SlopeError) < MinRadiusMm * kink.Slope)
            {
                return false;
            }
        }

        return IsToRound(kink) && LeastShareOf(i, SharesItsLegs) is { } least
            && (kink.Arc.IsEmpty ? HasNoArc(kink, least) : kink.Reach >= least);
    }

    // A point only shares its legs if the arc of its part is lost in the grid: any other, such as a corner between two
    // sections, has no arc that takes room.
    private bool SharesItsLegs(int i) => IsToRound(_kinks[i])
        && (!_kinks[i].Arc.IsEmpty || (LeastShareOf(i, other => IsToRound(_kinks[other])) is { } least && HasNoArc(_kinks[i], least)));

    // The least of its parts of the legs without room for both arcs of the minimum radius; null if there is none.
    private double? LeastShareOf(int i, Func<int, bool> isShared)
    {
        var kink = _kinks[i];
        double? share = null;
        foreach (var way in Ways)
        {
            var (at, _, neighbour) = Neighbour(i, way);
            if (neighbour is not { } next || !isShared(next))
            {
                continue;
            }

            var (leg, other) = (Distance(kink.At, at), _kinks[next]);
            var (slopes, errors) = (kink.Slope + other.Slope, kink.SlopeError + other.SlopeError);
            if ((MinRadiusMm * (slopes + errors)) + LengthErrorMm > leg)
            {
                var part = leg * kink.Slope / slopes;
                var error = leg * ((kink.SlopeError * other.Slope) + (other.SlopeError * kink.Slope)) / (slopes * slopes);
                share = Math.Min(share ?? double.MaxValue, part - error - LengthErrorMm);
            }
        }

        return share;
    }

    private static double Distance((double X, double Z) one, (double X, double Z) other)
    {
        var (x, z) = (other.X - one.X, other.Z - one.Z);

        return DetMath.Sqrt((x * x) + (z * z));
    }

    // A point between two others left as drawn is as StraightStroke finds it. Beside an arc, one that may be a kink is: as in
    // StraightStroke.IsGentleTurn, a turn whose arc of the minimum radius would be within the tolerance has none.
    private bool IsToRound(RowKink kink) => kink.Arc.IsEmpty && kink.SlopeError == 0
        ? StraightStroke.IsToRound(new(kink.Before.Start, kink.Before.End, kink.After.End), _widthMm, _limits)
        : (kink with { Slope = kink.Slope + kink.SlopeError }).SagittaWith(MinRadiusMm) >= _limits.Curve.ToleranceMm;

    // A point left as drawn is excused only if the arc of its part of the leg is lost in the rounding to the grid.
    private static bool HasNoArc(RowKink kink, double share) =>
        share <= Fillet.LeastReachMm || kink.SagittaWith(share / kink.Slope) <= SagittaErrorMm;
}
