using System.Linq;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Simulation.Tests.Water.WaterProcessesTests;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// Requests of the same key whose units add up to more than an int (historia 050, CA-H050-4): the close leaves out the
/// one that does not fit, whatever the order of arrival, and neither the step nor the ledger suffers for it.
/// </summary>
public sealed class WaterRequestOverflowTests
{
    private const int Fill = 200_000;
    private const int Ask = 100;
    private const int Given = 60;
    private const int Irrigation = 1;
    private const int Colonists = 0;
    private const long Requester = 7;

    private static readonly CellIndex Source = new(At(4, 4));
    private static readonly CellIndex Destination = new(At(2, 2));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TransfersThatOverflow_RejectTheLargest_WithItsDiagnostic_AndTheStepRuns(bool largestFirst)
    {
        var small = new WaterTransfer(Source, Destination, Irrigation, Requester, Ask);
        var large = small with { Units = int.MaxValue };
        using var world = Filled();
        AskBoth(largestFirst, () => world.Water.Requests.Transfer(large), () => world.Water.Requests.Transfer(small));

        RunsWithoutFailing(world, 1);

        Assert.Equal([small], LastInput(world).Transfers);
        Assert.Equal(
            [new WaterTransferRejection(large, WaterTransferRejection.UnitsOverflow)],
            world.Water.Requests.RejectedTransfers);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WithdrawalsThatOverflow_LeaveOutTheLargest_AndTheStepRuns(bool largestFirst)
    {
        var small = new WaterWithdrawal(Source, Colonists, Requester, Ask);
        using var world = Filled();
        AskBoth(
            largestFirst,
            () => world.Water.Requests.Withdraw(small with { Units = int.MaxValue }),
            () => world.Water.Requests.Withdraw(small));

        RunsWithoutFailing(world, 1);

        Assert.Equal([small], LastInput(world).Withdrawals);
        Assert.Equal(1, world.Water.Requests.OverflowedRequests);
    }

    [Fact]
    public void DepositsThatOverflow_LeaveOutTheLargest_AndTheStepRuns()
    {
        using var world = Filled();
        world.Water.Requests.Deposit(new WaterDeposit(Source, int.MaxValue));
        world.Water.Requests.Deposit(new WaterDeposit(Source, Ask));

        RunsWithoutFailing(world, 1);

        Assert.Equal([new WaterDeposit(Source, Ask)], LastInput(world).Deposits);
        Assert.Equal(1, world.Water.Requests.OverflowedRequests);
    }

    // The return would join a deposit it does not fit beside: it is left out before the ledger grants it, and the
    // next close neither finds it again nor takes it from the balance.
    [Fact]
    public void ReturnThatWouldOverflowItsCell_IsLeftOut_WithoutTouchingTheLedger_OnEveryClose()
    {
        using var world = WithBalance();
        var before = Balances(world);
        var deposit = new WaterDeposit(Destination, int.MaxValue - Given + 1);
        world.Water.Requests.Deposit(deposit);
        world.Water.Requests.Return(new WaterReturn(Destination, Colonists, Requester, Given));

        var first = Record.Exception(() => world.Water.Requests.Close());
        var (_, _, deposits) = world.Water.Requests.Close();

        Assert.Null(first);
        Assert.Empty(deposits);
        Assert.Equal(before, Balances(world));
    }

    [Fact]
    public void ReturnsThatOverflow_LeaveOutTheLargest_AndGrantOnlyTheOther()
    {
        using var world = WithBalance();
        var owned = world.Simulation.Ledger.BalanceOf(Colonists);
        var give = new WaterReturn(Destination, Colonists, Requester, Given);
        world.Water.Requests.Return(give with { Units = int.MaxValue });
        world.Water.Requests.Return(give);

        WaterDeposit[] deposits = [];
        var error = Record.Exception(() => deposits = world.Water.Requests.Close().Deposits);

        Assert.Null(error);
        Assert.Equal([new WaterDeposit(Destination, Given)], deposits);
        Assert.Equal(owned - Given, world.Simulation.Ledger.BalanceOf(Colonists));
        Assert.Equal(1, world.Water.Requests.OverflowedRequests);
    }

    // The hash reads the requests between steps, merged as the close merges them.
    [Fact]
    public void RequestsThatOverflow_HashBetweenSteps_AsIfOnlyTheOneThatFitsHadBeenAsked()
    {
        using var overflowing = Filled();
        using var single = Filled();
        var small = new WaterTransfer(Source, Destination, Irrigation, Requester, Ask);
        overflowing.Water.Requests.Transfer(small with { Units = int.MaxValue });
        overflowing.Water.Requests.Transfer(small);
        single.Water.Requests.Transfer(small);

        var hash = Record.Exception(() => overflowing.Hash());

        Assert.Null(hash);
        Assert.Equal(single.Hash(), overflowing.Hash());
    }

    private static void AskBoth(bool largestFirst, System.Action largest, System.Action other)
    {
        (largestFirst ? largest : other)();
        (largestFirst ? other : largest)();
    }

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
