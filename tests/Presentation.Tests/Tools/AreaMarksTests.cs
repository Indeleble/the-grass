using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 089b3: what is drawn of a fill is the traced shape, cut into simple pieces.</summary>
public class AreaMarksTests
{
    private const int FirstSideWidthMm = 2000;
    private static readonly GridShape Shape = new(128, 128, 32);

    // The traces of CA-2 and CA-4 of story 089b0.
    private static readonly Mm2[] BowTie = [new(0, 0), new(20_000, 0), new(0, 20_000), new(20_000, 20_000)];

    private static readonly Mm2[] WithHole =
    [
        new(0, 0), new(30_000, 0), new(15_000, 40_000), new(10_000, 5000), new(20_000, 5000), new(20_000, 15_000),
    ];

    private static readonly Mm2[] Square = [new(5000, 5000), new(15_000, 5000), new(15_000, 15_000), new(5000, 15_000)];

    private static readonly Comparer<PlanPointMm> ByPoint =
        Comparer<PlanPointMm>.Create((first, second) => (first.X, first.Z).CompareTo((second.X, second.Z)));

    private static TerraformingPlan Fill(params Mm2[][] areas) => new(
        TerraformingAction.Fill,
        TerraformingForm.Area,
        [.. areas.Select(points => new TerraformingStroke([.. points], 0, 1000))]);

    // CA-H089b3-1
    [Fact]
    public void AnArea_HasThePiecesOfItsShapeAndAMarkWithItsClassAndReasons()
    {
        var evaluation = new PlanEvaluation();
        evaluation.AddPart(PlanPartClass.NotBuildable, new PlanReason("overlaps_work_order"));

        var set = new TrenchMarks(Shape).Of(Fill(Square), PreviewResult.Success("trench", 1, 0, evaluation));

        var piece = Assert.Single(set.Pieces.Pieces);
        Assert.Equal(PlanMarkClass.NotBuildable, piece.Class);
        Assert.Equal(
            Square.Select(point => new PlanPointMm(point.X, point.Z)).Order(ByPoint),
            set.Pieces.Vertices.Order(ByPoint));
        var mark = Assert.Single(set.Marks);
        Assert.Equal(PlanMarkClass.NotBuildable, mark.Class);
        Assert.Equal(["tools.terrain_reason.overlaps_work_order"], mark.Texts.Select(key => key.Value));
    }

    // CA-H089b3-1: a line of an area covers nothing yet.
    [Fact]
    public void AnAreaOfTwoVertices_HasNoPiece() =>
        Assert.Empty(new TrenchMarks(Shape).Of(Fill([Square[0], Square[1]]), null).Pieces.Pieces);

    // CA-H089b3-2
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ACrossedArea_IsCutWholeWithSidesSplitEveryTwoMetresAndOnlyTheTraceAsBorder(bool hole)
    {
        var trace = hole ? WithHole : BowTie;

        var set = new TrenchMarks(Shape).Of(Fill(trace), null).Pieces;
        var mesh = PlanPieceMesh.Of(set, GridResolve.CellSizeMm);

        Assert.NotEmpty(set.Pieces);
        Assert.Null(mesh.Failure);
        var lines = mesh.Parts.SelectMany(part => part.BorderLines).ToArray();
        Assert.NotEmpty(lines);
        for (var line = 0; line < lines.Length; line += 2)
        {
            var (from, to) = (mesh.VerticesMm[lines[line]], mesh.VerticesMm[lines[line + 1]]);
            var length = Math.Sqrt(Math.Pow(to.X - from.X, 2) + Math.Pow(to.Z - from.Z, 2));
            Assert.InRange(length, 0, GridResolve.CellSizeMm + 1);
            Assert.True(IsOnTrace(trace, (from.X + to.X) / 2.0, (from.Z + to.Z) / 2.0), $"{from} - {to} is a cut");
        }
    }

