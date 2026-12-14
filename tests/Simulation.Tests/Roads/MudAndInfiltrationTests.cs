using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Routing;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Mud and the infiltration of roads and paths (roads rules 7, 8 and 10; historia 015). The values are those of data/:
// mud above 2 mm of excess, dry after 2 game days; infiltration 0.5 on a dirt road and 0.7 on a path.
public class MudAndInfiltrationTests
{
    private static readonly MudRule Rule = MudRule.From(excessMm: 2, dryingDays: 2);
    private static readonly CellIndex Site = new(7);
    private static readonly Ratio One = new(1, 1);
    private static readonly Ratio DirtRoadFactor = new(1, 2);
    private static readonly Ratio PathFactor = new(7, 10);
    private static readonly MudGround DirtRoad = new(IsDirtRoad: true, IsMudSubstrate: false, IsFootbridge: false);

    private readonly Ground _ground = new();
    private readonly Excess _excess = new();
    private readonly MudState _mud;
    private readonly WearLayer _wear = new(PathWearRule.From(new Ratio(1, 20), 100, 40, 50), new Dry());

    public MudAndInfiltrationTests()
    {
        _mud = new(Rule, _ground, _excess);
        _ground.Of[Site] = DirtRoad;
    }

    // CA-34.
    [Theory]
    [InlineData(2_010, true)]
    [InlineData(2_000, false)]
    public void ASite_TurnsToMudAboveTheThreshold(int excessMicrometres, bool isMuddy)
    {
        Close(excessMicrometres);

        Assert.Equal(isMuddy, _mud.IsMuddy(Site));
    }

    // CA-34, whatever the calendar makes of a day.
    [Theory]
    [InlineData(15)]
    [InlineData(30)]
    public void Mud_DriesAfterTwoGameDays(int daysPerSeason)
    {
        var process = new DailyRoadsProcess(_wear, _mud, FlatRoutes());
        var context = new StepContext(1, 60, default, default, 1, new Ratio(1, daysPerSeason), ClosesDay: true);
        _excess.Set(Site, 3_000);
        process.Run(context);
        _excess.Clear();

        process.Run(context);
        Assert.True(_mud.IsMuddy(Site));

        process.Run(context);
        Assert.False(_mud.IsMuddy(Site));
        Assert.Equal(0, _mud.SiteCount);
    }

    [Fact]
    public void ADayAboveTheThreshold_StartsTheDryingAgain()
    {
        Close(3_000);
        Close(0);
        Close(3_000);
        Close(0);

        Assert.True(_mud.IsMuddy(Site));
    }

    // Rule 8: a dirt road or silt and clay, and never a footbridge.
    [Theory]
    [InlineData(true, false, false, true)]
    [InlineData(false, true, false, true)]
    [InlineData(false, false, false, false)]
    [InlineData(true, true, true, false)]
    public void OnlySomeGround_TurnsToMud(bool isDirtRoad, bool isMudSubstrate, bool isFootbridge, bool isMuddy)
    {
        _ground.Of[Site] = new(isDirtRoad, isMudSubstrate, isFootbridge);

        Close(3_000);

        Assert.Equal(isMuddy, _mud.IsMuddy(Site));
    }

    // CA-96: the mud of the close of day d reads the water of day d, not that of the day before.
    [Fact]
    public void TheMudOfACloseOfDay_ReadsThatDay()
    {
        var process = new DailyRoadsProcess(_wear, _mud, FlatRoutes());
        Assert.Equal(Cadence.DayClose, process.Descriptor.Cadence);

        Close(0);
        Assert.False(_mud.IsMuddy(Site));

        Close(3_000);
        Assert.True(_mud.IsMuddy(Site));
    }

