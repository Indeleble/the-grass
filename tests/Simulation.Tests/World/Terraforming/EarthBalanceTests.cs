using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

public class EarthBalanceTests
{
    // A trench 50 m long that the borders of the map close.
    private const int Side = 25;
    private const int TrenchRow = 12;
    private const double CellAreaM2 = 4;
    private const double MaxWidthM = 50;
    private const byte Silt = 0;
    private const byte Gravel = 1;
    private const byte Rock = 2;

    private static readonly int Ground = Units(100);

    private static readonly Substrate[] Substrates =
    [
        Of(SubstrateType.Soil, 25),
        Of(SubstrateType.Soil, 35),
        Of(SubstrateType.Rock, 90),
    ];

    [Fact]
    public void Of_TrenchInSilt_CutsExactlyWhatTheHeightsLose()
    {
        var terrain = Terrain();
        var cells = Trench(terrain);
        var before = cells.Select(cell => terrain.Surface(cell.Cell).Units).ToArray();

        var volumes = SegmentVolumes.Of(terrain, Substrates, cells);
        var moved = Excavate(terrain, cells);

        var lost = cells.Select((cell, i) => before[i] - terrain.Surface(cell.Cell).Units).Sum(units => (long)units);
        Assert.Equal(CubicCentimetres(lost), volumes.Soil.Sum(material => material.Volume.CubicCentimetres));
        Assert.Equal(moved, volumes.Soil);
        Assert.Equal(new Volume(0), volumes.Rock);
        Assert.Equal(new Volume(0), volumes.Fill);
    }

    [Fact]
    public void Of_TrenchInSilt_IsWithinHalfACellOfTheAnalyticVolume()
    {
        var terrain = Terrain();

        var volumes = SegmentVolumes.Of(terrain, Substrates, Trench(terrain));

        var soilM3 = volumes.Soil.Sum(material => material.Volume.CubicCentimetres) / 1e6;
        Assert.InRange(soilM3, 207.2 - 50, 207.2 + 50);
    }

    [Fact]
    public void Of_CutThroughFillTopLayerAndRock_SplitsByMaterialAndKeepsRockApart()
    {
        var terrain = Terrain(bottom: Rock, topThicknessM: 1, fillM: 0.5);
        var cell = Cell(3, 3);

        TargetCell[] cells = [new TargetCell(cell, new Elevation(Ground - Units(2.5)))];

        var volumes = SegmentVolumes.Of(terrain, Substrates, cells);
        var moved = Excavate(terrain, cells);

        MaterialVolume[] soil =
        [
            new(Silt, true, Cubic(1 * CellAreaM2)),
            new(Gravel, false, Cubic(0.5 * CellAreaM2)),
        ];
        Assert.Equal(soil, volumes.Soil);
        Assert.Equal(Cubic(1.5 * CellAreaM2), volumes.Rock);
        Assert.Equal([.. soil, new MaterialVolume(Rock, false, volumes.Rock)], moved);
    }

    [Fact]
    public void Of_CellsToFillAndCellsAlreadyThere_OnlyTheFillCounts()
    {
        var terrain = Terrain();

        var volumes = SegmentVolumes.Of(
            terrain,
            Substrates,
            [
                new TargetCell(Cell(3, 3), new Elevation(Ground + Units(2))),
                new TargetCell(Cell(4, 3), new Elevation(Ground)),
            ]);

        Assert.Empty(volumes.Soil);
        Assert.Equal(Cubic(2 * CellAreaM2), volumes.Fill);
    }

    [Theory]
    [InlineData(300, 250, 50, 0)]
    [InlineData(250, 250, 0, 0)]
    [InlineData(249.9, 250, 0, 0.1)]
    public void Of_CutAndFill_LeavesTheSurplusOrAsksForTheShortfall(
        double cutM3, double fillM3, double surplusM3, double shortfallM3)
    {
        var balance = EarthBalance.Of(
        [
            new SegmentVolumes([new MaterialVolume(Silt, false, Cubic(cutM3))], new Volume(0), new Volume(0)),
            new SegmentVolumes([], new Volume(0), Cubic(fillM3)),
        ]);

        Assert.Equal(Cubic(surplusM3), balance.Surplus);
        Assert.Equal(Cubic(shortfallM3), balance.Shortfall);
    }