    // CA-H089b3-2
    [Fact]
    public void TheHoleOfAnArea_IsNotDrawn()
    {
        var set = new TrenchMarks(Shape).Of(Fill(WithHole), null).Pieces;

        Assert.Equal(0, PiecesAt(set, 16_000, 8000));
        Assert.Equal(1, PiecesAt(set, 16_000, 3000));
    }

    // CA-H089b3-3
    [Fact]
    public void TheGhostOfAnArea_IsTheWholeShapeClosedUpToTheCursorWithTheClassGiven()
    {
        var ghost = new TrenchMarks(Shape).Ghost(
            Fill([Square[0], Square[1], Square[2]]), Square[3], PlanMarkClass.Buildable, FirstSideWidthMm);

        var piece = Assert.Single(ghost.Pieces);
        Assert.Equal(PlanMarkClass.Buildable, piece.Class);
        Assert.Equal(4, ghost.Vertices.Length);
    }

    // CA-H089b3-4
    [Fact]
    public void TheFirstSideOfAnArea_IsABandOfTheLeastWidthUpToTheCursor()
    {
        var ghost = new TrenchMarks(Shape).Ghost(
            Fill([new Mm2(5000, 5000)]), new Mm2(11_000, 5000), PlanMarkClass.Unknown, FirstSideWidthMm);

        var piece = Assert.Single(ghost.Pieces);
        Assert.Equal(
            [new(5000, 4000), new(11_000, 4000), new(11_000, 6000), new(5000, 6000)],
            piece.Contour.Select(index => ghost.Vertices[index]));
    }

    // CA-H089b3-4: the cursor on the only vertex.
    [Fact]
    public void AGhostOfOneVertexThatCoversNothing_IsEmpty()
    {
        var ghost = new TrenchMarks(Shape).Ghost(
            Fill([Square[0]]), Square[0], PlanMarkClass.Unknown, FirstSideWidthMm);

        Assert.Empty(ghost.Pieces);
    }

    // CA-H089b3-4: what is traced does not go when the cursor is on a vertex, or on the line of the two there are.
    [Theory]
    [InlineData(15_000)]
    [InlineData(9000)]
    [InlineData(5000)]
    public void AGhostOfTwoVerticesThatCoversNothing_IsABandOfTheLeastWidthByThem(int cursorX)
    {
        var ghost = new TrenchMarks(Shape).Ghost(
            Fill([new Mm2(5000, 5000), new Mm2(15_000, 5000)]),
            new Mm2(cursorX, 5000),
            PlanMarkClass.Unknown,
            FirstSideWidthMm);

        var piece = Assert.Single(ghost.Pieces);
        Assert.Equal(
            [new(5000, 4000), new(15_000, 4000), new(15_000, 6000), new(5000, 6000)],
            piece.Contour.Select(index => ghost.Vertices[index]));
    }

    // Within the millimetre the split points are rounded to.
    private static bool IsOnTrace(Mm2[] trace, double x, double z) =>
        Enumerable.Range(0, trace.Length).Any(i =>
        {
            var (from, to) = (trace[i], trace[(i + 1) % trace.Length]);
            double dx = to.X - from.X, dz = to.Z - from.Z;
            var along = Math.Clamp((((x - from.X) * dx) + ((z - from.Z) * dz)) / ((dx * dx) + (dz * dz)), 0, 1);
            return Math.Sqrt(Math.Pow(x - from.X - (along * dx), 2) + Math.Pow(z - from.Z - (along * dz), 2)) <= 1.5;
        });

    private static int PiecesAt(PlanPieceSet set, int x, int z) => set.Pieces.Count(piece =>
    {
        var ring = piece.Contour.Select(index => set.Vertices[index]).ToArray();
        var inside = false;
        for (var i = 0; i < ring.Length; i++)
        {
            var (from, to) = (ring[i], ring[(i + 1) % ring.Length]);
            if ((from.Z > z) != (to.Z > z) && x < from.X + ((double)(to.X - from.X) * (z - from.Z) / (to.Z - from.Z)))
            {
                inside = !inside;
            }
        }

        return inside;
    });
}
