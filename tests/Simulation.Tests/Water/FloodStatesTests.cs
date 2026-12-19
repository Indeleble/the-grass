using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// Flooded beside the channel (historia hidrologia-026; hydrology rule 14): visible water connected to the channel
/// above its bank plus <c>flood_margin_m</c>, with a strict hysteresis, and the lists of the cells that enter and
/// leave the state (ADR-0022 D5).
/// </summary>
public sealed class FloodStatesTests
{
    private const double VisibleMinDepthM = 0.05;
    private const double MarginM = 0.2;
    private const double HysteresisM = 0.05;
    private const double ToleranceM = 60;
    private const int Width = 8;

    // The channel is the row z = 0, with its bank 1 m above datum; the floodplain rises to 0.9 m.
    private const int BankUnits = 10_000;
    private const int FloodplainBedUnits = 9_000;

    private static readonly GridShape Shape = new(Width, 4, 4);
    private static readonly int WaterPerElevationUnit = (int)CpuWaterSolver.UnitsPerElevationUnit;
    private static readonly double[] FallingSurfacesOfCA17b = [0.3, 0.17, 0.15, 0.14];

    // CA-17a: the floodplain connected to the channel and 0.3 m above its bank floods; the channel never does.
    [Fact]
    public void CA17a_ConnectedFloodplainAboveBankPlusMargin_IsFlooded_AndTheChannelIsNot()
    {
        var valley = new Valley();
        var states = States();

        states.Evaluate(valley.Photo(0.3, Cell(2, 1), Cell(2, 2), Cell(3, 1)), Dry, valley.Flood());

        Assert.All([Cell(2, 1), Cell(2, 2), Cell(3, 1)], cell => Assert.Equal(CellWaterState.Flooded, states.At(cell)));
        Assert.All(Valley.Channel, cell => Assert.Equal(CellWaterState.Wet, states.At(cell)));
    }

    // CA-17a: water as high but not connected to the channel is a pool, not a flood.
    [Fact]
    public void CA17a_WaterNotConnectedToTheChannel_IsNotFlooded()
    {
        var valley = new Valley();
        var states = States();

        states.Evaluate(valley.Photo(0.3, Cell(2, 1), Cell(6, 3)), Dry, valley.Flood());

        Assert.Equal(CellWaterState.Flooded, states.At(Cell(2, 1)));
        Assert.Equal(CellWaterState.Wet, states.At(Cell(6, 3)));
    }

    // CA-17b: «baja de» is strict, so 0.15 above the bank (margin − hysteresis) still floods and 0.14 does not.
    [Fact]
    public void CA17b_FallingSurface_LeavesFloodedOnlyBelowMarginMinusHysteresis()
    {
        var valley = new Valley();
        var states = States();
        var flood = valley.Flood();

        var seen = FallingSurfacesOfCA17b
            .Select(above =>
            {
                states.Evaluate(valley.Photo(above, Cell(2, 1)), Dry, flood);
                return states.At(Cell(2, 1));
            })
            .ToArray();

        Assert.Equal(
            [CellWaterState.Flooded, CellWaterState.Flooded, CellWaterState.Flooded, CellWaterState.Wet], seen);
    }

    // CA-17b: «supera en más de» is strict too.
    [Theory]
    [InlineData(0.2, CellWaterState.Wet)]
    [InlineData(0.2001, CellWaterState.Flooded)]
    public void CA17b_RisingSurface_FloodsOnlyAboveBankPlusMargin(double above, CellWaterState expected)
    {
        var valley = new Valley();
        var states = States();

        states.Evaluate(valley.Photo(above, Cell(2, 1)), Dry, valley.Flood());

        Assert.Equal(expected, states.At(Cell(2, 1)));
    }

    // CA-17c: a dam across the channel holds the water above bank + margin; what it covers upstream floods.
    [Fact]
    public void CA17c_WaterHeldByADam_FloodsWhatItCovers()
    {
        var valley = new Valley();
        var dam = Cell(5, 0);
        valley.Bed[dam.Value] = new Elevation(30_000);
        var water = valley.Water(0.4, [Cell(3, 1), Cell(4, 1), Cell(4, 2)]);
        foreach (var downstream in new[] { dam, Cell(6, 0), Cell(7, 0) })
        {
            water[downstream.Value] = 0;
        }

        var states = States();
        states.Evaluate(new WaterSheet(1, water), Dry, valley.Flood());

        Assert.All([Cell(3, 1), Cell(4, 1), Cell(4, 2)], cell => Assert.Equal(CellWaterState.Flooded, states.At(cell)));
        Assert.NotEqual(CellWaterState.Flooded, states.At(dam));
        Assert.Equal(CellWaterState.Dry, states.At(Cell(6, 1)));
    }

