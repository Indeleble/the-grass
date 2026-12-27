using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Stories 088b3 and 098: what is drawn of a trench is the band of its strokes, not the cells.</summary>
public class TrenchMarksTests
{
    private const int WidthMm = 2000;
    private const long Step = 1;
    private const int MapMm = 256_000;
    private static readonly GridShape Shape = new(128, 128, 32);

    private static TerraformingPlan Plan(int widthMm, params Mm2[][] strokes) =>
        new(
            TerraformingAction.Excavate,
            TerraformingForm.Line,
            [.. strokes.Select(points => Stroke(widthMm, points))]);

    private static TerraformingStroke Stroke(int widthMm, params Mm2[] points) => new([.. points], widthMm, Level: 1000);

    private static Mm2[] Straight(int z) => [new(5000, z), new(11000, z)];

    private static PreviewResult Result(params (PlanPartClass Class, string[] Reasons)[] parts)
    {
        var evaluation = new PlanEvaluation();
        foreach (var (partClass, reasons) in parts)
        {
            evaluation.AddPart(partClass, [.. reasons.Select(code => new PlanReason(code))]);
        }

        return PreviewResult.Success("trench", Step, 0, evaluation);
    }

    private static PreviewResult Buildable() => Result((PlanPartClass.Buildable, []));

    private static PlanPointMm[] Contour(PlanPieceSet set, int piece) =>
        [.. set.Pieces[piece].Contour.Select(index => set.Vertices[index])];

    [Fact]
    public void AStraightTrench_IsTheBandOfTheStrokeAsWideAsAsked()
    {
        var set = new TrenchMarks(Shape).Of(Plan(2400, Straight(6000)), Buildable()).Pieces;

        var piece = Assert.Single(set.Pieces);
        Assert.Equal(PlanMarkClass.Buildable, piece.Class);
        Assert.Equal(
            [new(5000, 4800), new(11000, 4800), new(11000, 7200), new(5000, 7200)],
            Contour(set, 0));
    }

    [Fact]
    public void MovingAStrokeByPartOfACell_MovesEveryVertexByTheSame()
    {
        Mm2[] stroke = [new(3000, 3000), new(11000, 7000), new(11000, 15000)];
        Mm2[] moved = [.. stroke.Select(point => new Mm2(point.X + 700, point.Z + 300))];

        var before = new TrenchMarks(Shape).Of(Plan(2400, stroke), Buildable()).Pieces;
        var after = new TrenchMarks(Shape).Of(Plan(2400, moved), Buildable()).Pieces;

        Assert.Equal(
            before.Vertices.Select(vertex => new PlanPointMm(vertex.X + 700, vertex.Z + 300)),
            after.Vertices);
    }

    [Fact]
    public void AStrokeThatCannotBeOneRing_HasAPiecePerRingAllOfItsClass()
    {
        Mm2[] narrowU = [new(2000, 2000), new(12000, 2000), new(12000, 3000), new(2000, 3000)];
        var result = Result((PlanPartClass.NotBuildable, []));

        var set = new TrenchMarks(Shape).Of(Plan(WidthMm, narrowU), result).Pieces;

        Assert.Equal(StrokeBand.Outline(narrowU, WidthMm, Shape).Length, set.Pieces.Length);
        Assert.True(set.Pieces.Length > 1);
        Assert.All(set.Pieces, piece => Assert.Equal(PlanMarkClass.NotBuildable, piece.Class));
    }

    public static TheoryData<string, int[]> DrawnStrokes => new()
    {
        { "a bend", [2000, 2000, 12000, 2000, 12000, 12000] },
        { "a chord shorter than its bends ask for", [0, 0, 20000, 0, 20000, 500, 40000, 500] },
        { "a turn of nearly half a circle", [0, 0, 20000, 0, 0, 1000] },
        { "a turn back on itself", [0, 0, 20000, 0, 5000, 0] },
        { "a loop", [0, 0, 20000, 0, 20000, 20000, 10000, 20000, 10000, -10000] },
        { "a narrow U", [0, 0, 20000, 0, 20000, 1000, 0, 1000] },
    };

    [Theory]
    [MemberData(nameof(DrawnStrokes))]
    public void EveryPieceOfATrench_IsCutIntoTrianglesWhole(string what, int[] xz)
    {
        Mm2[] stroke =
            [.. Enumerable.Range(0, xz.Length / 2).Select(i => new Mm2(xz[2 * i] + 20000, xz[(2 * i) + 1] + 20000))];

        var set = new TrenchMarks(Shape).Of(Plan(WidthMm, stroke), Buildable()).Pieces;

        Assert.NotEmpty(set.Pieces);
        var mesh = PlanPieceMesh.Of(set, GridResolve.CellSizeMm);
        Assert.True(mesh.Failure is null, $"{what}: {mesh.Failure}");
    }

