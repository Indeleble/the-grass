using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// The wear of the ground by walking (roads rule 7 and F4; historia 014). The values are those of data/: 0.05 of the
// use forgotten each game day, a path above 100 traversals and erased below 40, water visible from 50 mm. The use is
// held in thousandths of a traversal.
public class WearLayerTests
{
    private static readonly PathWearRule Rule = PathWearRule.From(new Ratio(1, 20), 100, 40, 50);
    private static readonly CellIndex Site = new(7);

    private readonly Water _water = new();
    private readonly WearLayer _wear;

    public WearLayerTests() => _wear = new(Rule, _water);

    // CA-24: the path appears on day 35, whatever the calendar (the days of a season) makes of a day.
    [Theory]
    [InlineData(15)]
    [InlineData(30)]
    public void SixTraversalsADay_MakeAPathOnDayThirtyFive(int daysPerSeason)
    {
        var process = Process();
        var context = new StepContext(1, 60, default, default, 1, new Ratio(1, daysPerSeason), ClosesDay: true);

        for (var day = 1; day <= 34; day++)
        {
            Walk(6);
            process.Run(context);
        }

        Assert.Equal(99.02, Use(Site), 0.01);
        Assert.False(_wear.HasPath(Site));

        Walk(6);
        process.Run(context);

        Assert.Equal(100.07, Use(Site), 0.01);
        Assert.True(_wear.HasPath(Site));
    }

    [Fact]
    public void TheDailyStep_RunsAtTheCloseOfTheDay()
    {
        var descriptor = Process().Descriptor;

        Assert.Equal("roads.daily", descriptor.Id);
        Assert.Equal(StepPhase.Daily, descriptor.Phase);
        Assert.Equal(Cadence.DayClose, descriptor.Cadence);
    }

    // CA-25.
    [Fact]
    public void FiveTraversalsADay_NeverMakeAPath()
    {
        for (var day = 1; day <= 400; day++)
        {
            Walk(5);
            _wear.CloseDay();
            Assert.False(_wear.HasPath(Site));
        }
    }

    // CA-26.
    [Fact]
    public void AnUnusedPathOfUseOneHundred_IsErasedOnDayEighteen()
    {
        _wear.Restore(Site, useThousandths: 100_000, hasPath: true);

        for (var day = 1; day <= 17; day++)
        {
            _wear.CloseDay();
        }

        Assert.Equal(41.81, Use(Site), 0.01);
        Assert.True(_wear.HasPath(Site));

        _wear.CloseDay();

        Assert.Equal(39.72, Use(Site), 0.01);
        Assert.False(_wear.HasPath(Site));
    }

    // CA-27a and CA-27b: the state alone, with the use fixed.
    [Theory]
    [InlineData(41_000, true, true)]
    [InlineData(40_000, true, true)]
    [InlineData(39_990, true, false)]
    [InlineData(60_000, false, false)]
    [InlineData(100_000, false, false)]
    [InlineData(100_010, false, true)]
    public void ThePath_HasHysteresis(long use, bool hadPath, bool hasPath) =>
        Assert.Equal(hasPath, Rule.HasPath(use, hadPath));

    // CA-28.
    [Theory]
    [InlineData(50, false)]
    [InlineData(49, true)]
    public void VisibleWater_StopsTheUseFromGrowing(int depthMm, bool grows)
    {
        WalkAndClose(20);
        var before = Use(Site);
        _water.DepthOfSiteMm = depthMm;

        for (var day = 1; day <= 10; day++)
        {
            WalkAndClose(6);
        }

        if (grows)
        {
            Assert.True(Use(Site) > before);
        }
        else
        {
            Assert.True(Use(Site) <= (before * System.Math.Pow(0.95, 10)) + 0.01);
        }
    }

    // CA-47: the layer knows nothing of roads, so what was walked under one is there when it is dismantled; only the
    // site that had already been a path shows one.
    [Fact]
    public void AUseOfEighty_ShowsAPathOnlyWhereThereWasOne()
    {
        var neverAPath = new CellIndex(8);
        WalkAndClose(101);
        for (var traversal = 0; traversal < 80; traversal++)
        {
            _wear.AddTraversal(neverAPath);
        }

        for (var day = 1; day <= 4; day++)
        {
            _wear.CloseDay();
        }

        Assert.Equal(82.27, Use(Site), 0.01);
        Assert.True(_wear.HasPath(Site));
        Assert.False(_wear.HasPath(neverAPath));
    }

    [Fact]
    public void ASiteWhoseUseIsForgotten_LeavesTheLayer()
    {
        WalkAndClose(1);
        Assert.Equal(1, _wear.SiteCount);

        for (var day = 1; day <= 200; day++)
        {
            _wear.CloseDay();
        }

        Assert.Equal(0, _wear.SiteCount);
        Assert.Equal(0, Use(Site));
    }

    [Fact]
    public void TheState_DoesNotDependOnTheOrderOfTheTraversals()
    {
        var other = new WearLayer(Rule, _water);
        foreach (var cell in new[] { 3, 9, 3, 1 })
        {
            _wear.AddTraversal(new(cell));
        }

        foreach (var cell in new[] { 1, 3, 9, 3 })
        {
            other.AddTraversal(new(cell));
        }

        Assert.Equal(Export(_wear), Export(other));
        _wear.CloseDay();
        Assert.NotEqual(Export(_wear), Export(other));
        other.CloseDay();
        Assert.Equal(Export(_wear), Export(other));
    }

    // The wear alone: a day without water makes no mud.
    private DailyRoadsProcess Process() =>
        new(
            _wear, new MudState(MudRule.From(excessMm: 2, dryingDays: 2), new Clear(), new Clear()),
            MudAndInfiltrationTests.FlatRoutes());

    private static byte[] Export(WearLayer wear)
    {
        var writer = new CanonicalWriter();
        wear.WriteState(writer);
        return writer.WrittenBytes.ToArray();
    }

    private double Use(CellIndex cell) => _wear.UseThousandths(cell) / 1_000.0;

    private void Walk(int traversals)
    {
        for (var traversal = 0; traversal < traversals; traversal++)
        {
            _wear.AddTraversal(Site);
        }
    }

    private void WalkAndClose(int traversals)
    {
        Walk(traversals);
        _wear.CloseDay();
    }

    private sealed class Clear : IMudGround, IDayExcess
    {
        public MudGround At(CellIndex cell) => default;

        public System.ReadOnlySpan<CellExcess> OfClosingDay() => [];
    }

    private sealed class Water : IWearWater
    {
        public int DepthOfSiteMm { get; set; }

        public int DepthMm(CellIndex cell) => DepthOfSiteMm;
    }
}
