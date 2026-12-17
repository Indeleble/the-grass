using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Tests.Guardado;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Simulation.Tests.Water.WaterProcessesTests;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>The water withdrawn and not yet returned, by system (historia hidrologia-024a).</summary>
public sealed class WaterLedgerTests
{
    private const int CubicMetre = 10_000;
    private const int FillStep = 2;
    private const int AskStep = 3;
    private const int Fill = 200_000;
    private const int SmallAsk = 100;
    private const int HugeAsk = 50_000_000;

    private static readonly string[] Systems = ["colonists", "irrigation", "waterworks"];
    private static readonly CellIndex NearCell = new(At(3, 3));
    private static readonly CellIndex FarCell = new(At(4, 4));

    // CA-15d.
    [Fact]
    public void Return_WithinTheBalance_IsGrantedWhole()
    {
        var ledger = WithBalances((0, 10 * CubicMetre));

        Assert.Equal(6 * CubicMetre, ledger.Grant(0, 6 * CubicMetre));
        Assert.Equal(4 * CubicMetre, ledger.BalanceOf(0));
    }

    // CA-15f.
    [Fact]
    public void Return_BeyondTheBalance_IsCutToIt()
    {
        var ledger = WithBalances((0, 3 * CubicMetre));

        Assert.Equal(3 * CubicMetre, ledger.Grant(0, 5 * CubicMetre));
        Assert.Equal(0, ledger.BalanceOf(0));
        Assert.Equal(0, ledger.Grant(1, 5 * CubicMetre));
        Assert.Equal(0, ledger.BalanceOf(1));
    }

    // CA-15i.
    [Fact]
    public void Return_ByAnotherSystem_GetsNothingAndLeavesTheOwnersBalance()
    {
        var ledger = WithBalances((0, 10 * CubicMetre));

        Assert.Equal(0, ledger.Grant(1, 10 * CubicMetre));
        Assert.Equal(0, ledger.BalanceOf(1));
        Assert.Equal(10 * CubicMetre, ledger.BalanceOf(0));
        Assert.Equal(10 * CubicMetre, ledger.Grant(0, 10 * CubicMetre));
        Assert.Equal(0, ledger.BalanceOf(0));
    }

    [Fact]
    public void Return_OfANegativeAmount_IsRejected()
    {
        var ledger = WithBalances((0, CubicMetre));

        Assert.Throws<ArgumentOutOfRangeException>(() => ledger.Grant(0, -1));
    }

    // CA-15e.
    [Theory]
    [InlineData(6, 10, 10, 4, 6)]
    [InlineData(10, 10, 5, 0, 5)]
    [InlineData(0, 10, 10, 10, 0)]
    [InlineData(0, 10, 4, 4, 0)]
    [InlineData(3, 10, 0, 0, 0)]
    [InlineData(12, 10, 2, 0, 2)]
    public void ReturnToTheSoil_FillsTheGapAndSendsTheRestToTheSheet(
        int soil, int capacity, int returned, int toSoil, int toSheet)
    {
        var split = WaterLedger.SplitSoilReturn(soil * CubicMetre, capacity * CubicMetre, returned * CubicMetre);

        Assert.Equal(new SoilReturn(toSoil * CubicMetre, toSheet * CubicMetre), split);
    }

    // CA-15k. The two withdrawals close by cell: the small one of irrigation first.
    [Fact]
    public void Balance_RisesByWhatWasServed_InTheStepThatUsesTheSummaryRStepsLater()
    {
        using var world = Withdrawing();

        world.Run(AskStep + Delay - 1);
        Assert.All(Enumerable.Range(0, Systems.Length), system => Assert.Equal(0, world.Simulation.Ledger.BalanceOf(system)));

        world.Run(1);
        var summary = world.Water.Publication.Summary!;
        Assert.Equal(AskStep, summary.Step);
        var served = summary.ServedWithdrawals;
        Assert.InRange(served[1], 1, HugeAsk - 1);
        Assert.Equal(served[1], world.Simulation.Ledger.BalanceOf(0));
        Assert.Equal(served[0], world.Simulation.Ledger.BalanceOf(1));
    }