    [Theory]
    [InlineData(8000)]
    [InlineData(20000)]
    public void ANearlyStraightStrokeWithALoop_IsCutIntoTrianglesWhole(int width)
    {
        // The stroke of the preview, moved into the map, then a loop so that it is drawn piece by piece.
        Mm2[] stroke =
        [
            new(136619, 30586), new(129506, 33698), new(124250, 35998), new(97256, 47804), new(73779, 57468),
            new(52983, 66047), new(32768, 74390), new(32768, 110000), new(60000, 110000), new(60000, 40000),
        ];

        AssertCutWhole(width, stroke);
    }

    [Fact]
    public void AnyStrokeOfNearlyStraightBends_IsCutIntoTrianglesWholeInBothDirectionsAndByEveryEdge()
    {
        var random = new Random(805);
        for (var trial = 0; trial < 600; trial++)
        {
            var width = random.Next(1, 11) * 2000;
            var stroke = NearlyStraight(random);
            if (random.Next(2) == 0)
            {
                // Back across itself, so that no single ring will do.
                stroke.Add(new Mm2(stroke[0].X + 20000, stroke[0].Z + 20000));
                stroke.Add(new Mm2(stroke[0].X + 20000, Math.Max(0, stroke[0].Z - 20000)));
            }

            foreach (var toEdge in Edges)
            {
                Mm2[] near = [.. stroke.Select(toEdge)];
                AssertCutWhole(width, near);
                AssertCutWhole(width, [.. near.Reverse()]);
            }
        }
    }

    [Theory]
    [InlineData(10000, 0, 30000, 0)]
    [InlineData(0, 10000, 0, 30000)]
    [InlineData(256000, 10000, 256000, 30000)]
    [InlineData(10000, 256000, 30000, 256000)]
    public void ATrenchAndItsGhostByAnEdge_StayOnTheMap(int fromX, int fromZ, int toX, int toZ)
    {
        var marks = new TrenchMarks(Shape);

        var trench = marks.Of(Plan(20000, new Mm2[] { new(fromX, fromZ), new(toX, toZ) }), Buildable()).Pieces;
        var ghost = marks.Ghost(Plan(20000, new Mm2[] { new(fromX, fromZ) }), new Mm2(toX, toZ));

        Assert.All(trench.Vertices.Concat(ghost.Vertices), vertex =>
        {
            Assert.InRange(vertex.X, 0, MapMm);
            Assert.InRange(vertex.Z, 0, MapMm);
        });
        Assert.NotEmpty(ghost.Vertices);
    }

    // Each takes a point of a strip along the west edge to the same strip of one of the four edges.
    private static readonly Func<Mm2, Mm2>[] Edges =
    [
        point => point,
        point => new(MapMm - point.X, point.Z),
        point => new(point.Z, point.X),
        point => new(point.Z, MapMm - point.X),
    ];

    // Some chords down the west edge, each a hair off the one before.
    private static List<Mm2> NearlyStraight(Random random)
    {
        var stroke = new List<Mm2> { new(random.Next(0, 12_000), random.Next(20_000, 60_000)) };
        var heading = (Math.PI / 2) + ((random.NextDouble() - 0.5) * 0.02);
        for (var chords = random.Next(2, 7); chords > 0; chords--)
        {
            var length = random.Next(1_000, 30_000);
            stroke.Add(new Mm2(
                Math.Max(0, stroke[^1].X + (int)Math.Round(length * Math.Cos(heading))),
                stroke[^1].Z + (int)Math.Round(length * Math.Sin(heading))));
            heading += (random.NextDouble() - 0.5) * 0.01;
        }

        return stroke;
    }

    private static void AssertCutWhole(int width, Mm2[] stroke)
    {
        var set = new TrenchMarks(Shape).Of(Plan(width, stroke), Buildable()).Pieces;

        var mesh = PlanPieceMesh.Of(set, GridResolve.CellSizeMm);

        Assert.True(mesh.Failure is null, $"{width}: {string.Join(" → ", stroke)}: {mesh.Failure}");
    }

    [Fact]
    public void TwoStrokes_AreTwoPieces()
    {
        var set = new TrenchMarks(Shape).Of(Plan(WidthMm, Straight(5000), Straight(13000)), Buildable()).Pieces;

        Assert.Equal(2, set.Pieces.Length);
    }

    // Story 099
    [Fact]
    public void TwoStrokesOfDifferentWidth_AreEachTheBandOfItsOwn()
    {
        var plan = Plan(WidthMm, Straight(5000));
        plan = plan with { Strokes = plan.Strokes.Add(Stroke(4000, Straight(13000))) };

        var set = new TrenchMarks(Shape).Of(plan, Buildable()).Pieces;

        Assert.Equal([new(5000, 4000), new(11000, 4000), new(11000, 6000), new(5000, 6000)], Contour(set, 0));
        Assert.Equal([new(5000, 11000), new(11000, 11000), new(11000, 15000), new(5000, 15000)], Contour(set, 1));
    }

