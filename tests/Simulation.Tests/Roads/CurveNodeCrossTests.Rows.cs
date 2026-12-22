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

    // Noted against b6cc1084, before the row was scanned once.
    private static int[] OverlappingBefore => [0, 7];

    // Twelve metres east, then twelve south, and so on, from (40; 40) m.
    private static Mm2[] Staircase(int clicks) =>
        [.. Enumerable.Range(0, clicks).Select(click => M(40 + (12 * ((click + 1) / 2)), 40 + (12 * (click / 2))))];

    private static Mm2 M(double x, double z) => RoadPlanPiecesTests.M(x, z);
}
