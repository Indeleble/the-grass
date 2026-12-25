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
    private static readonly GridShape Shape = new(16, 16, 8);

    private static TerraformingPlan Plan(int widthMm, params Mm2[][] strokes) =>
        new(
            TerraformingAction.Excavate,
            TerraformingForm.Line,
            [.. strokes.Select(stroke => ImmutableArray.Create(stroke))],
            widthMm,
            1000);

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

        Assert.Equal(StrokeBand.Outline(narrowU, WidthMm).Length, set.Pieces.Length);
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
        Mm2[] stroke = [.. Enumerable.Range(0, xz.Length / 2).Select(i => new Mm2(xz[2 * i], xz[(2 * i) + 1]))];

        var set = new TrenchMarks(Shape).Of(Plan(WidthMm, stroke), Buildable()).Pieces;

        Assert.NotEmpty(set.Pieces);
        var mesh = PlanPieceMesh.Of(set, GridResolve.CellSizeMm);
        Assert.True(mesh.Failure is null, $"{what}: {mesh.Failure}");
    }

    [Fact]
    public void TwoStrokes_AreTwoPieces()
    {
        var set = new TrenchMarks(Shape).Of(Plan(WidthMm, Straight(5000), Straight(13000)), Buildable()).Pieces;

        Assert.Equal(2, set.Pieces.Length);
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
        Assert.Empty(new TrenchMarks(Shape)
            .Ghost(Plan(WidthMm, new Mm2[] { new(5000, 5000) }), new Mm2(5000, 5000)).Pieces);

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