    // Story 099
    [Fact]
    public void TheGhost_IsAsWideAsTheLastStroke()
    {
        var plan = Plan(WidthMm, Straight(13000));
        plan = plan with { Strokes = plan.Strokes.Add(Stroke(4000, new Mm2(5000, 5000))) };

        var ghost = new TrenchMarks(Shape).Ghost(plan, new Mm2(11000, 5000));

        Assert.Equal([new(5000, 3000), new(11000, 3000), new(11000, 7000), new(5000, 7000)], Contour(ghost, 0));
    }

    [Fact]
    public void TheClassOfAPiece_IsThatOfItsStrokeAndAWarningDoesNotChangeIt()
    {
        var result = Result(
            (PlanPartClass.Buildable, ["segment_not_excavated"]),
            (PlanPartClass.NotBuildable, ["overlaps_work_order"]));

        var set = new TrenchMarks(Shape).Of(Plan(WidthMm, Straight(5000), Straight(13000)), result).Pieces;

        Assert.Equal([PlanMarkClass.Buildable, PlanMarkClass.NotBuildable], set.Pieces.Select(piece => piece.Class));
    }

    [Fact]
    public void WithoutAnAnswerOrWithAFailedQuery_ThePiecesAreUnknown()
    {
        var marks = new TrenchMarks(Shape);
        var plan = Plan(WidthMm, Straight(5000));

        Assert.Equal(PlanMarkClass.Unknown, marks.Of(plan, null).Pieces.Pieces.Single().Class);
        Assert.Equal(
            PlanMarkClass.Unknown,
            marks.Of(plan, PreviewResult.Failure("trench", Step, 0, "failed")).Pieces.Pieces.Single().Class);
    }

    [Fact]
    public void AMarkPerStroke_CarriesItsClassItsMetresAndTheKeysOfItsReasons()
    {
        var result = Result((PlanPartClass.Buildable, ["segment_not_excavated"]));

        var mark = Assert.Single(new TrenchMarks(Shape).Of(Plan(WidthMm, Straight(5000)), result).Marks);

        Assert.Equal(PlanMarkClass.Buildable, mark.Class);
        Assert.Contains(mark.Texts, key => key.Value == "tools.terrain_reason.segment_not_excavated");
        Assert.Equal([new System.Numerics.Vector2(5f, 5f), new System.Numerics.Vector2(11f, 5f)], mark.Metres);
    }

    [Fact]
    public void TwoStrokes_HaveAMarkEachWithItsOwnClassMetresAndReasons()
    {
        var result = Result(
            (PlanPartClass.Buildable, ["segment_not_excavated"]),
            (PlanPartClass.NotBuildable, ["overlaps_work_order"]));

        var marks = new TrenchMarks(Shape).Of(Plan(WidthMm, Straight(5000), Straight(13000)), result).Marks;

        Assert.Collection(
            marks,
            mark =>
            {
                Assert.Equal(PlanMarkClass.Buildable, mark.Class);
                Assert.Equal(["tools.terrain_reason.segment_not_excavated"], mark.Texts.Select(key => key.Value));
                Assert.Equal([new System.Numerics.Vector2(5f, 5f), new System.Numerics.Vector2(11f, 5f)], mark.Metres);
            },
            mark =>
            {
                Assert.Equal(PlanMarkClass.NotBuildable, mark.Class);
                Assert.Equal(["tools.terrain_reason.overlaps_work_order"], mark.Texts.Select(key => key.Value));
                Assert.Equal([new System.Numerics.Vector2(5f, 13f), new System.Numerics.Vector2(11f, 13f)], mark.Metres);
            });
    }

    [Fact]
    public void TheGhost_IsTheBandFromTheLastPointToTheCursorAndUnknown()
    {
        var plan = Plan(WidthMm, new Mm2[] { new(5000, 5000) });

        var ghost = new TrenchMarks(Shape).Ghost(plan, new Mm2(11000, 5000));

        var piece = Assert.Single(ghost.Pieces);
        Assert.Equal(PlanMarkClass.Unknown, piece.Class);
        Assert.Equal(
            [new(5000, 4000), new(11000, 4000), new(11000, 6000), new(5000, 6000)],
            Contour(ghost, 0));
    }

    [Fact]
    public void WithTheCursorOnTheLastPoint_ThereIsNoGhost() =>
        Assert.Empty(new TrenchMarks(Shape).Ghost(Plan(WidthMm, new Mm2[] { new(5000, 5000) }), new Mm2(5000, 5000)).Pieces);

    [Fact]
    public void WithoutAStrokeInProgress_ThereIsNoGhost() =>
        Assert.Empty(new TrenchMarks(Shape).Ghost(Plan(WidthMm), new Mm2(11000, 5000)).Pieces);

    [Fact]
    public void WhileNothingChanges_ThePiecesAreTheSameInstance()
    {
        var marks = new TrenchMarks(Shape);
        var result = Buildable();

        var first = marks.Of(Plan(WidthMm, Straight(5000)), result);
        var second = marks.Of(Plan(WidthMm, Straight(5000)), result);

        Assert.Same(first, second);
        Assert.NotSame(first, marks.Of(Plan(WidthMm, Straight(7000)), result));
    }
}
