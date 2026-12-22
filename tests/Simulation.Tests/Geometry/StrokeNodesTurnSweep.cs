using System;
using System.Globalization;
using System.Linq;
using TheGrass.Simulation.Geometry;
using Xunit;
using static TheGrass.Simulation.Tests.Geometry.StrokeNodesGoldenVectors;
using static TheGrass.Simulation.Tests.Geometry.StrokeNodesTests;

namespace TheGrass.Simulation.Tests.Geometry;

// Story 077, review r606 (M1 and M2): every turn between two clicks from 3° to 39°, half a degree apart and both ways,
// rounded by StraightStroke.Round with the road rules of data/ and split. 39° is about the largest turn whose arc at
// the minimum radius still has a chord shorter than the spacing (CA-H077-4).
public sealed class StrokeNodesTurnSweep(ITestOutputHelper output)
{
    private const double FirstTurnDegrees = 3;
    private const double LastTurnDegrees = 39;
    private const double StepDegrees = 0.5;

    // M1, CA-H077-2b: at every node of every turn, the tangents of the two sections differ by less than a gentle turn,
    // the bound that story 078 reads (CA-H078-2). The largest is written to the output.
    [Fact]
    public void TangentsAtTheNodes_OfEveryTurn_DifferByLessThanAGentleTurn()
    {
        var (largest, at) = (0.0, 0.0);
        foreach (var turn in Turns())
        {
            var sections = StrokeNodes.Split(Round(Turning(turn)), Limits);
            for (var k = 1; k < sections.Count; k++)
            {
                var deviation = DeviationAtNodeMrad(sections, k);
                Assert.True(deviation <= GentleTurnMrad, $"{turn}°, node {k}: {deviation:F2} mrad");
                (largest, at) = deviation > largest ? (deviation, turn) : (largest, at);
            }
        }

        output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"largest {largest:F2} mrad at {at}°, bound {GentleTurnMrad:F2} mrad"));
    }

    // M2, decision of the user (2026-12-22): a short arc whose halves round to lines, turns of about 3° to 6° with the
    // radius of data/, gets no node in its middle, an exception to rule 2. It stays in the section of its neighbours.
    [Theory]
    [InlineData(3.5)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(-4)]
    public void ArcWhoseHalvesRoundToLines_HasNoNode(double turnDegrees)
    {
        var stroke = Round(Turning(turnDegrees));
        var (start, end, sagitta) = (stroke.Points[1].Position, stroke.Points[2].Position, stroke.Primitives[1].SagittaMm);
        Assert.NotEqual(0, sagitta);
        Assert.Equal(0, ArcSampling.Halve(start, end, sagitta, Straight.Curve.MinRadiusMm).First.SagittaMm);

        Assert.Equal([stroke], StrokeNodes.Split(stroke, Limits));
    }

    // Where the exception ends: from the first turn with a node in its middle on, every larger one has it.
    [Fact]
    public void FromTheFirstTurnWithAMiddleNode_EveryLargerTurnHasOne()
    {
        var hasNode = Turns().Where(turn => turn > 0).Select(turn => StrokeNodes.Split(Round(Turning(turn)), Limits).Count > 1).ToArray();
        var first = Array.IndexOf(hasNode, true);

        Assert.InRange(first, 1, hasNode.Length - 1);
        Assert.All(hasNode[first..], Assert.True);
        output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"first turn with a node {FirstTurnDegrees + (first * StepDegrees)}°"));
    }

    private static double[] Turns()
    {
        var count = (int)((LastTurnDegrees - FirstTurnDegrees) / StepDegrees) + 1;
        var right = Enumerable.Range(0, count).Select(i => FirstTurnDegrees + (i * StepDegrees)).ToArray();

        return [.. right, .. right.Select(turn => -turn)];
    }

    // From (80; 100) east to (100; 100), then 20 m turning that many degrees, towards +Z when positive.
    private static Mm2[] Turning(double turnDegrees)
    {
        var radians = turnDegrees * Math.PI / 180;
        var kink = new Mm2(100_000, 100_000);

        return
        [
            new(kink.X - 20_000, kink.Z), kink,
            new(kink.X + (int)Math.Round(20_000 * Math.Cos(radians)), kink.Z + (int)Math.Round(20_000 * Math.Sin(radians))),
        ];
    }
}