    [Fact]
    public void Balance_DoesNotRise_WhenTheSummaryOnlyArrivesFromTheSolver()
    {
        using var world = Withdrawing();
        world.Run(AskStep);

        // Reads every summary still in the solver, that of the withdrawals included.
        var exported = world.Simulation.Export();

        var pending = exported.PendingWithdrawalSystems;
        Assert.Equal([1, 0], pending.Count > 0 ? pending[^1] : []);
        Assert.All(Enumerable.Range(0, Systems.Length), system => Assert.Equal(0, world.Simulation.Ledger.BalanceOf(system)));
    }

    // CA-15k, the transfer: closed in the act.
    [Fact]
    public void Transfer_DoesNotMoveTheBalance()
    {
        using var world = new TestWorld();
        world.OnCommands = step =>
        {
            switch (step)
            {
                case FillStep:
                    world.Water.Requests.Deposit(new WaterDeposit(FarCell, Fill));
                    break;
                case AskStep:
                    world.Water.Requests.Withdraw(new WaterWithdrawal(FarCell, 0, 1, SmallAsk));
                    world.Water.Requests.Transfer(new WaterTransfer(FarCell, NearCell, 2, 1, SmallAsk));
                    break;
            }
        };

        world.Run(AskStep + Delay);

        var summary = world.Water.Publication.Summary!;
        Assert.True(Assert.Single(summary.ServedTransfers) > 0);
        Assert.True(world.Simulation.Ledger.BalanceOf(0) > 0);
        Assert.Equal(0, world.Simulation.Ledger.BalanceOf(2));
    }

    [Fact]
    public void WithdrawalOfASystemWithoutId_IsRejectedBeforeTheSolverBegins()
    {
        using var world = new TestWorld();
        var input = new WaterStepInput { Withdrawals = [new WaterWithdrawal(FarCell, Systems.Length, 1, SmallAsk)] };

        Assert.Throws<ArgumentException>(() => world.Simulation.BeginStep(input));
        Assert.Empty(world.Solver.Inputs);
    }

    [Theory]
    [InlineData(AskStep)]
    [InlineData(AskStep + Delay - 1)]
    [InlineData(AskStep + Delay)]
    public void SavedWithRequestsInFlight_HashesTheSameAndReachesTheSameBalance(int cut)
    {
        using var uncut = Withdrawing();
        using var saved = Withdrawing();
        uncut.Run(cut);
        saved.Run(cut);

        using var loaded = Withdrawing();
        loaded.Load(SavableStateRoundTrip.Exported(saved.Water.State), saved.CompletedSteps);

        Assert.Equal(uncut.Hash(), loaded.Hash());
        uncut.Run(Delay);
        loaded.Run(Delay);
        Assert.Equal(uncut.Hash(), loaded.Hash());
        Assert.True(loaded.Simulation.Ledger.BalanceOf(0) > 0);
        Assert.Equal(Balances(uncut), Balances(loaded));
    }

    [Fact]
    public void Hash_IncludesTheBalance()
    {
        using var world = Withdrawing();
        world.Run(AskStep + Delay);
        var before = world.Hash();

        Assert.True(world.Simulation.Ledger.Grant(0, 1) > 0);

        Assert.NotEqual(before, world.Hash());
    }

    [Fact]
    public void Hash_IncludesWhoWaitsForEachPosition()
    {
        using var irrigation = Withdrawing();
        using var waterworks = Withdrawing(smallAsker: "waterworks");
        irrigation.Run(AskStep);
        waterworks.Run(AskStep);

        Assert.NotEqual(irrigation.Hash(), waterworks.Hash());
    }

    // Before the summary comes back and after it: with requests in flight and with balances.
    [Theory]
    [InlineData(AskStep)]
    [InlineData(AskStep + Delay)]
    public void Hash_DoesNotDependOnTheOrderTheSystemsAreRegisteredIn(int steps)
    {
        using var forwards = Withdrawing(Systems);
        using var backwards = Withdrawing(Systems.Reverse().ToArray());

        forwards.Run(steps);
        backwards.Run(steps);

        Assert.Equal(forwards.Hash(), backwards.Hash());
    }

    [Fact]
    public void SaveLoadedWithTheSystemsInAnotherOrder_GivesEachItsBalance()
    {
        using var saved = Withdrawing();
        saved.Run(AskStep + Delay);
        using var loaded = new TestWorld(systemIds: Systems.Reverse().ToArray());

        loaded.Load(SavableStateRoundTrip.Exported(saved.Water.State), saved.CompletedSteps);

        Assert.True(loaded.Simulation.Ledger.BalanceOf(2) > 0);
        Assert.Equal(Balances(saved), Balances(loaded).Reverse());
    }

