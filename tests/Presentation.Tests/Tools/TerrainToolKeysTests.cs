using TheGrass.Presentation.Tools;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 089b: what the height and width keys change with each sub-tool of the terrain tool.</summary>
public class TerrainToolKeysTests
{
    private const int SpacingMm = 500;
    private const int ExcavateSubTool = 2;
    private const int FillSubTool = 3;
    private const int QuarterMetre = Elevation.UnitsPerMetre / 4;

    private readonly ToolPlan _plan = new(SpacingMm);
    private readonly ToolSelector _selector;
    private readonly TrenchOptions _trench;
    private readonly FillOptions _fill;
    private readonly TerrainToolKeys _keys;

    public TerrainToolKeysTests()
    {
        _selector = new ToolSelector(new ToolPlan(SpacingMm), _plan, RoadToolInputTests.Profiles());
        var options = _selector.Options(ToolKind.Terrain);
        _trench = new TrenchOptions(_plan, TrenchOptionsTests.Limits);
        _fill = new FillOptions(
            _plan, new FillLimits(HeightStepM: 0.25, MinAreaM2: 4, MinWidthM: 2), _ => 120, () => options.SubTool);
        _selector.Select(ToolKind.Terrain);
        _keys = new TerrainToolKeys(_selector, new TerrainTool(_plan, _trench, options) { Fill = _fill });
    }

    // CA-H089b-1 and CA-H089b-2
    [Theory]
    [InlineData(SubTool.Level, false)]
    [InlineData(SubTool.Excavate, true)]
    [InlineData(SubTool.Fill, true)]
    public void TheKeys_AreOfTheSubToolsThatTrace(SubTool subTool, bool listens)
    {
        // Set directly: a sub-tool that is not made yet cannot be chosen through SelectSubTool.
        _selector.Options(ToolKind.Terrain).SubTool = subTool;

        Assert.Equal(listens, _keys.Listens);
    }

    [Fact]
    public void TheKeys_AreNotListenedToWithAnotherToolOpen()
    {
        Assert.True(_selector.SelectSubTool(FillSubTool));
        _selector.Select(ToolKind.Roads);

        Assert.False(_keys.Listens);
    }

    // CA-H089b-2
    [Fact]
    public void Filling_TheHeightKeysMoveTheTargetLevelByItsStep()
    {
        Assert.True(_selector.SelectSubTool(FillSubTool));
        Assert.Null(_plan.PlacePoint(10, 10));
        var ground = _fill.Level!.Value;

        _keys.Apply(TerrainToolKeys.HeightStepUp);
        _keys.Apply(TerrainToolKeys.HeightStepUp);
        var raised = _fill.Level;
        _keys.Apply(TerrainToolKeys.HeightStepDown);

        Assert.Equal(ground + (2 * QuarterMetre), raised);
        Assert.Equal(ground + QuarterMetre, _fill.Level);
    }

    // CA-H089b-2
    [Theory]
    [InlineData(TerrainToolKeys.WidthUp)]
    [InlineData(TerrainToolKeys.WidthDown)]
    public void Filling_TheWidthKeysDoNothing(string action)
    {
        Assert.True(_selector.SelectSubTool(FillSubTool));
        Assert.Null(_plan.PlacePoint(10, 10));
        var (version, level, width) = (_plan.Version, _fill.Level, _trench.WidthMm);

        _keys.Apply(action);

        Assert.Equal((version, level, width), (_plan.Version, _fill.Level, _trench.WidthMm));
    }

    // CA-H088d3-4
    [Fact]
    public void Walling_TheHeightKeysRaiseAndLowerTheWall_AndTheWidthKeysDoNothing()
    {
        var (keys, wall) = WithAWall();
        var (height, width) = (wall.Height, _trench.WidthMm);
        var (depth, level) = (_trench.Depth, _fill.Level);

        keys.Apply(TerrainToolKeys.HeightStepUp);
        keys.Apply(TerrainToolKeys.HeightStepUp);
        var raised = wall.Height;
        keys.Apply(TerrainToolKeys.HeightStepDown);
        keys.Apply(TerrainToolKeys.WidthUp);
        keys.Apply(TerrainToolKeys.WidthDown);

        Assert.True(keys.Listens);
        Assert.Equal((height + (2 * QuarterMetre), height + QuarterMetre), (raised, wall.Height));
        Assert.Equal((width, depth, level), (_trench.WidthMm, _trench.Depth, _fill.Level));
    }

    // CA-H088d3-4: with a fill waiting, the keys of the wall move neither its level nor the height of the wall.
    [Fact]
    public void Walling_WithAPendingFill_TheHeightKeysLeaveItsLevelAlone()
    {
        Assert.True(_selector.SelectSubTool(FillSubTool));
        Assert.Null(_plan.PlacePoint(10, 10));
        var (keys, wall) = WithAWall();
        var (level, height) = (_fill.Level, wall.Height);

        keys.Apply(TerrainToolKeys.HeightStepUp);

        Assert.NotNull(level);
        Assert.Equal((level, height), (_fill.Level, wall.Height));
    }

    // CA-H088d3-4: the options of the wall mounted, the other sub-tools leave its height alone.
    [Theory]
    [InlineData(SubTool.Excavate)]
    [InlineData(SubTool.Fill)]
    public void DiggingOrFilling_TheKeysLeaveTheWallAlone(SubTool subTool)
    {
        var (keys, wall) = WithAWall();
        _selector.Options(ToolKind.Terrain).SubTool = subTool;
        var height = wall.Height;

        keys.Apply(TerrainToolKeys.HeightStepUp);

        Assert.True(keys.Listens);
        Assert.Equal(height, wall.Height);
    }

    // CA-H088d3-4: without the options of the wall there is nothing to change.
    [Fact]
    public void Walling_WithoutWallOptions_TheKeysAreNotListenedTo()
    {
        _selector.Options(ToolKind.Terrain).SubTool = SubTool.Wall;

        Assert.False(_keys.Listens);
    }

    private (TerrainToolKeys Keys, WallOptions Wall) WithAWall()
    {
        var options = _selector.Options(ToolKind.Terrain);
        var wall = new WallOptions(_plan, WallOptionsTests.Limits, () => options.SubTool);
        options.SubTool = SubTool.Wall;
        var tool = new TerrainTool(_plan, _trench, options) { Fill = _fill, Wall = wall };
        return (new TerrainToolKeys(_selector, tool), wall);
    }

    // CA-H089b-1: nothing changes while excavating.
    [Fact]
    public void Excavating_TheKeysMoveTheDepthAndTheWidthOfTheTrench()
    {
        Assert.True(_selector.SelectSubTool(ExcavateSubTool));
        var (width, depth) = (_trench.WidthMm, _trench.Depth);

        _keys.Apply(TerrainToolKeys.HeightStepDown);
        _keys.Apply(TerrainToolKeys.WidthUp);
        var (deeper, wider) = (_trench.Depth, _trench.WidthMm);
        _keys.Apply(TerrainToolKeys.HeightStepUp);
        _keys.Apply(TerrainToolKeys.WidthDown);

        Assert.True(deeper > depth && wider > width);
        Assert.Equal((width, depth), (_trench.WidthMm, _trench.Depth));
    }
}
