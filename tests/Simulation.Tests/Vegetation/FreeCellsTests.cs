using System;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Tests.Resources;
using TheGrass.Simulation.Tests.World.Terraforming;
using TheGrass.Simulation.Vegetation;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Vegetation;

/// <summary>Where something may grow (vegetacion 026: CA-05 rock, CA-46, CA-47).</summary>
public sealed class FreeCellsTests
{
    private const int Side = 16;
    private const byte Rock = 0;
    private const byte Silt = 1;
    private const int Ground = 100_000;
    private const int Metre = 10_000;

    internal static Substrate Soil => Make(SubstrateType.Soil);

    private static readonly Substrate[] Substrates = [Make(SubstrateType.Rock), Soil];

    private static readonly CellIndex Plain = new(0);
    private static readonly CellIndex Target = new((5 * Side) + 5);

    private readonly ResourceState _resources = new(ResourceFixtures.Catalogue());

    [Fact]
    public void IsFree_OfSoilWithNothingOnIt_IsTrue()
    {
        var free = new FreeCells(Sources(Terrain()));

        Assert.True(free.IsFree(Target));
    }

    [Theory]
    [InlineData(Rock, Silt)]
    [InlineData(Silt, Silt)]
    public void IsFree_FollowsTheSubstrateOfTheTopLayer(byte top, byte bottom)
    {
        var free = new FreeCells(Sources(Terrain(top: top, bottom: bottom)));

        Assert.Equal(top != Rock, free.IsFree(Target));
    }

    // CA-47: nothing is left of the layer with soil, and what shows is the bottom.
    [Theory]
    [InlineData(Silt, true)]
    [InlineData(Rock, false)]
    public void IsFree_OfACellDugDownToTheBottom_FollowsTheBottom(byte bottom, bool expected)
    {
        var free = new FreeCells(Sources(Terrain(top: Silt, bottom: bottom, soilThickness: 0)));

        Assert.Equal(expected, free.IsFree(Target));
    }

    [Theory]
    [InlineData(Rock, Silt, false)]
    [InlineData(Silt, Rock, true)]
    public void IsFree_UnderAFill_FollowsTheFill(byte fill, byte ground, bool expected)
    {
        var free = new FreeCells(Sources(Terrain(top: ground, bottom: ground, fill: fill)));

        Assert.Equal(expected, free.IsFree(Target));
    }

    [Theory]
    [InlineData(CellOccupancy.NoSowing, false)]
    [InlineData(CellOccupancy.ChannelCell, false)]
    [InlineData(CellOccupancy.NoBuilding, true)]
    public void IsFree_FollowsWhatTheCellIsClosedTo(CellOccupancy occupancy, bool expected)
    {
        var free = new FreeCells(Sources(Terrain(occupancy: occupancy)));

        Assert.Equal(expected, free.IsFree(Target));
    }

    [Fact]
    public void IsFree_OfAWalledCell_IsFalse()
    {
        var terrain = Terrain();
        var free = new FreeCells(Sources(terrain));

        new TerrainEditor(terrain).Apply(TerrainEdit.ObstacleRise(new[] { new CellThickness(Target, Metre) }));

        Assert.False(free.IsFree(Target));
    }

    // Dry, damp, and a sheet just under and at the depth that is seen.
    [Theory]
    [InlineData(false, 0, 0, true)]
    [InlineData(false, 0, 30, true)]
    [InlineData(true, -1, 30, true)]
    [InlineData(true, 0, 30, false)]
    public void IsFree_WithVisibleWater_IsFalse(bool hasSheet, int underTheSeen, double moisturePct, bool expected)
    {
        const double SeenDepthM = 0.05;
        var states = new CellWaterStates(Shape, SeenDepthM, dryMaxMoisturePct: 15, mudStripDays: 10);
        var free = new FreeCells(Sources(Terrain()) with { Water = states });
        var water = new int[Side * Side];
        water[Target.Value] = hasSheet ? CellWaterStates.VisibleUnits(SeenDepthM) + underTheSeen : 0;

        states.Evaluate(new WaterSheet(1, water), new EvenMoisture(moisturePct));

        Assert.Equal(expected, free.IsFree(Target));
    }

    // Rule 18 names both states of visible water: here the sheet is high above the bank of the river beside it.
    [Fact]
    public void IsFree_OfAFloodedCell_IsFalse()
    {
        const double SeenDepthM = 0.05;
        const int Bank = Ground - (Metre / 2);
        var channel = Enumerable.Range(0, Side).Select(x => new CellIndex(x)).ToArray();
        var banks = new BankElevation(
            Shape,
            [.. channel.Select(cell => new ChannelBankPoint(
                new Mm2((cell.Value * GridResolve.CellSizeMm) + 1_000, 1_000), new Elevation(Bank)))],
            toleranceM: 60);
        var states = new CellWaterStates(Shape, SeenDepthM, dryMaxMoisturePct: 15, mudStripDays: 10);
        var flood = new FloodStates(banks, channel, _ => new Elevation(Ground), new HydrologyFloodParameters
        {
            PeakInflowFactor = new Ratio(4, 1),
            PeakDays = 7,
            MarginM = 0.2,
            HysteresisM = 0.05,
            BankToleranceM = 60,
            MudStripDays = 10,
        });
        var water = Filled(Side * Side, Metre * (int)CpuWaterSolver.UnitsPerElevationUnit);

        states.Evaluate(new WaterSheet(1, water), new EvenMoisture(0), flood);

        Assert.Equal(CellWaterState.Flooded, states.At(Target));
        Assert.False(new FreeCells(Sources(Terrain()) with { Water = states }).IsFree(Target));
    }