    [Fact]
    public void TheState_DoesNotDependOnTheOrderOfTheExcess()
    {
        var excess = new Excess();
        var other = new MudState(Rule, _ground, excess);
        _ground.Of[new(3)] = DirtRoad;
        _excess.Set(Site, 3_000);
        _excess.Set(new(3), 3_000);
        excess.Set(new(3), 3_000);
        excess.Set(Site, 3_000);

        _mud.CloseDay();
        other.CloseDay();

        Assert.Equal(Export(_mud), Export(other));
    }

    // CA-43 and CA-44.
    [Fact]
    public void ABuiltRoad_GivesItsFactorEvenOverAPath()
    {
        _wear.Restore(Site, 100_000, hasPath: true);
        var cover = new Cover { Road = new(DirtRoadFactor, IsBuilt: true, IsFootbridge: false) };

        Assert.Equal(DirtRoadFactor, new RoadInfiltration(PathFactor, _wear, cover).FactorAt(Site));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void AFootbridgeOrAWork_GivesNoFactor(bool isBuilt, bool isFootbridge)
    {
        var cover = new Cover { Road = new(DirtRoadFactor, isBuilt, isFootbridge) };
        var infiltration = new RoadInfiltration(PathFactor, _wear, cover);

        Assert.Equal(One, infiltration.FactorAt(Site));

        _wear.Restore(Site, 100_000, hasPath: true);

        Assert.Equal(PathFactor, infiltration.FactorAt(Site));
    }

    [Fact]
    public void AnUncoveredSite_HasThePathFactorOnlyIfItHasAPath()
    {
        var infiltration = new RoadInfiltration(PathFactor, _wear, new Cover());

        Assert.Equal(One, infiltration.FactorAt(Site));

        _wear.Restore(Site, 100_000, hasPath: true);

        Assert.Equal(PathFactor, infiltration.FactorAt(Site));
    }

    internal static Passability FlatRoutes() => new(
        new RouteGrid(1, 1, new(One, One, One, SectorSideCells: 16), new FlatCell()), new StepCost(new ToblerTable(), 1_000));

    private static byte[] Export(MudState mud)
    {
        var writer = new CanonicalWriter();
        mud.WriteState(writer);
        return writer.WrittenBytes.ToArray();
    }

    private void Close(int excessMicrometres)
    {
        _excess.Set(Site, excessMicrometres);
        _mud.CloseDay();
    }

    private sealed class Ground : IMudGround
    {
        public Dictionary<CellIndex, MudGround> Of { get; } = [];

        public MudGround At(CellIndex cell) => Of.GetValueOrDefault(cell);
    }

    private sealed class Excess : IDayExcess
    {
        private readonly List<CellExcess> _cells = [];

        public void Set(CellIndex cell, int micrometres)
        {
            _cells.RemoveAll(entry => entry.Cell == cell);
            _cells.Add(new(cell, micrometres));
        }

        public void Clear() => _cells.Clear();

        public ReadOnlySpan<CellExcess> OfClosingDay() => _cells.ToArray();
    }

    private sealed class Cover : IRoadCover
    {
        public RoadOnSite? Road { get; init; }

        public RoadOnSite? At(CellIndex cell) => Road;
    }

    private sealed class FlatCell : IRouteCellSource
    {
        public bool HasEastWall(int x, int z) => false;

        public bool HasSouthWall(int x, int z) => false;

        public CellOccupancy Occupancy(int x, int z) => CellOccupancy.None;

        public bool IsWaterImpassable(int x, int z) => false;

        public bool IsWading(int x, int z) => false;

        public int WalkedHeightTenthMm(int x, int z) => 0;

        public bool IsBuiltRoad(int x, int z) => false;

        public bool IsSameBuiltRoad(int x, int z, int otherX, int otherZ) => false;

        public bool IsMuddy(int x, int z) => false;

        public Ratio SurfaceFactor(int x, int z) => One;

        public Ratio VegetationFactor(int x, int z) => One;
    }

    private sealed class Dry : IWearWater
    {
        public int DepthMm(CellIndex cell) => 0;
    }
}
