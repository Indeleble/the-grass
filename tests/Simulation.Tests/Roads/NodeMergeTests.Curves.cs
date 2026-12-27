using System;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

/// <summary>CA-H143-4: a cut in the middle of a curve or of a straight closes; the nodes the drawing puts stay.</summary>
public sealed partial class NodeMergeTests
{
    // Both have chords over the 2 m two nodes must be apart, so that a road can join one chord away from their end.
    private const int Tight = 55_000;
    private const int TightChord = 2_080;
    private const int Wide = 100_000;
    private const int WideChord = 2_700;

    // An arc so flat that its first chord hardly leaves the tangent.
    private const int Flat = 1_000_000;
    private const int FlatChord = 8_000;

    private const int MinRadius = 3_000;

    public enum Side
    {
        Line,
        SameSide,
        OtherSide,
    }

    // Of 16 chords of 0.29 m: at the vertex in the middle, and halfway along the chord before it.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ATeeOnACurveOfTheMinimumRadius_GivesTheCurveBack(bool isHalfwayAlongAChord)
    {
        var game = new NodeMergeGame();
        var axis = game.AxisOf(game.Add(new TangentWalk(100_000, 100_000, 20).Arc(MinRadius, 90)));
        Assert.Equal(17, axis.Length);

        game.Delete(game.Tee(isHalfwayAlongAChord ? Halfway(axis[7], axis[8]) : axis[8]).Branch);

        Assert.Equal(axis, game.AxisOf(Assert.Single(game.Live).Id));
    }

    [Fact]
    public void ATeeOneChordFromTheEndOfACurve_GivesTheCurveBack()
    {
        var game = new NodeMergeGame();
        var axis = game.AxisOf(game.Add(new TangentWalk(100_000, 100_000, 20).Chords(Tight, TightChord, 16)));
        Assert.Equal(17, axis.Length);
        var (node, branch) = game.Tee(axis[^2]);
        Assert.Contains(game.Live, section => section.Start == node && game.AxisOf(section.Id).Length == 2);

        game.Delete(branch);

        Assert.Equal(axis, game.AxisOf(Assert.Single(game.Live).Id));
    }

    // Wherever the road joined, by eighths of a chord, on curves from the tightest to one of a kilometre.
    [Theory]
    [InlineData(MinRadius, 90)]
    [InlineData(MinRadius, 175)]
    [InlineData(-MinRadius, 120)]
    [InlineData(8_000, 60)]
    [InlineData(-20_000, 90)]
    [InlineData(Tight, 40)]
    [InlineData(-Wide, 30)]
    [InlineData(400_000, 6)]
    [InlineData(Flat, 4)]
    public void ATeeAnywhereOnACurve_LeavesOneSection(int radius, int turnDegrees)
    {
        var stroke = new TangentWalk(120_000, 120_000, 33).Arc(Math.Abs(radius), Math.Sign(radius) * turnDegrees);
        var axis = RoadPlanTopology.SampleAxis(stroke);
        var tried = 0;
        foreach (var eighth in Enumerable.Range(0, (axis.Length - 1) * 8))
        {
            var (from, to, part) = (axis[eighth / 8], axis[(eighth / 8) + 1], eighth % 8 / 8d);
            var at = new Mm2((int)Math.Round(from.X + ((to.X - from.X) * part)), (int)Math.Round(from.Z + ((to.Z - from.Z) * part)));
            if (new[] { axis[0], axis[^1] }.Any(end => RoadPlanTopology.SquaredDistance(at, end) < 4_100_000))
            {
                continue;
            }

            var game = new NodeMergeGame();
            game.Add(stroke);

            game.Delete(game.Tee(at).Branch);

            tried++;
            Assert.True(game.Live.Count == 1, $"{eighth} eighths of a chord: {game.Live.Count} sections");
            Assert.Equal(axis, game.AxisOf(game.Live[0].Id).Where(vertex => axis.Contains(vertex)));
        }

        Assert.True(tried > 5, $"only {tried} tried");
    }

    // Two cuts halfway along their chords, closed in either order.
    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    public void TwoTeesOnACurve_GiveTheCurveBackInEitherOrder(int first, int second)
    {
        var game = new NodeMergeGame();
        var axis = game.AxisOf(game.Add(new TangentWalk(100_000, 100_000, 20).Chords(Tight, TightChord, 16)));
        RoadSectionId[] branches = [game.Tee(Halfway(axis[5], axis[6])).Branch, game.Tee(Halfway(axis[9], axis[10])).Branch];

        game.Delete(branches[first]);
        game.Delete(branches[second]);

        Assert.Equal(axis, game.AxisOf(Assert.Single(game.Live).Id));
    }

    // The first node looked at is between two sides of two vertices, which tell no curve until the other one goes.
    [Fact]
    public void TwoTeesOnACurve_InOneCommand_GiveTheCurveBackWhicheverNodeIsTheLowest()
    {
        var game = new NodeMergeGame();
        var axis = game.AxisOf(game.Add(new TangentWalk(100_000, 100_000, 20).Chords(Flat, FlatChord, 8)));
        var lowest = game.Tee(axis[7]);
        var other = game.Tee(Halfway(axis[6], axis[7]));
        Assert.All(
            game.Live.Where(section => (section.Start == lowest.Node || section.End == lowest.Node) && section.Id != lowest.Branch),
            section => Assert.Equal(2, game.AxisOf(section.Id).Length));

        game.Delete(lowest.Branch, other.Branch);

        Assert.Equal(axis, game.AxisOf(Assert.Single(game.Live, section => section.Road.Value == 1).Id));
    }