    // CA-46.
    [Fact]
    public void IsFree_WithALoosePile_IsFalseUntilThePileGoes()
    {
        var free = new FreeCells(Sources(Terrain()) with { Resources = _resources.Sites });
        var wood = Lot.Create(ResourceFixtures.Catalogue(), "wood", 4);
        var pile = _resources.Sites.DropOnPile(Target, wood);

        Assert.False(free.IsFree(Target));

        Assert.True(_resources.Sites.TryWithdraw(pile, wood.Variant, 4, out _));
        Assert.True(free.IsFree(Target));
    }

    [Fact]
    public void IsFree_OfAStockpileCell_IsFalseEvenEmpty()
    {
        var stockpiles = new Stockpiles(
            _resources.Sites, new RecordedClosures(), TerraformingSamples.Parameters, visibleMinDepthM: 0.05);
        var free = new FreeCells(Sources(Terrain()) with { Stockpiles = stockpiles });

        var id = stockpiles.Add([Target], _resources.Sites.Create(SiteKind.Storage));

        Assert.False(free.IsFree(Target));
        Assert.True(free.IsFree(Plain));
        stockpiles.Remove(id);
        Assert.True(free.IsFree(Target));
    }

    [Fact]
    public void IsFree_InTheFootprintOfAnUnfinishedWork_IsFalse()
    {
        var works = new WorkOrders();
        var free = new FreeCells(Sources(Terrain()) with { Works = works });

        works.Create(
            [new SegmentDefinition(SegmentTask.Cut, new Duration(1), [new TargetCell(Target, new Elevation(0))])],
            [Target]);

        Assert.False(free.IsFree(Target));
        Assert.True(free.IsFree(Plain));
    }

    [Theory]
    [InlineData(DeckObstacle.Building, false)]
    [InlineData(DeckObstacle.None, true)]
    public void IsFree_OfABuildingCell_IsFalse(DeckObstacle obstacle, bool expected)
    {
        var free = new FreeCells(Sources(Terrain()) with { Buildings = new OneObstacle(Target, obstacle) });

        Assert.Equal(expected, free.IsFree(Target));
    }

    private static GridShape Shape { get; } = new(Side, Side, chunkSideCells: Side);

    private static FreeCellSources Sources(TerrainGrid terrain) => new(terrain, Substrates);

    // Silt everywhere; only the target cell takes what the test says.
    private static TerrainGrid Terrain(
        byte top = Silt,
        byte bottom = Silt,
        int soilThickness = Metre,
        byte? fill = null,
        CellOccupancy occupancy = CellOccupancy.None)
    {
        var count = Side * Side;
        var surface = Filled(count, Ground);
        var topLayer = Filled(count, Silt);
        var bottomSubstrate = Filled(count, Silt);
        var bottomTop = Filled(count, Ground - Metre);
        var closed = new byte[count];
        topLayer[Target.Value] = top;
        bottomSubstrate[Target.Value] = bottom;
        bottomTop[Target.Value] = Ground - soilThickness;
        surface[Target.Value] = fill is null ? Ground : Ground + Metre;
        closed[Target.Value] = (byte)occupancy;

        return new TerrainGrid(new InitialTerrain
        {
            Shape = Shape,
            SubstrateIds = ["rock", "silt"],
            Surface = surface,
            ReferenceSurface = surface,
            TopLayerSubstrate = topLayer,
            BottomSubstrate = bottomSubstrate,
            BottomTop = bottomTop,
            Occupancy = closed,
            FillStrata = fill is { } substrate
                ? [new FillStratumRow(Target, substrate, Metre, HasSoil: false)]
                : [],
        });
    }

    private static T[] Filled<T>(int count, T value)
    {
        var values = new T[count];
        Array.Fill(values, value);
        return values;
    }

    private static Substrate Make(SubstrateType type) => new()
    {
        Type = type,
        InfiltrationMmPerDay = new Ratio(1, 1),
        RetentionMmPerM = new Ratio(1, 1),
        PercolationMmPerDay = new Ratio(1, 1),
        LateralMmPerDay = new Ratio(1, 1),
        FieldCapacityPct = new Ratio(1, 1),
        MaxBatterAngleDeg = 30,
    };

    private sealed class EvenMoisture(double percent) : ICellMoisture
    {
        public double PercentAt(CellIndex cell) => percent;
    }

    private sealed class OneObstacle(CellIndex at, DeckObstacle obstacle) : IRoadObstacleReader
    {
        public DeckObstacle At(CellIndex cell) => cell == at ? obstacle : DeckObstacle.None;
    }
}