    // CA-17c: below the dam the channel is dry, so it connects nothing: a storm pool beside it is not a flood.
    [Fact]
    public void CA17c_PoolBesideTheDryChannelBelowADam_IsNotFlooded()
    {
        var valley = new Valley();
        var dam = Cell(5, 0);
        valley.Bed[dam.Value] = new Elevation(30_000);
        var pool = Cell(6, 1);
        var water = valley.Water(0.4, [Cell(4, 1), pool]);
        foreach (var downstream in new[] { dam, Cell(6, 0), Cell(7, 0) })
        {
            water[downstream.Value] = 0;
        }

        var states = States();
        states.Evaluate(new WaterSheet(1, water), Dry, valley.Flood());

        Assert.Equal(CellWaterState.Flooded, states.At(Cell(4, 1)));
        Assert.Equal(CellWaterState.Wet, states.At(pool));
    }

    // CA-17d: the site is 10 m from the loop downstream and 40 m from the one upstream, 0.25 m higher of bank.
    [Theory]
    [InlineData(60, 12_500, CellWaterState.Wet)]
    [InlineData(20, 10_000, CellWaterState.Flooded)]
    public void CA17d_BankBetweenTwoLoops_IsTheHighestWithinTheTolerance(
        double toleranceM, int expectedBank, CellWaterState expected)
    {
        var site = Cell(1, 1);
        var centre = Centre(site);
        var points = new[]
        {
            new ChannelBankPoint(centre with { X = centre.X + 10_000 }, new Elevation(BankUnits)),
            new ChannelBankPoint(centre with { Z = centre.Z + 40_000 }, new Elevation(BankUnits + 2_500)),
        };
        var banks = new BankElevation(Shape, points, toleranceM);
        var valley = new Valley();
        var states = States();

        states.Evaluate(
            valley.Photo(0.3, site), Dry, new FloodStates(banks, Valley.Channel, valley.BedAt, Limits));

        Assert.True(banks.TryGetAt(site, out var bank));
        Assert.Equal(expectedBank, bank.Units);
        Assert.Equal(expected, states.At(site));
    }

    // CA-47: the cells that enter and leave Flooded, ascending, without those that did not change.
    [Fact]
    public void CA47_EnteredAndLeft_ListOnlyTheCellsThatChanged_ByIndex()
    {
        var valley = new Valley();
        var states = States();
        var flood = valley.Flood();

        states.Evaluate(valley.Photo(0.3, Cell(3, 2), Cell(3, 1), Cell(1, 1)), Dry, flood);
        Assert.Equal([Cell(1, 1), Cell(3, 1), Cell(3, 2)], flood.Entered);
        Assert.Empty(flood.Left);

        // (1,1) and (3,2) dry, (3,3) has water but is cut off by (3,2), (3,1) stays and (2,1) and (0,1) come in.
        states.Evaluate(valley.Photo(0.3, Cell(3, 1), Cell(2, 1), Cell(0, 1), Cell(3, 3)), Dry, flood);
        Assert.Equal([Cell(0, 1), Cell(2, 1)], flood.Entered);
        Assert.Equal([Cell(1, 1), Cell(3, 2)], flood.Left);
    }

    // The lists depend on neither the order of the channel cells nor that of the points of its centre line.
    [Fact]
    public void EnteredAndLeft_AreTheSame_WithTheChannelAndItsPointsInAnotherOrder()
    {
        var valley = new Valley();
        var inOrder = valley.Flood();
        var reversed = new FloodStates(
            new BankElevation(Shape, Valley.Points.Reverse().ToArray(), ToleranceM),
            Valley.Channel.Reverse().ToArray(),
            valley.BedAt,
            Limits);

        var first = Lists(valley, inOrder);
        var second = Lists(valley, reversed);

        Assert.Equal(first, second);
    }

    // The hysteresis is state: it survives a save and a load.
    [Fact]
    public void Hysteresis_SurvivesSaveAndLoad()
    {
        var valley = new Valley();
        var kept = States();
        var keptFlood = valley.Flood();
        var flooded = Cell(2, 1);
        var neverFlooded = Cell(3, 1);
        kept.Evaluate(valley.Photo(0.3, flooded), Dry, keptFlood);
        var band = valley.Water(0.17, [flooded, neverFlooded]);
        kept.Evaluate(new WaterSheet(1, band), Dry, keptFlood);

        var loaded = States();
        loaded.ReadState(new CanonicalReader(Bytes(kept)));
        var loadedFlood = valley.Flood();
        kept.Evaluate(new WaterSheet(2, band), Dry, keptFlood);
        loaded.Evaluate(new WaterSheet(2, band), Dry, loadedFlood);

        Assert.Equal(CellWaterState.Flooded, loaded.At(flooded));
        Assert.Equal(CellWaterState.Wet, loaded.At(neverFlooded));
        Assert.Equal(Bytes(kept), Bytes(loaded));
        Assert.Equal(keptFlood.Entered, loadedFlood.Entered);
        Assert.Equal(keptFlood.Left, loadedFlood.Left);
    }