    [Fact]
    public void TheOnlyNodeOfAShortCurve_Stays()
    {
        var arc = new TangentWalk(100_000, 100_000, 0).Arc(MinRadius, 30);
        var (start, end) = (arc.Points[0].Position, arc.Points[1].Position);
        var halves = ArcSampling.Halve(start, end, arc.Primitives[0].SagittaMm, MinRadius);
        var game = new NodeMergeGame();
        var node = game.Node(halves.Middle);
        game.Add(game.Node(start), node, new(Stroke: new Stroke([new(start), new(halves.Middle)], [halves.First])));
        game.Add(node, game.Node(end), new(Stroke: new Stroke([new(halves.Middle), new(end)], [halves.Second])));

        game.Delete(game.Branch(node));

        Assert.Equal(2, game.BranchesAt(node));
    }

    // The node between a line and a curve, and between two curves of two radii, to one side or in an S: the curves whole, or
    // cut by other roads one chord away from the node, which leaves of each a side of two vertices there.
    [Theory]
    [InlineData(Side.Line, false)]
    [InlineData(Side.Line, true)]
    [InlineData(Side.SameSide, false)]
    [InlineData(Side.SameSide, true)]
    [InlineData(Side.OtherSide, false)]
    [InlineData(Side.OtherSide, true)]
    public void TheNodeWhereACurveStarts_Stays_AndTheCurveGoesAlone(Side side, bool isCutBefore)
    {
        var walk = new TangentWalk(40_000, 100_000, 0);
        var before = side switch
        {
            Side.Line => walk.Line(40_000),
            Side.SameSide => walk.Chords(Tight, TightChord, 16),
            _ => walk.Chords(-Flat, FlatChord, 8),
        };
        var curve = side == Side.OtherSide ? walk.Chords(Tight, TightChord, 16) : walk.Chords(Wide, WideChord, 16);
        var game = new NodeMergeGame();
        var node = game.Node(curve.Points[0].Position);
        var first = game.Add(game.Node(before.Points[0].Position), node, new(Stroke: before));
        var second = game.Add(node, game.Node(curve.Points[1].Position), new(Stroke: curve));
        var branch = game.Branch(node);
        if (isCutBefore)
        {
            game.Tee(game.AxisOf(second)[1]);
            if (side != Side.Line)
            {
                game.Tee(game.AxisOf(first)[^2]);
            }

            Assert.Contains(game.Live, section => section.Start == node && game.AxisOf(section.Id).Length == 2);
        }

        game.Delete(branch);

        Assert.Equal(2, game.BranchesAt(node));

        // What the player deletes is what starts at the node, and what ended there is left as it was.
        var beyond = game.Live.Single(section => section.Start == node);
        var left = game.Live.Single(section => section.End == node);
        game.Delete(beyond.Id);
        Assert.Equal(left, Assert.Single(game.Live, section => section.End == node));
    }

    [Fact]
    public void TwoSectionsAtARightAngle_KeepTheirNode()
    {
        var game = new NodeMergeGame();
        var node = game.Node(Centre);
        game.Add(game.Node(West), node);
        game.Add(node, game.Node(new(100_000, 60_000)));

        game.Delete(game.Branch(node));

        Assert.Equal(2, game.BranchesAt(node));
    }

    // A turn is gentle under 3° for the 3 m of the dirt road. A side of two vertices may be the chord of a curve: with one,
    // the node must be on the line between the other two.
    [Theory]
    [InlineData(2, false, 1)]
    [InlineData(4, false, 2)]
    [InlineData(2, true, 2)]
    [InlineData(0, true, 1)]
    public void TwoStraights_AreMergedIfTheyHardlyTurn(int turnDegrees, bool hasASideOfTwoVertices, int sections)
    {
        var walk = new TangentWalk(60_000, 100_000, 0);
        var (first, second) = (walk.Line(15_000), walk.Line(15_000));
        var node = second.Points[1].Position;
        var on = new TangentWalk(node.X, node.Z, turnDegrees);
        var (third, last) = (on.Line(15_000), on.Line(15_000));
        var game = new NodeMergeGame();
        var id = game.Node(node);
        var start = first.Points[0].Position;
        game.Add(game.Node(start), id, new(Stroke: NodeMergeGame.Lines(start, second.Points[0].Position, node)));
        var end = last.Points[1].Position;
        game.Add(id, game.Node(end), new(Stroke: hasASideOfTwoVertices
            ? NodeMergeGame.Lines(node, end)
            : NodeMergeGame.Lines(node, third.Points[1].Position, end)));

        game.Delete(game.Branch(id));

        Assert.Equal(sections, game.Live.Count);
    }

    private static Mm2 Halfway(Mm2 from, Mm2 to) => new((from.X + to.X) / 2, (from.Z + to.Z) / 2);
}
