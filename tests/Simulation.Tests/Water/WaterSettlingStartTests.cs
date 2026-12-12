using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

public sealed class WaterSettlingStartTests
{
    private const int Width = 20;
    private const int Height = 12;
    private const double CellSideM = 2;
    private const int UnitsPerMetre = WaterTestValley.UnitsPerMetre;

    // The channel: rows 4 to 6, 6 m wide, falling 1 cm per cell (0.005), from the west edge to the east one.
    private const int ChannelFirstRow = 4;
    private const int ChannelRows = 3;
    private const double FallPerCellM = 0.01;
    private const double ChannelWidthM = ChannelRows * CellSideM;
    private const double Slope = FallPerCellM / CellSideM;
    private const double ManningN = 0.035;
    private const double VisibleMinM = 0.05;

    [Theory]
    [InlineData(1, 1)]
    [InlineData(5, 1)]
    public void The_channel_carries_the_inflow_at_its_regime_depth(int numerator, int denominator)
    {
        var water = Settle(Bed(), new Ratio(numerator, denominator));

        var depth = DepthM(water, 10, ChannelFirstRow);
        Assert.All(ChannelCells(), cell => Assert.Equal(depth, DepthM(water, cell.X, cell.Z), 4));

        // Manning for a rectangular section: the depth found carries the inflow back.
        var radius = ChannelWidthM * depth / (ChannelWidthM + (2 * depth));
        var discharge = ChannelWidthM * depth * Math.Pow(radius, 2.0 / 3) * Math.Sqrt(Slope) / ManningN;
        Assert.Equal((double)numerator / denominator, discharge, 2);
    }

    [Fact]
    public void A_hollow_of_the_channel_fills_to_its_spill_level_under_the_regime_sheet()
    {
        var bed = Bed();
        Lower(bed, 8, ChannelFirstRow + 1, 0.5);

        var water = Settle(bed, new Ratio(1, 1));

        // It spills over the next cell downstream, one cell of fall below the rim it was dug from.
        Assert.Equal(
            DepthM(water, 3, ChannelFirstRow) + 0.5 - FallPerCellM, DepthM(water, 8, ChannelFirstRow + 1), 4);
    }

    [Fact]
    public void The_start_pond_fills_up_to_the_lowest_point_of_its_rim()
    {
        var bed = Bed();
        Lower(bed, 5, 9, 1.0);
        Lower(bed, 6, 9, 0.8);
        // A notch in the rim, 0.3 m below the ground, towards the channel.
        Lower(bed, 5, 8, 0.3);
        Lower(bed, 5, 7, 0.3);
        var rim = bed.ToArray();

        var water = Settle(rim, new Ratio(1, 1), pond: [(5, 9), (6, 9)]);

        // The notch drains into the channel, 3 m lower, so the pond stands at the notch.
        Assert.Equal(0.7, DepthM(water, 5, 9), 4);
        Assert.Equal(0.51, DepthM(water, 6, 9), 4);
    }

    [Fact]
    public void A_hollow_the_river_does_not_reach_stays_dry_and_so_does_the_dry_ground()
    {
        var bed = Bed();
        Lower(bed, 12, 10, 1.0);

        var water = Settle(bed, new Ratio(1, 1));

        var channel = ChannelCells().Select(cell => (cell.Z * Width) + cell.X).ToHashSet();
        Assert.All(
            Enumerable.Range(0, Width * Height).Where(cell => !channel.Contains(cell)),
            cell => Assert.Equal(0, water.WaterAt(new CellIndex(cell))));
    }

    [Fact]
    public void Every_cell_of_the_channel_and_of_the_start_pond_shows_water()
    {
        // A trickle, and a pond without a hollow.
        var water = Settle(Bed(), new Ratio(1, 10_000), pond: [(5, 7), (6, 7)]);

        var visible = (int)(VisibleMinM * UnitsPerMetre);
        Assert.All(
            ChannelCells().Append((X: 5, Z: 7)).Append((X: 6, Z: 7)),
            cell => Assert.True(water.WaterAt(Index(cell.X, cell.Z)) >= visible));
    }

    [Fact]
    public void The_same_valley_settles_the_same_twice_and_its_ground_does_not_change()
    {
        var bed = Bed();
        Lower(bed, 8, ChannelFirstRow, 0.5);
        var before = bed.ToArray();

        var first = Settle(bed, new Ratio(1, 1), pond: [(5, 7)]);
        var second = Settle(bed, new Ratio(1, 1), pond: [(5, 7)]);

        Assert.All(
            Enumerable.Range(0, Width * Height),
            cell => Assert.Equal(first.WaterAt(new CellIndex(cell)), second.WaterAt(new CellIndex(cell))));
        Assert.Equal(before, bed);
    }

    [Fact]
    public void A_channel_that_does_not_reach_its_entry_from_its_exit_is_rejected()
    {
        var valley = Valley(Bed(), []) with { Channel = [.. ChannelCells().Where(c => c.X != 10).Select(c => Index(c.X, c.Z))] };

        Assert.Throws<ArgumentException>(() => WaterSettlingStart.Build(valley, River(new Ratio(1, 1))));
    }

    private static WaterState Settle(Elevation[] bed, Ratio inflow, (int X, int Z)[]? pond = null) =>
        WaterSettlingStart.Build(Valley(bed, pond ?? []), River(inflow));

    private static SettlingRiver River(Ratio inflow) => new(inflow, new Ratio(35, 1000), VisibleMinM);

    private static SettlingValley Valley(Elevation[] bed, (int X, int Z)[] pond) => new(
        Shape(),
        bed,
        [.. ChannelCells().Select(c => Index(c.X, c.Z))],
        [.. pond.Select(c => Index(c.X, c.Z))],
        [.. ChannelCells().Where(c => c.X == 0).Select(c => Index(c.X, c.Z))],
        [.. ChannelCells().Where(c => c.X == Width - 1).Select(c => Index(c.X, c.Z))]);

    // Banks 3 m over the channel, everything falling towards the east.
    private static Elevation[] Bed() => WaterTestValley.Bed(
        Shape(),
        (x, z) => ((Width - 1 - x) * FallPerCellM) + (IsChannelRow(z) ? 10 : 13));

    private static GridShape Shape() => new(Width, Height, 4);

    private static bool IsChannelRow(int z) => z >= ChannelFirstRow && z < ChannelFirstRow + ChannelRows;

    private static IEnumerable<(int X, int Z)> ChannelCells() =>
        from z in Enumerable.Range(ChannelFirstRow, ChannelRows)
        from x in Enumerable.Range(0, Width)
        select (x, z);

    private static CellIndex Index(int x, int z) => new((z * Width) + x);

    private static void Lower(Elevation[] bed, int x, int z, double metres)
    {
        var cell = (z * Width) + x;
        bed[cell] = new Elevation(bed[cell].Units - (int)Math.Round(metres * 10_000));
    }

    private static double DepthM(WaterState water, int x, int z) =>
        (double)water.WaterAt(Index(x, z)) / UnitsPerMetre;
}