    [Theory]
    [InlineData(AskStep)]
    [InlineData(AskStep + Delay)]
    public void SaveWithASystemTheGameDoesNotKnow_FailsNamingIt(int steps)
    {
        using var saved = Withdrawing();
        saved.Run(steps);
        var section = SavableStateRoundTrip.Exported(saved.Water.State);
        using var target = new TestWorld(systemIds: ["colonists", "waterworks"]);

        var error = Assert.Throws<InvalidDataException>(() => target.Load(section, saved.CompletedSteps));

        Assert.Contains("'irrigation'", error.Message, StringComparison.Ordinal);
    }

    // CA-15d, through the requests: the return is cut when the step closes its input and arrives as a deposit.
    [Fact]
    public void AskedReturn_WithinTheBalance_LeavesItAndReachesTheCellAsADeposit()
    {
        using var world = WithBalance();
        var owned = world.Simulation.Ledger.BalanceOf(0);
        world.Water.Requests.Return(new WaterReturn(NearCell, 0, 1, 60));
        world.Water.Requests.Deposit(new WaterDeposit(NearCell, 5));

        world.Run(1);

        Assert.Equal([new WaterDeposit(NearCell, 65)], LastInput(world).Deposits);
        Assert.Equal(owned - 60, world.Simulation.Ledger.BalanceOf(0));
    }

    // CA-15f.
    [Fact]
    public void AskedReturn_BeyondTheBalance_IsCutToIt()
    {
        using var world = WithBalance();
        var owned = (int)world.Simulation.Ledger.BalanceOf(0);
        world.Water.Requests.Return(new WaterReturn(NearCell, 0, 1, owned + SmallAsk));
        world.Water.Requests.Return(new WaterReturn(FarCell, 2, 1, SmallAsk));

        world.Run(1);

        Assert.Equal([new WaterDeposit(NearCell, owned)], LastInput(world).Deposits);
        Assert.Equal(0, world.Simulation.Ledger.BalanceOf(0));
        Assert.Equal(0, world.Simulation.Ledger.BalanceOf(2));
    }

    // CA-15i.
    [Fact]
    public void AskedReturn_ByAnotherSystem_GetsNothingAndLeavesTheOwnersBalance()
    {
        using var world = WithBalance();
        var owned = (int)world.Simulation.Ledger.BalanceOf(0);
        world.Water.Requests.Return(new WaterReturn(NearCell, 2, 1, owned));
        world.Run(1);
        Assert.Empty(LastInput(world).Deposits);
        Assert.Equal(owned, world.Simulation.Ledger.BalanceOf(0));

        world.Water.Requests.Return(new WaterReturn(NearCell, 0, 1, owned));
        world.Run(1);
        Assert.Equal([new WaterDeposit(NearCell, owned)], LastInput(world).Deposits);
        Assert.Equal(0, world.Simulation.Ledger.BalanceOf(0));
    }

    // CA-15h: what a withdrawal will be served is nobody's balance until the step that uses its summary has run.
    [Fact]
    public void AskedReturn_CannotUseAWithdrawalNotYetAnswered()
    {
        using var world = new TestWorld(systemIds: Systems);
        world.OnCommands = step =>
        {
            if (step == FillStep)
            {
                world.Water.Requests.Deposit(new WaterDeposit(FarCell, Fill));
            }

            if (step == AskStep)
            {
                world.Water.Requests.Withdraw(new WaterWithdrawal(FarCell, 0, 1, SmallAsk));
            }

            if (step >= AskStep && step <= AskStep + Delay)
            {
                world.Water.Requests.Return(new WaterReturn(NearCell, 0, 1, 1));
            }
        };

        world.Run(AskStep + Delay);

        Assert.All(
            Enumerable.Range(AskStep, Delay + 1), step => Assert.Empty(world.Solver.Inputs[step].Deposits));
        var served = world.Simulation.Ledger.BalanceOf(0);
        Assert.True(served > 0);
        world.Water.Requests.Return(new WaterReturn(NearCell, 0, 1, 1));
        world.Run(1);
        Assert.Equal([new WaterDeposit(NearCell, 1)], LastInput(world).Deposits);
    }

