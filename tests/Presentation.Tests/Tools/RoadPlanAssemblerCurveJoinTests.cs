using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>
/// Story tools 051b, rule 11, "mandan los clics": the join of the two arcs of a curve of three points is not a click,
/// and the click between two curves is.
/// </summary>
public class RoadPlanAssemblerCurveJoinTests
{
    private static readonly Mm2 Middle = new(50_000, 50_000);
    private static readonly CurveLimits Limits = TestStrokeLimits.Dirt.Curve;

    private readonly RoadPlanAssembler _assembler = new(new PieceRules().Types[0].MinWidthMm, 0, TestStrokeLimits.Dirt);
    private readonly ToolPlan _plan = new(TestStrokeLimits.Junctions.MinNodeSpacingMm);

    // The sagitta of the first half is under a millimetre, so it is a line: its join with the arc of the other half is
    // 1.9 m from the start, and gives way as any node the tool put.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheJoinOfACurveWithAStraightHalf_IsNotAClick(bool isReversed)
    {
        Start(At(0, 0, 1));
        var curve = ThreePoints(At(20_000, 0, 1), At(1_900, 5, 1));
        Assert.Equal(2, curve.Count);
        Assert.Equal(0, curve[0].Primitive.SagittaMm);

        var nodes = NodesOf(isReversed ? _plan.CurrentPlanStroke!.Reversed() : _plan.CurrentPlanStroke!);

        Mm2[] clicks = [At(0, 0, 1), curve[1].End];
        Assert.Equal(isReversed ? clicks.Reverse() : clicks, nodes);
    }

    // Both halves are lines, so there is no arc to split at: the join, 1 m from the end, would be a click that
    // nothing gives way to.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheJoinOfACurveWithTwoStraightHalves_IsNoPointOfTheRoad(bool isReversed)
    {
        Start(At(0, 0, 1));
        var curve = ThreePoints(At(10_000, 3, 1), At(11_000, 0, 1));
        Assert.Equal(2, curve.Count);
        Assert.Equal((0, 0), (curve[0].Primitive.SagittaMm, curve[1].Primitive.SagittaMm));
        var stroke = isReversed ? _plan.CurrentPlanStroke!.Reversed() : _plan.CurrentPlanStroke!;

        var section = Assert.Single(_assembler.Assemble([stroke]).Plan.Sections);

        Mm2[] clicks = [At(0, 0, 1), curve[1].End];
        Assert.Equal(
            isReversed ? clicks.Reverse() : clicks,
            section.Stroke.Points.ToArray().Select(point => point.Position));
    }

    [Theory]
    [InlineData(false, 1)]
    [InlineData(true, 1)]
    [InlineData(false, -1)]
    [InlineData(true, -1)]
    public void TheClickBetweenTwoCurves_KeepsItsNode_WhenTheJoinOfTheFirstIsNextToIt(bool isReversed, int turn)
    {
        var (join, click) = DrawTwoCurves(turn);

        var nodes = NodesOf(isReversed ? _plan.CurrentPlanStroke!.Reversed() : _plan.CurrentPlanStroke!);

        Assert.Contains(click, nodes);
        Assert.DoesNotContain(join, nodes);
    }

    [Fact]
    public void AStrokeReopenedFromItsStart_StillKnowsItsCurveJoins()
    {
        var (join, click) = DrawTwoCurves(1);
        var drawn = NodesOf(_plan.CurrentPlanStroke!);
        _plan.FinishStroke();

        _plan.Reopen(_plan.Strokes[0], StrokeEnd.Start);
        var nodes = NodesOf(_plan.CurrentPlanStroke!);

        Assert.Contains(click, nodes);
        Assert.DoesNotContain(join, nodes);
        Assert.Equal(drawn.Reverse(), nodes);
    }

    // A curve of three points with unequal arms, whose join is 1.5 m from its end, and a tangent curve after it.
    private (Mm2 Join, Mm2 Click) DrawTwoCurves(int turn)
    {
        var click = At(21_400, 600, turn);
        Start(At(0, 0, turn));
        var first = ThreePoints(At(20_000, 0, turn), click);
        Assert.Equal((2, click), (first.Count, first[1].End));
        var join = first[0].End;

        var departure = Tangent.AtEndOf(join, click, first[1].Primitive.SagittaMm);
        var next = CurveModes.FromTangent(click, departure, At(24_000, 6_000, turn), Limits);
        Assert.Equal(1, next.Count);
        Assert.Null(_plan.PlaceCurve(next[0], null, default));
        return (join, click);
    }

    // Around the middle of the map; with a turn of -1, half a turn round.
    private static Mm2 At(int x, int z, int turn) => new(Middle.X + (turn * x), Middle.Z + (turn * z));

    private void Start(Mm2 point) => Assert.Null(_plan.PlacePoint(point, default));

    private CurveFit ThreePoints(Mm2 control, Mm2 end)
    {
        var fit = CurveModes.ThreePoints(_plan.CurrentStroke[^1], control, end, Limits);
        Assert.Null(_plan.PlaceCurve(fit[0], fit.Count > 1 ? fit[1] : null, default));
        return fit;
    }

    private Mm2[] NodesOf(PlanStroke stroke)
    {
        IReadOnlyList<Mm2[]> sections = [.. _assembler.Assemble([stroke]).Plan.Sections.Select(
            section => section.Stroke.Points.ToArray().Select(point => point.Position).ToArray())];
        return [sections[0][0], .. sections.Select(points => points[^1])];
    }
}