    [Fact]
    public void Of_SeveralCuts_AddsEachMaterialAndTheStoneIsNotEarth()
    {
        var balance = EarthBalance.Of(
        [
            new SegmentVolumes([new MaterialVolume(Gravel, false, Cubic(3))], Cubic(7), new Volume(0)),
            new SegmentVolumes(
                [new MaterialVolume(Silt, true, Cubic(1)), new MaterialVolume(Gravel, false, Cubic(2))],
                Cubic(4),
                new Volume(0)),
        ]);

        Assert.Equal(
            [new MaterialVolume(Silt, true, Cubic(1)), new MaterialVolume(Gravel, false, Cubic(5))],
            balance.SoilCut);
        Assert.Equal(Cubic(11), balance.Stone);
        Assert.Equal(Cubic(6), balance.Surplus);
    }

    // One row of cells dug 1 m, with the banks the order gives it.
    private static TargetCell[] Trench(TerrainGrid terrain)
    {
        var area = Enumerable.Range(0, Side)
            .Select(x => new TargetCell(Cell(x, TrenchRow), new Elevation(Ground - Units(1))))
            .ToArray();
        var surface = TargetSurface.Of(terrain, Substrates, MaxWidthM, area);

        return [.. surface.Cells.Select(cell => new TargetCell(cell.Cell, cell.Target))];
    }

    private static MaterialVolume[] Excavate(TerrainGrid terrain, TargetCell[] cells)
    {
        CellThickness[] changes =
        [
            .. cells.Select(cell => new CellThickness(cell.Cell, terrain.Surface(cell.Cell).Units - cell.Target.Units)),
        ];

        return [.. new TerrainEditor(terrain).Apply(TerrainEdit.Excavation(changes))];
    }

    private static TerrainGrid Terrain(byte bottom = Silt, double topThicknessM = 50, double fillM = 0)
    {
        var reference = Enumerable.Repeat(Ground, Side * Side).ToArray();
        IReadOnlyList<FillStratumRow> fills = fillM > 0
            ? [.. Enumerable.Range(0, Side * Side)
                .Select(cell => new FillStratumRow(new CellIndex(cell), Gravel, Units(fillM), HasSoil: false))]
            : [];

        return new TerrainGrid(new InitialTerrain
        {
            Shape = new GridShape(Side, Side, chunkSideCells: 5),
            SubstrateIds = ["silt", "gravel", "rock"],
            Surface = reference.Select(level => level + Units(fillM)).ToArray(),
            ReferenceSurface = reference,
            TopLayerSubstrate = new byte[Side * Side],
            BottomSubstrate = Enumerable.Repeat(bottom, Side * Side).ToArray(),
            BottomTop = reference.Select(level => level - Units(topThicknessM)).ToArray(),
            Occupancy = new byte[Side * Side],
            FillStrata = fills,
        });
    }

    private static Substrate Of(SubstrateType type, double maxBatterAngleDeg) => new()
    {
        Type = type,
        InfiltrationMmPerDay = new Ratio(1, 1),
        RetentionMmPerM = new Ratio(1, 1),
        PercolationMmPerDay = new Ratio(1, 1),
        LateralMmPerDay = new Ratio(1, 1),
        FieldCapacityPct = new Ratio(1, 1),
        MaxBatterAngleDeg = maxBatterAngleDeg,
    };

    private static int Units(double metres) => (int)Math.Round(metres * Elevation.UnitsPerMetre);

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private static Volume Cubic(double metres) => new((long)Math.Round(metres * 1e6));

    private static long CubicCentimetres(long elevationUnits) =>
        (long)Math.Round(elevationUnits * CellAreaM2 * 1e6 / Elevation.UnitsPerMetre);
}
