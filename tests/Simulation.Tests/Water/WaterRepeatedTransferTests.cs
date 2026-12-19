using System.Linq;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Simulation.Tests.Water.WaterProcessesTests;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>Two transfers from one cell to two destinations, by the same requester, in one step (historia 049).</summary>
public sealed class WaterRepeatedTransferTests
{
    private const int Fill = 200_000;
    private const int Ask = 100;
    private const int Given = 60;
    private const int Irrigation = 1;
    private const int Colonists = 0;
    private const long Requester = 7;

    private static readonly CellIndex Source = new(At(4, 4));
    private static readonly CellIndex LowDestination = new(At(2, 2));
    private static readonly CellIndex HighDestination = new(At(3, 3));

    private static readonly WaterTransfer First = new(Source, LowDestination, Irrigation, Requester, Ask);
    private static readonly WaterTransfer Second = new(Source, HighDestination, Irrigation, Requester, Ask);

    // CA-H049-1 and CA-H049-3.
    [Fact]
    public void SecondDestination_IsRejectedWithItsDiagnostic_AndTheStepRuns()
    {
        using var world = Filled();
        world.Water.Requests.Transfer(Second);
        world.Water.Requests.Transfer(First);

        RunsWithoutFailing(world, 1);

        Assert.Equal([First], LastInput(world).Transfers);
        Assert.Equal(
            [new WaterTransferRejection(Second, WaterTransferRejection.SourceRepeated)],
            world.Water.Requests.RejectedTransfers);
    }

    // CA-H049-3 with three destinations asked out of order: the lowest goes and both others are rejected, in
    // canonical order, whatever the order of arrival.
    [Theory]
    [InlineData(0, 1, 2)]
    [InlineData(2, 1, 0)]
    [InlineData(1, 2, 0)]
    public void ThreeDestinations_KeepTheLowest_AndRejectTheOtherTwo(int first, int second, int third)
    {
        var highest = new WaterTransfer(Source, new CellIndex(At(5, 5)), Irrigation, Requester, Ask);
        WaterTransfer[] asked = [First, Second, highest];
        using var world = Filled();
        world.Water.Requests.Transfer(asked[first]);
        world.Water.Requests.Transfer(asked[second]);
        world.Water.Requests.Transfer(asked[third]);

        RunsWithoutFailing(world, 1);

        Assert.Equal([First], LastInput(world).Transfers);
        Assert.Equal(
            [
                new WaterTransferRejection(Second, WaterTransferRejection.SourceRepeated),
                new WaterTransferRejection(highest, WaterTransferRejection.SourceRepeated),
            ],
            world.Water.Requests.RejectedTransfers);
    }

    // CA-H049-2: the return granted before the rejection stays granted, and the rejection takes nothing more.
    [Fact]
    public void Rejection_LeavesTheBalanceAndTheGrantedReturn()
    {
        using var world = WithBalance();
        var owned = world.Simulation.Ledger.BalanceOf(Colonists);
        world.Water.Requests.Return(new WaterReturn(LowDestination, Colonists, Requester, Given));
        world.Water.Requests.Transfer(First);
        world.Water.Requests.Transfer(Second);

        RunsWithoutFailing(world, 1);

        Assert.Equal([new WaterDeposit(LowDestination, Given)], LastInput(world).Deposits);
        Assert.Equal(owned - Given, world.Simulation.Ledger.BalanceOf(Colonists));
        Assert.Equal(0, world.Simulation.Ledger.BalanceOf(Irrigation));
    }

    // CA-H049-2: with nothing else asked, the balance is the same before and after the step with the rejection.
    [Fact]
    public void Rejection_DoesNotMoveTheBalance()
    {
        using var world = WithBalance();
        var before = Balances(world);
        world.Water.Requests.Transfer(First);
        world.Water.Requests.Transfer(Second);

        RunsWithoutFailing(world, 1);

        Assert.Single(world.Water.Requests.RejectedTransfers);
        Assert.Equal(before, Balances(world));
    }

    // A rejection leaves nothing in the state: the step hashes as if only the first had been asked.
    [Fact]
    public void Rejection_HashesAsIfOnlyTheFirstHadBeenAsked()
    {
        using var repeated = Filled();
        using var single = Filled();
        repeated.Water.Requests.Transfer(First);
        repeated.Water.Requests.Transfer(Second);
        single.Water.Requests.Transfer(First);

        RunsWithoutFailing(repeated, 1 + Delay);
        single.Run(1 + Delay);

        Assert.Equal(single.Hash(), repeated.Hash());
    }

    // CA-H049-3, the other side: transfers from one cell by other requesters or systems all go, and the next close
    // forgets the rejections of the last one.
    [Fact]
    public void TransfersWithoutARepeatedKey_AllGo_AndNothingIsRejected()
    {
        using var world = Filled();
        world.Water.Requests.Transfer(First);
        world.Water.Requests.Transfer(Second);
        RunsWithoutFailing(world, 1);
        var byAnother = Second with { Requester = Requester + 1 };
        var ofAnother = Second with { System = Colonists };
        world.Water.Requests.Transfer(byAnother);
        world.Water.Requests.Transfer(ofAnother);
        world.Water.Requests.Transfer(First);

        RunsWithoutFailing(world, 1);

        Assert.Equal([ofAnother, First, byAnother], LastInput(world).Transfers);
        Assert.Empty(world.Water.Requests.RejectedTransfers);
    }

    // CA-H049-3: no request, however malformed its key, makes the step fail.
    private static void RunsWithoutFailing(TestWorld world, int steps) =>
        Assert.Null(Record.Exception(() => world.Run(steps)));

    private static WaterStepInput LastInput(TestWorld world) => world.Solver.Inputs.Values.Last();

    private static long[] Balances(TestWorld world) =>
        Enumerable.Range(0, 3).Select(world.Simulation.Ledger.BalanceOf).ToArray();

    // Water in the source, and nothing asked yet.
    private static TestWorld Filled()
    {
        var world = new TestWorld();
        world.Water.Requests.Deposit(new WaterDeposit(Source, Fill));
        world.Run(1);

        return world;
    }

    // Colonists hold a balance from a withdrawal already answered.
    private static TestWorld WithBalance()
    {
        var world = Filled();
        world.Water.Requests.Withdraw(new WaterWithdrawal(Source, Colonists, Requester, Ask));
        world.Run(1 + Delay);
        Assert.True(world.Simulation.Ledger.BalanceOf(Colonists) >= Ask);

        return world;
    }
}
