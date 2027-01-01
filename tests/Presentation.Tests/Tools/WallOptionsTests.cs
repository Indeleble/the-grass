using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 088d2: the height of the free wall and the strokes drawn with it.</summary>
public class WallOptionsTests
{
    private const int SpacingMm = 1000;
    private const int Step = 2_500; // 0.25 m in units of elevation

    private readonly ToolPlan _plan = new(SpacingMm);
    private readonly WallOptions _wall;
    private SubTool _active = SubTool.Wall;

    public WallOptionsTests()
    {
        _wall = new WallOptions(_plan, Limits, () => _active);
    }

    // Not the first material, so that the index is not zero by chance.
    public static WallLimits Limits { get; } = new(HeightStepM: 0.25, Material: 1, MaxHeightM: 3);

    [Fact]
    public void ItTakesTheMaterialAndItsTallestWall()
    {
        Assert.Equal((1, 30_000), (_wall.Material, _wall.MaxHeight));
    }

    [Fact]
    public void TheHeight_StartsAtOneStep_AndDoesNotGoBelowIt()
    {
        Assert.Equal(Step, _wall.Height);

        _wall.Lower();

        Assert.Equal(Step, _wall.Height);
    }

    [Fact]
    public void TheHeight_GoesUpAndDownByTheStep()
    {
        _wall.Raise();
        _wall.Raise();
        _wall.Lower();

        Assert.Equal(2 * Step, _wall.Height);
    }

    [Fact]
    public void TheHeight_HasNoTop_NotEvenThatOfTheMaterial()
    {
        for (var step = 0; step < 13; step++)
        {
            _wall.Raise();
        }

        Assert.Equal(14 * Step, _wall.Height);
        Assert.True(_wall.Height > _wall.MaxHeight);
    }

    [Fact]
    public void EachChangeOfHeight_IsAStepOfThePlan()
    {
        Draw();
        _wall.Raise();
        _wall.Raise();

        _plan.Undo();
        Assert.Equal((2 * Step, 1), (_wall.Height, _plan.Strokes.Count));
        _plan.Undo();
        Assert.Equal((Step, 1), (_wall.Height, _plan.Strokes.Count));
        _plan.Redo();
        Assert.Equal(2 * Step, _wall.Height);
    }

    // CA-H088d2b-1
    [Fact]
    public void AWallDoneAgain_HasTheHeightItHad_NotTheOneChosenSince()
    {
        Draw();
        _wall.Raise();
        UndoAll();
        _wall.Raise();
        _wall.Raise();
        _wall.Raise();

        RedoWhile(() => _plan.Strokes.Count == 0);
        Assert.Equal(Step, _wall.Height);
        RedoWhile(() => true);
        Assert.Equal(2 * Step, _wall.Height);
    }

    // CA-H088d2b-1: the point taken from under a change of height that stays done.
    [Fact]
    public void APointSteppedBackAndDoneAgain_HasTheHeightItHad()
    {
        _plan.PlacePoint(5, 5);
        _wall.Raise();
        Assert.True(_plan.TryStepBack());
        _wall.Raise();

        _plan.Redo();

        Assert.Equal(2 * Step, _wall.Height);
    }

    // CA-H088d2b-1: a stroke of one point is dropped, so finishing it empties the plan too.
    [Fact]
    public void UndoingTheEndOfADroppedStroke_GivesBackTheHeightItHad()
    {
        _plan.PlacePoint(5, 5);
        _plan.FinishStroke();
        _wall.Raise();

        _plan.Undo();

        Assert.Equal(Step, _wall.Height);
    }

    // CA-H088d2b-2
    [Fact]
    public void ATrenchDoneAgain_LeavesTheHeightOfTheWallAlone()
    {
        _ = new TrenchOptions(_plan, TrenchOptionsTests.Limits);
        _active = SubTool.Excavate;
        Draw();
        UndoAll();
        _active = SubTool.Wall;
        _wall.Raise();

        RedoWhile(() => true);

        Assert.Equal(2 * Step, _wall.Height);
    }

    // CA-H088d2-7
    [Fact]
    public void AWallStroke_HasNoSizeOfATrench_AndIsKeptAsALine()
    {
        _ = new TrenchOptions(_plan, TrenchOptionsTests.Limits);

        Draw();

        var stroke = Assert.Single(_plan.Strokes);
        Assert.Equal((SubTool.Wall, (StrokeSize?)null, (int?)null), (stroke.SubTool!.Value, stroke.Size, stroke.Level));
        Assert.Equal(3, stroke.Points.Count);
    }

    // CA-H088d2-3
    [Fact]
    public void WithAPlanOfAnotherSubTool_TheHeightStays()
    {
        _ = new TrenchOptions(_plan, TrenchOptionsTests.Limits);
        _active = SubTool.Excavate;
        Draw();
        var version = _plan.Version;

        _wall.Raise();

        Assert.Equal((Step, version), (_wall.Height, _plan.Version));
    }

    // CA-H088d2-4 (M8)
    [Fact]
    public void AWallUndoneToNothing_LetsATrenchStart()
    {
        _ = new TrenchOptions(_plan, TrenchOptionsTests.Limits);
        Draw();
        UndoAll();
        _active = SubTool.Excavate;

        Assert.Null(_plan.PlacePoint(5, 5));

        Assert.Equal((SubTool.Excavate, false), (_plan.SubTool!.Value, _plan.CanRedo));
    }

    // CA-H088d2-4 (M10)
    [Fact]
    public void AWallUndoneAndRedoneWithExcavateChosen_ComesBackAsAWall()
    {
        _ = new TrenchOptions(_plan, TrenchOptionsTests.Limits);
        Draw();
        UndoAll();
        _active = SubTool.Excavate;

        while (_plan.CanRedo)
        {
            _plan.Redo();
        }

        Assert.Equal(SubTool.Wall, Assert.Single(_plan.Strokes).SubTool);
    }

    private void Draw()
    {
        _plan.PlacePoint(5, 5);
        _plan.PlacePoint(15, 5);
        _plan.PlacePoint(15, 15);
        _plan.FinishStroke();
    }

    private void RedoWhile(System.Func<bool> goOn)
    {
        while (_plan.CanRedo && goOn())
        {
            _plan.Redo();
        }
    }

    private void UndoAll()
    {
        while (_plan.CanUndo)
        {
            _plan.Undo();
        }
    }
}