    // The hysteresis must be less than the margin, as the specification and the validator demand.
    [Theory]
    [InlineData(0.2)]
    [InlineData(0.3)]
    public void AHysteresisNotLessThanTheMargin_IsRejected(double hysteresisM)
    {
        var valley = new Valley();

        Assert.Throws<ArgumentOutOfRangeException>(() => new FloodStates(
            new BankElevation(Shape, Valley.Points, ToleranceM),
            Valley.Channel,
            valley.BedAt,
            Limits with { HysteresisM = hysteresisM }));
    }

    // Without any cell flooded, the bytes hashed and saved are those of before historia 026.
    [Fact]
    public void WithoutFloodedCells_TheBytesOfTheStateDoNotChange()
    {
        var valley = new Valley();
        var states = States();
        states.Evaluate(valley.Photo(0.1, Cell(2, 1)), Dry, valley.Flood());
        states.Evaluate(valley.Photo(0.1), new CellWaterStatesTests.FixedMoisture(50), valley.Flood());

        var writer = new CanonicalWriter();
        states.WriteState(writer);

        // Taken with the code of historia 025, before Flooded existed.
        Assert.Equal(8927541745462651046UL, writer.ComputeHash());
    }

    private static HydrologyFloodParameters Limits { get; } = new()
    {
        PeakInflowFactor = new Ratio(4, 1),
        PeakDays = 7,
        MarginM = MarginM,
        HysteresisM = HysteresisM,
        BankToleranceM = ToleranceM,
        MudStripDays = 10,
    };

    private static ICellMoisture Dry { get; } = new CellWaterStatesTests.FixedMoisture(0);

    private static CellWaterStates States() => new(Shape, VisibleMinDepthM, 20, 10);

    private static CellIndex Cell(int x, int z) => Shape.IndexOf(new GridCell(x, z));

    private static Mm2 Centre(CellIndex cell)
    {
        var at = Shape.CellAt(cell);
        return new Mm2(
            (at.X * GridResolve.CellSizeMm) + (GridResolve.CellSizeMm / 2),
            (at.Z * GridResolve.CellSizeMm) + (GridResolve.CellSizeMm / 2));
    }

    private static byte[] Bytes(CellWaterStates states)
    {
        var writer = new CanonicalWriter();
        states.WriteState(writer);
        return writer.WrittenBytes.ToArray();
    }

    private static List<CellIndex[]> Lists(Valley valley, FloodStates flood)
    {
        var states = States();
        var lists = new List<CellIndex[]>();
        foreach (var wet in new[] { new[] { Cell(1, 1), Cell(2, 1) }, new[] { Cell(2, 1), Cell(0, 1) } })
        {
            states.Evaluate(valley.Photo(0.3, wet), Dry, flood);
            lists.Add([.. flood.Entered]);
            lists.Add([.. flood.Left]);
        }

        return lists;
    }

    private sealed class Valley
    {
        public static readonly CellIndex[] Channel = Enumerable.Range(0, Width).Select(x => Cell(x, 0)).ToArray();

        public static readonly ChannelBankPoint[] Points =
            Channel.Select(cell => new ChannelBankPoint(Centre(cell), new Elevation(BankUnits))).ToArray();

        public Elevation[] Bed { get; } = Enumerable.Range(0, Shape.CellCount)
            .Select(cell => new Elevation(cell < Width ? 0 : FloodplainBedUnits))
            .ToArray();

        public Elevation BedAt(CellIndex cell) => Bed[cell.Value];

        public FloodStates Flood() =>
            new(new BankElevation(Shape, Points, ToleranceM), Channel, BedAt, Limits);

        /// <summary>The channel and the given cells with their surface so far above the bank; the rest dry.</summary>
        public WaterSheet Photo(double aboveBankM, params CellIndex[] wet) => new(1, Water(aboveBankM, wet));

        public int[] Water(double aboveBankM, CellIndex[] wet)
        {
            var surface = (BankUnits + (int)Math.Round(aboveBankM * Elevation.UnitsPerMetre)) * WaterPerElevationUnit;
            var water = new int[Shape.CellCount];
            foreach (var cell in Channel.Concat(wet))
            {
                water[cell.Value] = surface - (Bed[cell.Value].Units * WaterPerElevationUnit);
            }

            return water;
        }
    }
}
