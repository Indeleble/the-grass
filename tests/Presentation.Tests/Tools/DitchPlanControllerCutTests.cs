using System.Linq;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story obras-hidraulicas 015e: the ditch that a change of depth starts is not left higher than the one it
/// cut, where they touch (CE-102).</summary>
public class DitchPlanControllerCutTests
{
    private const double Z = 41;
    private const int FirstDepth = 5_000;
    private const int Shallow = 3_000;
    private const int Step = 1_000;

    private readonly DitchHarness _ditch = new();

    private ToolPlan Plan => _ditch.Plan;

    [Fact]
    public void AShallowerDepthAfterACut_StaysAtTheOldBed_AndIsAccepted()
    {
        CutWithShallower();
        Assert.Equal([FirstDepth, FirstDepth], Depths());
        _ditch.ConfirmAndWait();
        Assert.Single(_ditch.Sent);
    }

    // A limit, not an equality: the first face of a deeper one is not raised to the old bed.
    [Fact]
    public void ADeeperDepthAfterACut_KeepsItsOwnDepth()
    {
        _ditch.Draw((41, Z), (51, Z));
        _ditch.Options.Deepen();
        _ditch.Draw((61, Z));
        _ditch.See();

        var next = _ditch.Controller.Detail!.Traces[1];
        Assert.All(next.Levels, level => Assert.Equal(FirstDepth + Step, TerrainHarness.Ground - level.Bed.Units));
    }

    [Fact]
    public void AtOneHeight_TakesTheOldBed()
    {
        CutWithShallower();

        _ditch.Options.SetLevel(true);
        _ditch.See();

        Assert.Equal([FirstDepth, FirstDepth], Depths());
    }

    [Fact]
    public void UndoingTheCutAndRedoingIt_BringsTheLimitBack()
    {
        CutAtOneHeight();

        Plan.Undo();
        Plan.Undo();
        _ditch.See();
        Assert.Equal([FirstDepth], Depths());

        Plan.Redo();
        Plan.Redo();
        _ditch.See();

        Assert.Equal([FirstDepth, FirstDepth], Depths());
    }

    [Theory]
    [InlineData(StrokeEnd.Start)]
    [InlineData(StrokeEnd.End)]
    public void ReopeningTheOneThatWasCut_ChangesNothing(StrokeEnd end)
    {
        CutAtOneHeight();
        Plan.FinishStroke();

        Plan.Reopen(Plan.Strokes[0], end);
        _ditch.See();
        Assert.Equal([FirstDepth, FirstDepth], Depths().Order());
        Plan.FinishStroke();
        _ditch.See();

        Assert.Equal([FirstDepth, FirstDepth], Depths().Order());
    }

    [Theory]
    [InlineData(StrokeEnd.Start)]
    [InlineData(StrokeEnd.End)]
    public void ReopeningTheOneBornFromTheCut_ChangesNothing(StrokeEnd end)
    {
        CutAtOneHeight();
        Plan.FinishStroke();

        Plan.Reopen(Plan.Strokes[1], end);
        _ditch.See();

        Assert.Equal([FirstDepth, FirstDepth], Depths());
    }

    [Fact]
    public void AStrokeStartedApartAtTheTipOfAnother_HasNoLimit()
    {
        _ditch.DrawStroke((41, Z), (51, Z));
        _ditch.Options.Shallow();
        _ditch.Options.Shallow();
        _ditch.Draw((51, Z), (61, Z));
        _ditch.Options.SetLevel(true);
        _ditch.See();

        Assert.Equal([FirstDepth, Shallow], Depths());
    }

    // Cells are two metres wide: on the line between two, each ditch would take its own and leave the face between them.
    [Theory]
    [InlineData(50, 41)]
    [InlineData(51, 42)]
    [InlineData(50, 42)]
    public void ACutOnALineBetweenCells_LeavesNoFaceWithoutADitch(double x, double z)
    {
        _ditch.Draw((41, Z), (x, z));
        _ditch.Options.Shallow();
        _ditch.Draw((61, 45));
        _ditch.See();

        var traces = _ditch.Controller.Detail!.Traces;
        Assert.NotEmpty(CellsOf(traces[0]).Intersect(CellsOf(traces[1])));
    }

    // Reopening the one that was cut and drawing it on leaves the shared point halfway along it.
    [Fact]
    public void DrawingOnTheOneThatWasCut_LeavesTheNewOneNoHigherAtTheSharedPoint()
    {
        _ditch.Options.Steepen();
        _ditch.Draw((41, Z), (51, Z));
        _ditch.Options.Shallow();
        _ditch.Options.Shallow();
        _ditch.Draw((61, Z));
        Plan.FinishStroke();
        Plan.Reopen(Plan.Strokes[0], StrokeEnd.End);
        _ditch.Options.Deepen();
        _ditch.Options.Deepen();
        _ditch.Draw((51, 61));
        _ditch.See();

        var traces = _ditch.Controller.Detail!.Traces;
        var shared = CellsOf(traces[0]).Intersect(CellsOf(traces[1])).Single();
        Assert.Equal(LowestAt(shared, traces[0]), LowestAt(shared, traces[1]));
    }

    private void CutWithShallower()
    {
        _ditch.Draw((41, Z), (51, Z));
        _ditch.Options.Shallow();
        _ditch.Options.Shallow();
        _ditch.Draw((61, Z));
        _ditch.See();
    }

    // At one height the ditch would be at its own depth, so only the limit keeps it at the old bed.
    private void CutAtOneHeight()
    {
        CutWithShallower();
        _ditch.Options.SetLevel(true);
        _ditch.See();
    }

    // The deepest point of each ditch under the flat ground of the harness.
    private int[] Depths() =>
        [.. _ditch.Controller.Detail!.Traces.Select(
            trace => trace.Levels.Max(level => TerrainHarness.Ground - level.Bed.Units))];

    private static int[] CellsOf(DitchTracePreview trace) =>
        [.. trace.Levels.SelectMany(level => CellsOf(level.Face)).Distinct()];

    // The faces of the grid are stored as pairs: the east one of a cell and then its south one.
    private static int[] CellsOf(FaceIndex face)
    {
        var owner = face.Value / 2;

        return [owner, owner + (face.Value % 2 == 0 ? 1 : TerrainHarness.Shape.WidthCells)];
    }

    private static int LowestAt(int cell, DitchTracePreview trace) =>
        trace.Levels.Where(level => CellsOf(level.Face).Contains(cell)).Min(level => level.Bed.Units);
}
