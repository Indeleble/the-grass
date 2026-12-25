using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Tests.Geometry;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story herramientas-de-trazado 079b-3: a branch of a junction goes on past its first line or arc (rule 11; ADR-0016 D3
// and D4). A straight road B crosses at X another one whose branch is a line, an arc of the minimum radius that turns
// 60° away from B and a line. The width of the roads and the shape of the junction are read from data/.
public sealed class JunctionContinuedBranchTests
{
    private const long Node = 100;
    private const long Continued = 4;
    private const int FirstLineMm = 2_000;
    private const int LastLineMm = 10_000;
    private const double TurnDegrees = -60;

    // Derived points are rounded to the grid, and the distance to them is measured from a rounded foot.
    private const double RoundingMm = 2;

    private static readonly Mm2 X = new(100_000, 100_000);

    private static JunctionShape Shape => RoadRulesOfData.Rules.JunctionShape;

    private static int Width => CurveNodeCrossTests.Narrowest;

    // CA-H079b3-1 and 2: the corner needs 2.8 m at 90° (it ends in the arc) and 6 m at 35° (in the last line).
    [Theory]
    [InlineData(90)]
    [InlineData(35)]
    public void Build_CornerLongerThanTheFirstLine_FitsTheContinuedBranch(double degrees)
    {
        var pieces = Build(Crossing(degrees, Away(degrees).Line(LastLineMm)));

        Assert.NotNull(pieces);
        JunctionShapeTests.AssertPartition(pieces);
    }

    // CA-H079b3-3.
    [Fact]
    public void Build_CutPastTheArc_FollowsTheContinuedAxis()
    {
        var path = Away(35).Line(LastLineMm).Build();

        var pieces = Build(Crossing(35, path));

        Assert.NotNull(pieces);
        Assert.True(CutOf(pieces) > LengthOf(AxisOf(path, upTo: 2)));
        var corners = CutCorners(pieces);
        Assert.Equal(2, corners.Length);
        var half = Width / 2.0;
        var prolonged = new[] { X, At(-35, FirstLineMm + LastLineMm) };
        Assert.All(corners, corner =>
        {
            Assert.InRange(DistanceTo(AxisOf(path), corner), half - RoundingMm, half + RoundingMm);
            Assert.True(DistanceTo(prolonged, corner) > half + RoundingMm);
        });
    }

    // CA-H079b3-4 (guard): the corner at 90° ends inside a first line of 8 m.
    [Fact]
    public void Build_CutInsideTheFirstLine_KeepsThePlatformAndTheCut()
    {
        const int LongFirstLineMm = 8_000;
        var alone = Build(Crossing(90, PathFrom(-90).Line(LongFirstLineMm)));
        var continued = Build(Crossing(90, PathFrom(-90).Line(LongFirstLineMm).Arc(TurnDegrees).Line(LastLineMm)));

        Assert.NotNull(alone);
        Assert.NotNull(continued);
        Assert.True(CutOf(alone) < LongFirstLineMm);
        Assert.Equal(CutOf(alone), CutOf(continued));
        Assert.Equal(ContourOf(alone, JunctionPieceKind.Platform, Node), ContourOf(continued, JunctionPieceKind.Platform, Node));
    }

    // CA-H079b3-4 (guard): the vertices of a junction with an arc and no continuation, written down before the story.
    [Fact]
    public void Build_WithoutContinuation_GivesTheVerticesOfBeforeTheStory()
    {
        var pieces = Build(Crossing(90, PathFrom(-90).Arc(TurnDegrees)));

        Assert.NotNull(pieces);
        Assert.Equal(834_858_646_838_579_501UL, HashOf(pieces));
    }

    // CA-H079b3-5: the line and the arc are 5.1 m, less than the corner at 35°.
    [Fact]
    public void Build_ContinuedBranchShorterThanTheCorner_Overlaps()
    {
        var branches = Crossing(35, Away(35));

        Assert.Null(Build(branches));
        JunctionBuilder.Build(Node, X, branches, Shape, out var reason);
        Assert.Equal(JunctionLimits.OverlapReason, reason);
    }

    // CA-H079b3-6.
    [Fact]
    public void Build_DoesNotDependOnTheOrderOfTheBranches()
    {
        var branches = Crossing(35, Away(35).Line(LastLineMm));
        var expected = Build(branches);
        Assert.NotNull(expected);

        for (var turn = 0; turn < branches.Length; turn++)
        {
            JunctionBranch[] turned = [.. branches[turn..], .. branches[..turn]];

            Assert.Equal(HashOf(expected), HashOf(Build(turned)!));
            Assert.Equal(HashOf(expected), HashOf(Build([.. turned.Reverse()])!));
        }
    }

    // A stretch that goes nowhere has no way to follow, like a branch that ends on its node.
    [Fact]
    public void Build_StretchThatEndsWhereItStarts_Throws()
    {
        var branches = Crossing(90, Away(90).Line(LastLineMm));
        branches[^1] = branches[^1] with { Continuation = new[] { new JunctionStretch(branches[^1].End) } };

        Assert.Throws<ArgumentException>(() => Build(branches));
    }

    private static JunctionPieces? Build(JunctionBranch[] branches) => JunctionBuilder.Build(Node, X, branches, Shape);

    // A positive turn goes towards +Z, towards B.
    private static StrokeNodesTests.Path Away(double degrees) => PathFrom(-degrees).Line(FirstLineMm).Arc(TurnDegrees);

    private static StrokeNodesTests.Path PathFrom(double headingDegrees) => new(X.X, X.Z, headingDegrees);

    private static JunctionBranch[] Crossing(double degrees, StrokeNodesTests.Path path) => Crossing(degrees, path.Build());

    // B runs east through X; the other road comes in straight and leaves along the path.
    private static JunctionBranch[] Crossing(double degrees, Stroke path)
    {
        const int FarMm = 20_000;
        var stretches = Enumerable.Range(0, path.Primitives.Length)
            .Select(i => new JunctionStretch(path.Points[i + 1].Position, path.Primitives[i].SagittaMm))
            .ToArray();

        return
        [
            new(1, At(0, FarMm), Width),
            new(2, At(180, FarMm), Width),
            new(3, At(180 - degrees, FarMm), Width),
            new(Continued, stretches[0].End, Width, stretches[0].SagittaMm) { Continuation = stretches.AsMemory(1) },
        ];
    }

    private static Mm2 At(double headingDegrees, int alongMm) =>
        PathFrom(headingDegrees).Line(alongMm).Build().Points[1].Position;

    private static long CutOf(JunctionPieces pieces) =>
        pieces.Branches.ToArray().Single(branch => branch.Axis.SegmentId == Continued).Cut;

    private static Mm2[] CutCorners(JunctionPieces pieces) =>
    [
        .. ContourOf(pieces, JunctionPieceKind.Strip, Continued)
            .Intersect(ContourOf(pieces, JunctionPieceKind.Platform, Node)),
    ];

    private static Mm2[] ContourOf(JunctionPieces pieces, JunctionPieceKind kind, long id)
    {
        var vertices = pieces.Vertices.ToArray();

        return [.. pieces.Pieces.ToArray().Single(piece => piece.Kind == kind && piece.Id == id)
            .Contour.ToArray().Select(index => vertices[index])];
    }

    private static Mm2[] AxisOf(Stroke path, int? upTo = null)
    {
        var axis = new List<Mm2> { path.Points[0].Position };
        for (var i = 0; i < (upTo ?? path.Primitives.Length); i++)
        {
            var (from, to, sagitta) = (path.Points[i].Position, path.Points[i + 1].Position, path.Primitives[i].SagittaMm);
            var part = new Mm2[ArcSampling.ChordCount(from, to, sagitta) + 1];
            ArcSampling.WriteVertices(from, to, sagitta, part);
            axis.AddRange(part[1..]);
        }

        return [.. axis];
    }

    private static double LengthOf(Mm2[] axis) =>
        axis.Zip(axis.Skip(1), (from, to) => Math.Sqrt(StrokeNodesTests.DistanceSquared(from, to))).Sum();

    private static double DistanceTo(Mm2[] axis, Mm2 point) =>
        Math.Sqrt(AxisQueries.ClosestPointOnAxis(point, [new(Continued, axis)], int.MaxValue)!.Value.SquaredDistanceMm2);

    private static ulong HashOf(JunctionPieces pieces)
    {
        var writer = new CanonicalWriter();
        foreach (var vertex in pieces.Vertices)
        {
            writer.Write(vertex.X);
            writer.Write(vertex.Z);
        }

        foreach (var piece in pieces.Pieces)
        {
            writer.Write(piece.Id);
            writer.WriteCount(piece.Contour.Length);
            foreach (var index in piece.Contour)
            {
                writer.Write(index);
            }
        }

        return writer.ComputeHash();
    }
}
