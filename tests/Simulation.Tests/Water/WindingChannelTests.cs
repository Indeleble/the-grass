using System;
using System.Linq;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// Story 059: a river that turns at every cell, as one that crosses the grid at 45°, runs as deep as a straight one, and
/// its push does not lift the water onto a bank higher than its surface.
/// </summary>
public sealed class WindingChannelTests
{
    // Both fail today; the story that changes the diffusion takes this away.
    private const string Pending = "Story hidrologia 059: waits for the decision on the θ diffusion of ADR-0001.";

    private const int ChannelCells = 60;
    private const int Origin = 4;
    private const double FallPerCellMetres = 0.0013;
    private const double BankMetres = 0.5;

    // The river of a step falls on one cell: a wall round the first cells keeps that burst out of what is tested.
    private const int WalledCells = 12;
    private const double WallMetres = 20;

    // 90 L/s, a quarter of what the straight channel holds, for a step of 60 s.
    private const int InflowUnitsPerStep = 90 * 10 * 60;
    private const int Steps = 150;

    // Halfway down the channel, away from both ends.
    private const int Middle = ChannelCells / 2;

    // Two cells of channel 0.4 m deep, whose water runs at 0.18 m²/s towards a bank 0.5 m high with a wet film on it.
    [Fact(Skip = Pending)]
    public void WaterBelowTheBank_IsNotLiftedOntoIt()
    {
        const int film = 10;
        var shape = new GridShape(3, 1, 1);
        using var solver = new CpuWaterSolver(
            shape, WaterTestValley.Bed(shape, (x, _) => x == 2 ? BankMetres : 0),
            WaterTestValley.Parameters with { StepSeconds = 1 }, WaterTestValley.Runner);
        var state = new WaterState(shape);
        state.SetWater(new CellIndex(0), WaterTestValley.UnitsPerMetre * 2 / 5);
        state.SetWater(new CellIndex(1), WaterTestValley.UnitsPerMetre * 2 / 5);
        state.SetWater(new CellIndex(2), film);
        state.SetFlow(new FaceIndex(0), 0.18);
        solver.Load(state);

        solver.BeginStep(1, new WaterStepInput(), 2);
        solver.Advance(1);
        solver.Advance(1);

        Assert.InRange(solver.ExportState().WaterAt(new CellIndex(2)), 0, film);
    }

    [Fact(Skip = Pending)]
    public void AChannelThatTurnsAtEveryCell_RunsAsDeepAsAStraightOne()
    {
        var (straight, straightChannel) = Settled(turns: false);
        var (winding, windingChannel) = Settled(turns: true);

        var expected = straight[straightChannel[Middle]];
        Assert.InRange(winding[windingChannel[Middle]], expected * 0.9, expected * 1.1);
    }

    private static (int[] Water, int[] Channel) Settled(bool turns)
    {
        var (width, height) = turns ? (48, 48) : (80, 16);
        var channel = Enumerable.Range(0, ChannelCells)
            .Select(along => turns ? (X: (along + 1) / 2, Z: along / 2) : (X: along, Z: 0))
            .Select(cell => ((cell.Z + Origin) * width) + cell.X + Origin)
            .ToArray();

        double Bed(int x, int z)
        {
            var along = Math.Clamp(x - Origin + (turns ? z - Origin : 0), 0, ChannelCells - 1);
            var bank = along < WalledCells ? WallMetres : BankMetres;
            return 10 - (along * FallPerCellMetres) + (channel.Contains((z * width) + x) ? 0 : bank);
        }

        using var valley = new WaterTestValley(width, height, Bed, (_, _) => 0);
        var river = new WaterStepInput
        {
            RiverInflows = [new WaterDeposit(new CellIndex(channel[0]), InflowUnitsPerStep)],
            Outlets = [new CellIndex(channel[^1])],
        };
        valley.Run(Steps, _ => river);

        // The outlet is emptied at every substep.
        return (valley.Water(), channel[..^1]);
    }
}
