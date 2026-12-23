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

/// <summary>Story 088b3: what is drawn of a trench is what is dug (H1 of the review r684).</summary>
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
    public void AStraightTrenchAlignedWithTheGrid_IsTheRectangleOfItsCells()
    {
        var set = new TrenchMarks(Shape).Of(Plan(WidthMm, Straight(5000)), Buildable()).Pieces;

        var piece = Assert.Single(set.Pieces);
        Assert.Equal(PlanMarkClass.Buildable, piece.Class);
        Assert.Equal(
            new HashSet<PlanPointMm> { new(4000, 4000), new(12000, 4000), new(12000, 6000), new(4000, 6000) },
            Contour(set, 0).ToHashSet());
        Assert.Equal(4, piece.Contour.Length);
    }

    [Fact]
    public void AnAxisHalfACellOff_IsTheRectangleOfTheTwoRowsTheCommandDigs()
    {
        var set = new TrenchMarks(Shape).Of(Plan(2400, Straight(6000)), Buildable()).Pieces;

        Assert.Equal(
            new HashSet<PlanPointMm> { new(4000, 4000), new(12000, 4000), new(12000, 8000), new(4000, 8000) },
            Contour(set, 0).ToHashSet());
    }

    [Fact]
    public void WhatIsDrawn_IsExactlyWhatIsDug()
    {
        var plan = Plan(2400, [new(3000, 3000), new(11000, 7000), new(11000, 15000)], Straight(21000 - 9000));
        var drawn = new TrenchMarks(Shape).Of(plan, Buildable()).Pieces;
        var dug = plan.Strokes.SelectMany(axis => StrokeBand.Cells(axis.AsMemory(), plan.WidthMm, Shape)).Select(c => c.Value).ToHashSet();

        var covered = Enumerable.Range(0, Shape.CellCount)
            .Where(cell => drawn.Pieces.Select((_, index) => index).Any(index => Covers(drawn, index, Shape.CellAt(new CellIndex(cell)))))
            .ToHashSet();

        Assert.Equal(dug, covered);
    }

    // The centre of the cell is inside the contour (even-odd rule).
    private static bool Covers(PlanPieceSet set, int piece, GridCell cell)
    {
        var points = Contour(set, piece);
        var (x, z) = ((cell.X * GridResolve.CellSizeMm) + (GridResolve.CellSizeMm / 2), (cell.Z * GridResolve.CellSizeMm) + (GridResolve.CellSizeMm / 2));
        var inside = false;
        for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
        {
            if ((points[i].Z > z) != (points[j].Z > z)
                && x < ((long)(points[j].X - points[i].X) * (z - points[i].Z) / (points[j].Z - points[i].Z)) + points[i].X)
            {
                inside = !inside;
            }
        }

        return inside;
    }

    [Fact]
    public void TwoIslands_AreTwoPieces()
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
    public void TheGhost_IsTheCellsFromTheLastPointToTheCursorAndUnknown()
    {
        var plan = Plan(WidthMm, new Mm2[] { new(5000, 5000) });

        var ghost = new TrenchMarks(Shape).Ghost(plan, new Mm2(11000, 5000));

        var piece = Assert.Single(ghost.Pieces);
        Assert.Equal(PlanMarkClass.Unknown, piece.Class);
        Assert.Equal(
            new HashSet<PlanPointMm> { new(4000, 4000), new(12000, 4000), new(12000, 6000), new(4000, 6000) },
            Contour(ghost, 0).ToHashSet());
    }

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