    // CA-15h: several returns of one system that together are more than its balance.
    [Fact]
    public void AskedReturns_TogetherBeyondTheBalance_AreTheSameInAnyOrderOfArrival()
    {
        using var forwards = WithBalance();
        using var backwards = WithBalance();
        var owned = (int)forwards.Simulation.Ledger.BalanceOf(0);
        WaterReturn[] asked =
        [
            new(NearCell, 0, 1, owned - 10),
            new(NearCell, 0, 2, 4),
            new(FarCell, 0, 1, owned),
        ];
        Array.ForEach(asked, forwards.Water.Requests.Return);
        Array.ForEach(asked.Reverse().ToArray(), backwards.Water.Requests.Return);
        Assert.Equal(forwards.Hash(), backwards.Hash());

        forwards.Run(1);
        backwards.Run(1);

        Assert.Equal(
            [new WaterDeposit(NearCell, owned - 6), new WaterDeposit(FarCell, 6)], LastInput(forwards).Deposits);
        Assert.Equal(LastInput(forwards).Deposits, LastInput(backwards).Deposits);
        Assert.Equal(forwards.Hash(), backwards.Hash());
    }

    [Fact]
    public void AskedReturn_OfANegativeAmount_IsRejected()
    {
        using var world = new TestWorld(systemIds: Systems);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => world.Water.Requests.Return(new WaterReturn(NearCell, 0, 1, -1)));
    }

    // Without a text id a request could be neither hashed nor saved.
    [Fact]
    public void RequestOfASystemWithoutId_IsRejectedWhenAsked()
    {
        using var world = new TestWorld(systemIds: Systems);
        var requests = world.Water.Requests;

        Assert.Throws<ArgumentException>(
            () => requests.Withdraw(new WaterWithdrawal(FarCell, Systems.Length, 1, SmallAsk)));
        Assert.Throws<ArgumentException>(
            () => requests.Transfer(new WaterTransfer(FarCell, NearCell, Systems.Length, 1, SmallAsk)));
        Assert.Throws<ArgumentException>(
            () => requests.Return(new WaterReturn(FarCell, Systems.Length, 1, SmallAsk)));
    }

    [Fact]
    public void Hash_IncludesTheReturnsNotYetClosed()
    {
        using var asked = new TestWorld(systemIds: Systems);
        using var silent = new TestWorld(systemIds: Systems);

        asked.Water.Requests.Return(new WaterReturn(NearCell, 0, 1, 1));

        Assert.NotEqual(silent.Hash(), asked.Hash());
    }

    [Fact]
    public void Hash_DoesNotDependOnTheOrderTheSystemsAreRegisteredIn_WithRequestsNotYetClosed()
    {
        var reversed = Systems.Reverse().ToArray();
        using var forwards = new TestWorld(systemIds: Systems);
        using var backwards = new TestWorld(systemIds: reversed);

        AskOfEveryKind(forwards, Systems);
        AskOfEveryKind(backwards, reversed);

        Assert.Equal(forwards.Hash(), backwards.Hash());
    }

    // The unit left over of a split goes by position, so the positions must not follow the registration.
    [Theory]
    [InlineData(AskStep)]
    [InlineData(AskStep + Delay)]
    public void Hash_DoesNotDependOnTheOrderTheSystemsAreRegisteredIn_WithdrawingFromOneCell(int steps)
    {
        var reversed = Systems.Reverse().ToArray();
        using var forwards = WithdrawingFromOneCell(Systems);
        using var backwards = WithdrawingFromOneCell(reversed);

        forwards.Run(steps);
        backwards.Run(steps);

        Assert.Equal(forwards.Hash(), backwards.Hash());
        Assert.Equal(Balances(forwards), Balances(backwards).Reverse());
    }

    [Fact]
    public void SavedWithReturnsNotYetClosed_HashesTheSameAndReachesTheSameBalance()
    {
        using var uncut = WithBalance();
        using var saved = WithBalance();
        uncut.Water.Requests.Return(new WaterReturn(NearCell, 0, 1, SmallAsk));
        saved.Water.Requests.Return(new WaterReturn(NearCell, 0, 1, SmallAsk));
        var owned = uncut.Simulation.Ledger.BalanceOf(0);

        using var loaded = new TestWorld(systemIds: Systems.Reverse().ToArray());
        loaded.Load(SavableStateRoundTrip.Exported(saved.Water.State), saved.CompletedSteps);

        Assert.Equal(uncut.Hash(), loaded.Hash());
        uncut.Run(1);
        loaded.Run(1);
        Assert.Equal(owned - SmallAsk, loaded.Simulation.Ledger.BalanceOf(2));
        Assert.Equal(Balances(uncut), Balances(loaded).Reverse());
    }

    [Fact]
    public void SaveWithAReturnOfASystemTheGameDoesNotKnow_FailsNamingIt()
    {
        using var saved = new TestWorld(systemIds: Systems);
        saved.Water.Requests.Return(new WaterReturn(NearCell, 1, 1, SmallAsk));
        var section = SavableStateRoundTrip.Exported(saved.Water.State);
        using var target = new TestWorld(systemIds: ["colonists", "waterworks"]);

        var error = Assert.Throws<InvalidDataException>(() => target.Load(section, saved.CompletedSteps));

        Assert.Contains("'irrigation'", error.Message, StringComparison.Ordinal);
    }

    private static WaterStepInput LastInput(TestWorld world) => world.Solver.Inputs.Values.Last();

    // Colonists and irrigation hold a balance, and nothing is asked from the next step on.
    private static TestWorld WithBalance()
    {
        var world = Withdrawing();
        world.Run(AskStep + Delay);
        Assert.True(world.Simulation.Ledger.BalanceOf(0) > SmallAsk);

        return world;
    }

    private static void AskOfEveryKind(TestWorld world, string[] ids)
    {
        var requests = world.Water.Requests;
        foreach (var id in Systems)
        {
            var system = Array.IndexOf(ids, id);
            requests.Withdraw(new WaterWithdrawal(NearCell, system, 1, SmallAsk));
            requests.Transfer(new WaterTransfer(FarCell, NearCell, system, 1, SmallAsk));
            requests.Return(new WaterReturn(FarCell, system, 1, SmallAsk));
        }
    }

    // An odd amount shared between two equal asks leaves a unit over.
    private static TestWorld WithdrawingFromOneCell(string[] ids)
    {
        var world = new TestWorld(systemIds: ids);
        world.OnCommands = step =>
        {
            switch (step)
            {
                case FillStep:
                    world.Water.Requests.Deposit(new WaterDeposit(FarCell, Fill + 1));
                    break;
                case AskStep:
                    world.Water.Requests.Withdraw(
                        new WaterWithdrawal(FarCell, Array.IndexOf(ids, "colonists"), 1, HugeAsk));
                    world.Water.Requests.Withdraw(
                        new WaterWithdrawal(FarCell, Array.IndexOf(ids, "waterworks"), 1, HugeAsk));
                    break;
            }
        };

        return world;
    }

    private static long[] Balances(TestWorld world) =>
        Enumerable.Range(0, Systems.Length).Select(world.Simulation.Ledger.BalanceOf).ToArray();

    private static WaterLedger WithBalances(params (int System, int Units)[] served)
    {
        var ledger = new WaterLedger(Systems);
        ledger.Await(served.Select(entry => new WaterWithdrawal(FarCell, entry.System, 1, entry.Units)).ToArray());
        ledger.Settle(served.Select(entry => entry.Units).ToArray());

        return ledger;
    }

    // Colonists ask for far more than there is and another system for a little, from other cells.
    private static TestWorld Withdrawing(IReadOnlyList<string>? systemIds = null, string smallAsker = "irrigation")
    {
        var ids = (systemIds ?? Systems).ToList();
        var world = new TestWorld(systemIds: ids);
        world.OnCommands = step =>
        {
            switch (step)
            {
                case FillStep:
                    world.Water.Requests.Deposit(new WaterDeposit(NearCell, Fill));
                    world.Water.Requests.Deposit(new WaterDeposit(FarCell, Fill));
                    break;
                case AskStep:
                    world.Water.Requests.Withdraw(new WaterWithdrawal(FarCell, ids.IndexOf("colonists"), 1, HugeAsk));
                    world.Water.Requests.Withdraw(new WaterWithdrawal(NearCell, ids.IndexOf(smallAsker), 1, SmallAsk));
                    break;
            }
        };

        return world;
    }
}
