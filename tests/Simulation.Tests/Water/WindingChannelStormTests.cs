using System;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// Story hidrologia 059 (CA-H059-4): the θ diffusion calms still water without holding back the one that runs. A
/// storm on a small valley leaves by a winding channel as it does with the same cells and no diffusion.
/// </summary>
public sealed class WindingChannelStormTests
{
    private const int WidthCells = 256;
    private const int HeightCells = 32;

    // How far it goes before it winds back, one cell across for every four along.
    private const int TurnCells = 32;
    private const int CellsPerTurn = 4;
    private const double FallPerCellMetres = 0.0013;
    private const double SlopePerCellMetres = 0.005;
    private const double ChannelDepthMetres = 0.5;
    private const double StormMetres = 0.02;
    private const int StepsPerHour = 60;

    // 5 cm: what counts as flooded in the validation of ADR-0001. The thresholds are tighter than those of its valley of
    // 1 km (11 % and 0.9), as less builds up in one of 512 m.
    private const int FloodedUnits = WaterTestValley.UnitsPerMetre / 20;
    private const double LargestVolumeGap = 0.01;
    private const double SmallestIoU = 0.98;

    private static readonly WaterStepInput Outflow = new()
    {
        Outlets = [.. Enumerable.Range(1, HeightCells).Select(row => new CellIndex((row * WidthCells) - 1))],
    };

    [Theory]
    [InlineData(20)]
    [InlineData(StepsPerHour)]
    public void AStorm_LeavesAsItDoesWithoutTheDiffusion(int steps)
    {
        var expected = AfterTheStorm(new Ratio(1, 1), steps);
        var actual = AfterTheStorm(WaterTestValley.Parameters.DiffusionTheta, steps);

        var total = expected.Sum(units => (double)units);
        Assert.InRange(actual.Sum(units => (double)units), total * (1 - LargestVolumeGap), total * (1 + LargestVolumeGap));
        Assert.InRange(FloodedIoU(expected, actual), SmallestIoU, 1);
    }

    private static int[] AfterTheStorm(Ratio theta, int steps)
    {
        using var valley = new WaterTestValley(
            WidthCells, HeightCells, BedMetres, (_, _) => StormMetres, WaterTestValley.Parameters with { DiffusionTheta = theta });
        valley.Run(steps, _ => Outflow);

        return valley.Water();
    }

    // A valley towards the east whose channel, three cells wide, winds between its two sides.
    private static double BedMetres(int x, int z)
    {
        var turn = x % (2 * TurnCells);
        var middle = ((HeightCells - (TurnCells / CellsPerTurn)) / 2)
            + (Math.Min(turn, (2 * TurnCells) - turn) / CellsPerTurn);
        var away = Math.Abs(z - middle);
        var bed = 10 - (x * FallPerCellMetres) + (away * SlopePerCellMetres);

        return away <= 1 ? bed - ChannelDepthMetres : bed;
    }

    private static double FloodedIoU(int[] expected, int[] actual)
    {
        var both = expected.Zip(actual).Count(pair => pair.First > FloodedUnits && pair.Second > FloodedUnits);
        var either = expected.Zip(actual).Count(pair => pair.First > FloodedUnits || pair.Second > FloodedUnits);
        Assert.True(both > 0, "nothing is flooded: the comparison proves nothing");

        return (double)both / either;
    }
}
