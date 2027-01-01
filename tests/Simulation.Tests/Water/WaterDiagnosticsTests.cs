using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using TestWorld = TheGrass.Simulation.Tests.Water.WaterProcessesTests.TestWorld;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>The balance of the surface water the developer follows (story montaje 047).</summary>
public sealed class WaterDiagnosticsTests
{
    private const int Interval = 2;
    private const int Steps = 13;
    private const int StormStep = 3;
    private const int DepositStep = 2;
    private const int WithdrawalStep = 6;
    private const int AskedUnits = 5_000;

    // CA-H047M-1 and 2
    [Fact]
    public void Balance_WithEverySourceAndExit_ClosesAtZeroInEveryStretch()
    {
        var (world, balances) = Followed(new TestWorld(stormStep: StormStep));
        using (world)
        {
            world.OnCommands = step =>
            {
                if (step == DepositStep)
                {
                    world.Water.Requests.Deposit(new WaterDeposit(Centre, AskedUnits));
                }
                else if (step == WithdrawalStep)
                {
                    world.Water.Requests.Withdraw(new WaterWithdrawal(Centre, 1, 1, 10));
                }
            };

            world.Run(Steps);

            // The last summary published is of R steps before.
            Assert.Equal([2L, 4L, 6L, 8L, 10L], balances.Select(balance => balance.Step));
            Assert.All(balances, balance => Assert.Equal(0, balance.DiscrepancyUnits));
            Assert.Equal(balances[^1].TotalUnits, balances.Sum(balance => balance.ChangeUnits));

            var inputs = world.Solver.Inputs.Where(input => input.Key <= 10).Select(input => input.Value).ToArray();
            Assert.Equal(inputs.Sum(input => input.RiverInflows.Sum(inflow => (long)inflow.Units)), balances.Sum(b => b.RiverUnits));
            Assert.Equal(
                AskedUnits + inputs.Sum(input => input.Rain.Sum(rain => (long)rain.UnitsPerCell * CellCount)),
                balances.Sum(b => b.AddedUnits));
            Assert.Equal(10, balances.Sum(b => b.WithdrawnUnits));
            Assert.True(balances.Sum(b => b.RiverUnits) > 0);
        }
    }

    // CA-H047M-1
    [Fact]
    public void Balance_CountsWhatLeavesTheMap()
    {
        var (world, balances) = Followed(WaterProcessesTests.DayWorld());
        using (world)
        {
            world.Run(Steps);

            Assert.True(balances.Sum(balance => balance.OutflowUnits) > 0);
            Assert.All(balances, balance => Assert.Equal(0, balance.DiscrepancyUnits));
        }
    }

    // CA-H047M-2: the summary the game starts with does not know of the water the solver holds.
    [Fact]
    public void Balance_WhenWaterAppears_IsOffByIt()
    {
        var state = new WaterState(Shape);
        state.SetWater(Centre, AskedUnits);
        var (world, balances) = Followed(new TestWorld(state));
        using (world)
        {
            world.Run(Steps);

            Assert.Equal(AskedUnits, balances[0].DiscrepancyUnits);
            Assert.All(balances.Skip(1), balance => Assert.Equal(0, balance.DiscrepancyUnits));
        }
    }

    [Theory]
    [InlineData(100, 60, 0, 10, 0, 50)]
    [InlineData(-100, 0, 0, 20, 30, -50)]
    public void Discrepancy_IsTheChangeThatNothingExplains(
        long change, long river, long added, long outflow, long withdrawn, long expected) =>
        Assert.Equal(expected, new WaterBalance(1, 0, change, river, added, outflow, withdrawn).DiscrepancyUnits);

    // Followed from the middle of a game, the steps whose rain and deposits it did not see are left out.
    [Fact]
    public void Balance_FollowedLate_StillCloses()
    {
        using var world = new TestWorld(stormStep: StormStep);
        world.Run(StormStep + 1);
        var balances = Follow(world, []);

        world.Run(Steps);

        Assert.NotEmpty(balances);
        Assert.All(balances, balance => Assert.Equal(0, balance.DiscrepancyUnits));
    }

    // CA-H047M-3: every sheet once, whoever asked for it.
    [Fact]
    public void Sheet_OfTheDayClose_IsToldOnce()
    {
        var sheets = new List<WaterSheet>();
        using var world = WaterProcessesTests.DayWorld();
        Follow(world, sheets);

        world.Run(Steps);

        Assert.Same(world.Water.Publication.Sheet, Assert.Single(sheets));
    }

    // CA-H047M-5
    [Fact]
    public void Following_DoesNotChangeTheHash()
    {
        using var plain = new TestWorld(stormStep: StormStep);
        var (followed, _) = Followed(new TestWorld(stormStep: StormStep));
        using (followed)
        {
            plain.Run(Steps);
            followed.Run(Steps);

            Assert.Equal(plain.Hash(), followed.Hash());
        }
    }

    private static readonly CellIndex Centre = new(WaterProcessesTests.At(4, 4));
    private static readonly GridShape Shape = new(8, 8, 4);

    private static int CellCount => Shape.CellCount;

    private static (TestWorld World, List<WaterBalance> Balances) Followed(TestWorld world) => (world, Follow(world, []));

    private static List<WaterBalance> Follow(TestWorld world, List<WaterSheet> sheets)
    {
        var balances = new List<WaterBalance>();
        world.Water.Diagnostics = new WaterDiagnostics(Interval, balances.Add, sheets.Add);
        return balances;
    }
}
