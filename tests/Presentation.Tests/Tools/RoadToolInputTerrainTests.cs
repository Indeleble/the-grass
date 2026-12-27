using System.Linq;
using System.Numerics;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 088c: the same input draws on the plan of the terrain tool (CA-03d).</summary>
public class RoadToolInputTerrainTests
{
    private const int SpacingMm = 2000;
    private static readonly ScreenPoint Anywhere = new(10, 10);
    private static readonly DrawingTarget Excavating = new(ToolKind.Terrain, [SubTool.Excavate]);

    private readonly ToolPlan _roads = new(SpacingMm);
    private readonly ToolPlan _terrain = new(SpacingMm);
    private readonly ToolSelector _selector;
    private Vector3? _ground = new(12.5f, 3f, 40f);
    private readonly RoadToolInput _input;

    public RoadToolInputTerrainTests()
    {
        _selector = new ToolSelector(_roads, _terrain, RoadToolInputTests.Profiles());
        _input = new RoadToolInput(_selector, _terrain, _ => _ground, target: Excavating);
    }

    [Fact]
    public void ClickWhileExcavating_PlacesThePointInTheTerrainPlan()
    {
        Excavate();

        var acted = _input.Click(Anywhere, doubleClick: false);

        Assert.True(acted);
        var placed = Assert.Single(_terrain.CurrentStroke);
        Assert.Equal((12500, 40000), (placed.X, placed.Z));
        Assert.Equal(PlanState.Empty, _roads.State);
    }

    [Fact]
    public void ClickWithAnotherSubToolOfTheTerrain_DoesNothing()
    {
        _selector.Select(ToolKind.Terrain);
        Assert.True(_selector.SelectSubTool(3));

        var acted = _input.Click(Anywhere, doubleClick: false);

        Assert.False(acted);
        Assert.Equal(PlanState.Empty, _terrain.State);
    }

    [Fact]
    public void ClickWithTheRoadsTool_DoesNothingToTheTerrain()
    {
        _selector.Select(ToolKind.Roads);

        var acted = _input.Click(Anywhere, doubleClick: false);

        Assert.False(acted);
        Assert.Equal(PlanState.Empty, _terrain.State);
    }

    [Fact]
    public void DoubleClickWhileExcavating_FinishesTheStroke()
    {
        Excavate();
        _input.Click(Anywhere, doubleClick: false);
        _ground = new Vector3(30f, 3f, 40f);
        _input.Click(Anywhere, doubleClick: false);

        _input.Click(Anywhere, doubleClick: true);

        Assert.Equal(PlanState.Planned, _terrain.State);
        Assert.Equal(2, _terrain.Strokes.Single().Points.Count);
    }

    [Fact]
    public void EnterWhileExcavating_AsksToConfirm()
    {
        Excavate();
        var asked = 0;
        _input.ConfirmRequested += () => asked++;

        var taken = _input.Confirm();

        Assert.True(taken);
        Assert.Equal(1, asked);
    }

    private void Excavate()
    {
        _selector.Select(ToolKind.Terrain);
        Assert.True(_selector.SelectSubTool(2));
    }
}
