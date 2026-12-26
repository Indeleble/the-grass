using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story 078, previa r612 (M1): what the overlaps of a plan split at every turn cost and find. The pieces of a row
// joined by nodes of curves are one stroke: its axis is scanned once, not once per pair of its pieces.
public sealed partial class CurveNodeCrossTests
{
    // A stroke of ten clicks with a turn of 90° at each, split by StrokeNodes: 19 pieces in one row.
    [Fact]
    public void LongSplitStroke_IsScannedOnceForItsRow()
    {
        var plan = Split(Rounded(Staircase(10), Wide), Wide);
        var checks = new CurveNodeGame().Checks(plan);

        foreach (var section in Enumerable.Range(0, plan.Sections.Length))
        {
            checks.ReasonsOf(section);
        }

        Assert.Equal(1, checks.RowScans);
    }

    // The same stroke overlaps nothing, as before the row was scanned once.
    [Fact]
    public void LongSplitStroke_HasNoOverlap()
    {
        var plan = Split(Rounded(Staircase(10), Wide), Wide);

        var evaluation = new CurveNodeGame().Preview(plan);

        AssertBuildable(evaluation);
    }

    // A split stroke that comes back along its own start, 3 m from it with roads of 4 m, overlaps there: the sections
    // with the Overlap of the plan (zero) are the ones they were before the row was scanned once.
    [Fact]
    public void SplitStrokeComingBackBesideItself_OverlapsWhereItDidBefore()
    {
        Mm2[] clicks = [M(60, 100), M(90, 100), M(90, 112), M(75, 112), M(75, 103), M(50, 103)];
        var plan = Split(Rounded(clicks, Wide), Wide);

        var evaluation = new CurveNodeGame().Preview(plan);

        var overlapping = Enumerable.Range(0, plan.Sections.Length)
            .Where(section => evaluation.Parts[section].Reasons.Any(reason => reason.Code == RoadPlanReasons.Overlap && reason.Parameters[0] == 0));
        Assert.Equal(OverlappingBefore, overlapping);
    }

    // CA-H079c-1: the same stroke with its sections in another order, or each drawn the other way, overlaps nothing.
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void SplitStroke_InAnyOrderAndDirection_HasNoOverlap(bool isShuffled, bool areReversed)
    {
        var plan = Rearranged(Split(Rounded(Staircase(5), Wide), Wide), isShuffled, areReversed);

        AssertBuildable(new CurveNodeGame().Preview(plan));
    }

    // CA-H079c-2: nor does the order hide an overlap: the sections that overlap are the same ones.
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void SplitStrokeComingBackBesideItself_InAnyOrderAndDirection_OverlapsInTheSameSections(bool isShuffled, bool areReversed)
    {
        Mm2[] clicks = [M(60, 100), M(90, 100), M(90, 112), M(75, 112), M(75, 103), M(50, 103)];
        var drawn = Split(Rounded(clicks, Wide), Wide);
        var plan = Rearranged(drawn, isShuffled, areReversed);

        var evaluation = new CurveNodeGame().Preview(plan);

        var overlapping = OrderOf(drawn.Sections.Length, isShuffled)
            .Where((_, at) => evaluation.Parts[at].Reasons.Any(reason => reason.Code == RoadPlanReasons.Overlap && reason.Parameters[0] == 0))
            .Order();
        Assert.Equal(OverlappingBefore, overlapping);
    }

    // CA-H079c-3: whatever the order, one scan for the row.
    [Fact]
    public void LongSplitStroke_InAnotherOrder_IsScannedOnceForItsRow()
    {
        var plan = Rearranged(Split(Rounded(Staircase(10), Wide), Wide), isShuffled: true, areReversed: true);
        var checks = new CurveNodeGame().Checks(plan);

        foreach (var section in Enumerable.Range(0, plan.Sections.Length))
        {
            checks.ReasonsOf(section);
        }

        Assert.Equal(1, checks.RowScans);
    }

    // The odd ones backwards, then the even ones; every third section drawn the other way.
    private static RoadPlan Rearranged(RoadPlan plan, bool isShuffled, bool areReversed) => new([
        .. OrderOf(plan.Sections.Length, isShuffled).Select(i => areReversed && i % 3 == 1 ? Reversed(plan.Sections[i]) : plan.Sections[i])]);

    private static int[] OrderOf(int sections, bool isShuffled) =>
        [.. Enumerable.Range(0, sections).OrderBy(i => !isShuffled ? i : i % 2 == 1 ? -i : i)];

    private static RoadPlanSection Reversed(RoadPlanSection section) => section with
    {
        Stroke = new(
            [.. section.Stroke.Points.ToArray().Reverse()],
            [.. section.Stroke.Primitives.ToArray().Reverse().Select(primitive => new Primitive(-primitive.SagittaMm))]),
    };

    // Noted against b6cc1084, before the row was scanned once.
    private static int[] OverlappingBefore => [0, 7];

    // Twelve metres east, then twelve south, and so on, from (40; 40) m.
    private static Mm2[] Staircase(int clicks) =>
        [.. Enumerable.Range(0, clicks).Select(click => M(40 + (12 * ((click + 1) / 2)), 40 + (12 * (click / 2))))];

    private static Mm2 M(double x, double z) => RoadPlanPiecesTests.M(x, z);
}
