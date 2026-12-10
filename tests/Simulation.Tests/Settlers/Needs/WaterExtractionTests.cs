using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Settlers.Needs;
using TheGrass.Simulation.Tests.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Needs;

/// <summary>
/// Extraction of water and its deferred balance (story necesidades-010: CA-29, CA-30, CA-59, CA-101).
/// Needs and schedule are those of data/; hydrology, paths, homes and transport are doubles.
/// </summary>
public sealed class WaterExtractionTests
{
    private const int Water = 0;
    private const int Food = 1;
    private const int StepSeconds = 60;

    // A drink of 0.1 h takes six steps.
    private const int ServiceSteps = 6;
    private const long Pond = 7;
    private const long Home = 40;

    private static readonly ContentSet Content = DataFolderTests.LoadBaseGame();
    private static readonly NeedsDefinition Needs = Typed<NeedsDefinition>(NeedsDefinitionValidator.NeedsName);
    private static readonly ScheduleDefinition Schedule =
        Typed<ScheduleDefinition>(NeedsDefinitionValidator.ScheduleName);

    private static readonly DaySchedule Colony = DaySchedule.FromDefinition(Schedule);

    // CA-29: 3 l drunk in a day are 3 l withdrawn and 3 l given back to the home cell.
    [Fact]
    public void DepositDay_ThreeLitresDrunkInADay_WithdrawsThemAndGivesThemBackToTheHome()
    {
        var world = new World();
        world.Hydrology.Fill(Pond, 1000);
        world.Settler(1, water: "50");

        world.Drink(At(12));
        world.SetWater(1, "50");
        world.Drink(At(19));
        world.Extraction.DepositDay();

        Assert.Equal([15L, 15L], world.Hydrology.Withdrawals.Select(withdrawal => withdrawal.Units));
        Assert.All(world.Hydrology.Withdrawals, withdrawal => Assert.Equal(Pond, withdrawal.Cell));
        Assert.Equal([(Home, 30L)], world.Hydrology.Deposits);
    }

    [Fact]
    public void DepositDay_TheDayAlreadyDeposited_GivesNothingBackTwice()
    {
        var world = new World();
        world.Hydrology.Fill(Pond, 1000);
        world.Settler(1, water: "50");
        world.Drink(At(12));

        world.Extraction.DepositDay();
        world.Extraction.DepositDay();

        Assert.Equal([(Home, 15L)], world.Hydrology.Deposits);
    }

    // CA-30, with k = 2 so that half of what each asks is a whole number of units of 0.1 l.
    [Theory]
    [InlineData(1, 2, 3)]
    [InlineData(3, 2, 1)]
    public void Receive_ACellWithHalfOfWhatThreeAsk_GivesEachTheSameFractionInAnyOrder(int a, int b, int c)
    {
        var world = new World(calendarFactor: "2");
        world.Hydrology.Fill(Pond, 30);
        string[] water = ["40", "68", "84"];
        foreach (var id in new[] { a, b, c })
        {
            world.Settler(id, water: water[id - 1]);
        }

        world.Drink(At(12));

        Assert.Equal([30L, 20L, 10L], world.Hydrology.Withdrawals.Select(withdrawal => withdrawal.Units));
        Assert.Equal(["64", "84", "92"], Enumerable.Range(1, 3).Select(id => Text(world.WaterOf(id))));
    }

    // CA-30: nothing is created and everyone chooses again in the step after the service ends.
    [Fact]
    public void Receive_AnEmptyCell_RaisesNoLevelAndEveryoneAsksAgain()
    {
        var world = new World();
        world.Hydrology.Fill(Pond, 0);
        world.Settler(1, water: "40");
        world.Settler(2, water: "68");

        world.Drink(At(12));
        var afterTheFirst = (world.WaterOf(1), world.WaterOf(2), world.Hydrology.Withdrawals.Count);
        world.Step(At(12, 7));
        world.Step(At(12, 8));
        world.Extraction.DepositDay();

        Assert.Equal((Number("40"), Number("68"), 2), afterTheFirst);
        Assert.Equal(4, world.Hydrology.Withdrawals.Count);
        Assert.Empty(world.Hydrology.Deposits);
    }

    // CA-59: the level rises when the answer arrives, by the same points at any calendar factor.
    [Theory]
    [InlineData("1")]
    [InlineData("5")]
    [InlineData("50")]
    public void Receive_TheStepAfterDrinking_RaisesTheLevelAndNotBefore(string calendarFactor)
    {
        var world = new World(calendarFactor);
        world.Hydrology.Fill(Pond, 10_000);
        world.Settler(1, water: "50");

        world.Step(At(12));
        world.Step(At(12, 1));
        var atTheDrink = world.WaterOf(1);
        world.Step(At(12, 2));

        Assert.Equal(Number("50"), atTheDrink);
        Assert.Equal(Number("98"), world.WaterOf(1));
    }

    // CA-101: drunk just before the daily step, answered R steps later.
    [Fact]
    public void DepositDay_AnAnswerStillPending_LeavesItForTheNextDayWithoutAskingAgain()
    {
        // The answer takes longer than the service, so the settler is free to choose while it waits.
        var world = new World(answerDelaySteps: 8);
        world.Hydrology.Fill(Pond, 1000);
        world.Settler(1, water: "40");
        world.Step(At(12));
        world.Step(At(12, 1));

        world.Extraction.DepositDay();
        var firstDay = world.Hydrology.Deposits.ToList();
        for (var step = 2; step < 10; step++)
        {
            world.Step(At(12, step));
        }

        var levelWhileWaiting = world.WaterOf(1);
        var withdrawalsWhileWaiting = world.Hydrology.Withdrawals.Count;
        world.Step(At(12, 10));
        world.Extraction.DepositDay();

        Assert.Empty(firstDay);
        Assert.Equal(Number("40"), levelWhileWaiting);
        Assert.Equal(1, withdrawalsWhileWaiting);
        Assert.Equal(Number("88"), world.WaterOf(1));
        Assert.Equal([(Home, 15L)], world.Hydrology.Deposits);
    }

    // CA-101: what is served to a settler that died goes back to the home it had.
    [Fact]
    public void DepositDay_TheDrinkerDiedBeforeTheAnswer_GivesItBackToTheHomeItHad()
    {
        var world = new World(answerDelaySteps: 3);
        world.Hydrology.Fill(Pond, 1000);
        world.Settler(1, water: "40");
        world.Step(At(12));
        world.Step(At(12, 1));

        world.Die(1);
        world.Homes.Move(1, 99);
        world.Extraction.DepositDay();
        for (var step = 2; step < 6; step++)
        {
            world.Step(At(12, step));
        }

        world.Extraction.DepositDay();

        Assert.Equal([(Home, 15L)], world.Hydrology.Deposits);
    }

    [Fact]
    public void DepositDay_TwoHomes_GivesEachCellItsOwnByAscendingCell()
    {
        var world = new World();
        world.Hydrology.Fill(Pond, 1000);
        world.Homes.Move(1, 99);
        world.Settler(1, water: "40");
        world.Settler(2, water: "68");
        world.Settler(3, water: "84");

        world.Drink(At(12));
        world.Extraction.DepositDay();

        Assert.Equal([(Home, 15L), (99L, 15L)], world.Hydrology.Deposits);
    }

    // Rule 21 and ADR-0004: what does not make a whole unit of 0.1 l is drawn later, never lost.
    [Fact]
    public void Consume_AmountsThatAreNotWholeUnits_CarryTheRestToTheNextDrink()
    {
        var world = new World(calendarFactor: "6.0875");
        world.Hydrology.Fill(Pond, 1000);
        world.Settler(1, water: "84");

        foreach (var hour in new[] { 12, 13, 19 })
        {
            world.SetWater(1, "84");
            world.Drink(At(hour));
        }

        // 30.4375 units each: 91.3125 in all.
        Assert.Equal([30L, 30L, 31L], world.Hydrology.Withdrawals.Select(withdrawal => withdrawal.Units));
    }

    [Fact]
    public void Consume_WhatIsNotWater_GoesToTheOtherSupply()
    {
        var world = new World();
        var food = new NeedConsumption(new SettlerId(1), Food, Number("1"));

        world.Extraction.Consume(food);
        world.Extraction.SendWithdrawals(world.Selection);

        Assert.Equal([food], world.Other.Taken);
        Assert.Empty(world.Hydrology.Withdrawals);
    }

    [Fact]
    public void Receive_AnAnswerNobodyAskedFor_IsRejected()
    {
        var world = new World();

        Assert.Throws<InvalidOperationException>(
            () => world.Extraction.Receive(new WaterServed(new SettlerId(1), 15), world.Selection));
    }

    [Fact]
    public void SendWithdrawals_InAnyOrderOfSettlers_SendsByIdAndLeavesTheSameState()
    {
        var forwards = WorldAfterDrinking([1, 2, 3]);
        var backwards = WorldAfterDrinking([3, 2, 1]);

        Assert.Equal([1L, 2L, 3L], forwards.Hydrology.Withdrawals.Select(withdrawal => withdrawal.Settler.Value));
        Assert.Equal(forwards.Hydrology.Withdrawals, backwards.Hydrology.Withdrawals);
        Assert.Equal(forwards.Hash(), backwards.Hash());
    }

    [Fact]
    public void WriteState_APendingAnswerADayTotalAndACarry_ArePartOfTheHash()
    {
        var world = new World(calendarFactor: "6.0875", answerDelaySteps: 2);
        world.Hydrology.Fill(Pond, 1000);
        world.Settler(1, water: "84");
        var empty = world.Hash();

        world.Step(At(12));
        world.Step(At(12, 1));
        var pending = world.Hash();
        world.Step(At(12, 2));
        world.Step(At(12, 3));
        world.Step(At(12, 4));
        var answered = world.Hash();
        world.Extraction.DepositDay();
        var carrying = world.Hash();
        world.Die(1);

        Assert.Equal(4, new[] { empty, pending, answered, carrying }.Distinct().Count());
        Assert.Equal(empty, world.Hash());
    }

    private static World WorldAfterDrinking(int[] order)
    {
        var world = new World(answerDelaySteps: 5);
        world.Hydrology.Fill(Pond, 1000);
        foreach (var id in order)
        {
            world.Settler(id, water: "40");
        }

        world.Step(At(12));
        world.Step(At(12, 1));
        return world;
    }

    private static int At(int hour, int minute = 0) => (hour * 3600) + (minute * 60);

    private static Ratio Number(string text) => Ratio.ParseDecimal(text);

    private static string Text(Ratio value) =>
        ((decimal)value.Numerator / value.Denominator).ToString(
            "0.######", System.Globalization.CultureInfo.InvariantCulture);

    private static T Typed<T>(string name) => ((IContentTable<T>)Content.Tables[name]).Get(0);

    private sealed class World
    {
        private readonly List<int> _order = [];
        private readonly Dictionary<int, Ratio[]> _levels = [];
        private readonly ServiceDecision _decision;
        private readonly NeedService _service;

        public World(string calendarFactor = "1", int answerDelaySteps = 0)
        {
            var scale = new FlowScale(Number(calendarFactor));
            Hydrology = new Hydrology(answerDelaySteps);
            Extraction = new WaterExtraction(Needs, new WaterPorts(Hydrology, Homes, Other));
            _service = new NeedService(Needs, scale, Extraction, new Ratio(1, StepSeconds));
            var burning = new FuelBurning(Needs, scale, Other);
            Selection = new SourceSelection(Needs, new ServiceAmounts(_service, burning, scale), Other, Other);
            var ports = new ServiceDecisionPorts(
                _service, burning, new Arriving(), Selection, new ExhaustedRest(Needs));
            _decision = new ServiceDecision(Needs, Schedule, ports, StepSeconds);
        }

        public Hydrology Hydrology { get; }

        public Homes Homes { get; } = new();

        public Others Other { get; } = new();

        public WaterExtraction Extraction { get; }

        public SourceSelection Selection { get; }

        public void Settler(int id, string water)
        {
            _order.Add(id);
            _levels[id] = [Number(water), Number("100"), Number("100"), Number("100"), Number("100")];
        }

        public void SetWater(int id, string water) => _levels[id][Water] = Number(water);

        public Ratio WaterOf(int id) => _levels[id][Water];

        // Phase 1 applies what was asked the step before and brings the answers; then every settler decides.
        public void Step(int second)
        {
            foreach (var served in Hydrology.Advance())
            {
                var litres = Extraction.Receive(served, Selection);
                var id = (int)served.Settler.Value;
                if (_order.Contains(id))
                {
                    _levels[id][Water] = _service.Served(Water, _levels[id][Water], litres);
                }
            }

            foreach (var id in _order)
            {
                _decision.Run(new SettlerId(id), second, new SettlerDay(Colony, HasPost: false), _levels[id]);
            }

            Selection.SendReservations();
            Extraction.SendWithdrawals(Selection);
        }

        // Goes to the water, drinks on arrival, gets the answer in the step after and finishes the service.
        public void Drink(int second)
        {
            for (var step = 0; step <= ServiceSteps; step++)
            {
                Step(second + (step * StepSeconds));
            }
        }

        public void Die(int id)
        {
            _order.Remove(id);
            _decision.SettlerDied(new SettlerId(id));
            Selection.SettlerDied(new SettlerId(id));
            Extraction.SettlerDied(new SettlerId(id));
        }

        public ulong Hash() => new StateHasher([Extraction]).Compute().Total;
    }

    // Applies the withdrawals at the start of the next step with the shares of ADR-0020 D7 and answers some
    // steps later.
    private sealed class Hydrology(int answerDelaySteps) : IWaterSource
    {
        private readonly SortedDictionary<long, long> _cells = [];
        private readonly List<WaterWithdrawal> _asked = [];
        private readonly List<(int StepsLeft, WaterServed Served)> _answers = [];

        public List<WaterWithdrawal> Withdrawals { get; } = [];

        public List<(long Cell, long Units)> Deposits { get; } = [];

        public IEnumerable<long> Cells => _cells.Keys;

        public void Fill(long cell, long units) => _cells[cell] = units;

        public void Withdraw(in WaterWithdrawal withdrawal)
        {
            Withdrawals.Add(withdrawal);
            _asked.Add(withdrawal);
        }

        public void Deposit(long cell, long units) => Deposits.Add((cell, units));

        public List<WaterServed> Advance()
        {
            Apply();
            var due = _answers.Where(answer => answer.StepsLeft == 0).Select(answer => answer.Served).ToList();
            _answers.RemoveAll(answer => answer.StepsLeft == 0);
            for (var i = 0; i < _answers.Count; i++)
            {
                _answers[i] = (_answers[i].StepsLeft - 1, _answers[i].Served);
            }

            return due;
        }

        private void Apply()
        {
            foreach (var cell in _asked.GroupBy(asked => asked.Cell).OrderBy(group => group.Key))
            {
                var entries = cell.OrderBy(entry => entry.Settler.Value).ToList();
                var wanted = entries.Sum(entry => entry.Units);
                var served = Math.Min(wanted, _cells[cell.Key]);
                _cells[cell.Key] -= served;
                var shares = entries.Select(entry => wanted == 0 ? 0 : entry.Units * served / wanted).ToArray();
                for (var left = served - shares.Sum(); left > 0; left--)
                {
                    shares[left - 1]++;
                }

                _answers.AddRange(entries.Select(
                    (entry, i) => (answerDelaySteps, new WaterServed(entry.Settler, shares[i]))));
            }

            _asked.Clear();
        }
    }

    private sealed class Homes : IHomeCellSource
    {
        private readonly Dictionary<int, long> _moved = [];

        public void Move(int settler, long cell) => _moved[settler] = cell;

        public long HomeCellOf(SettlerId settler) => _moved.GetValueOrDefault((int)settler.Value, Home);
    }

    // Everyone gets there at once.
    private sealed class Arriving : ISettlerMovement
    {
        public void HeadTo(SettlerId settler, Destination destination)
        {
        }

        public bool HasArrived(SettlerId settler, Destination destination) => true;
    }

    // The pond is the only place; the rest of what is taken from the world is only noted.
    private sealed class Others : INeedSources, INeedReservations, IServiceSupply, IFuelBurnSupply
    {
        private static readonly SupplyPoint[] Water = [new(Pond, Water: WaterState.Wet)];

        public List<NeedConsumption> Taken { get; } = [];

        public ReadOnlySpan<SupplyPoint> CandidatesFor(SettlerId settler, int needId) => Water;

        public bool TryGetCost(in CostOrigin origin, int needId, long sourceId, out long costMs)
        {
            costMs = 100;
            return true;
        }

        public ReadOnlySpan<long> MealPlacesOf(SettlerId settler) => default;

        public bool TryGetCostFromPost(SettlerId settler, long building, out long costMs)
        {
            costMs = 0;
            return false;
        }

        public void Reserve(in StockReservation reservation)
        {
        }

        public void Release(SettlerId settler)
        {
        }

        public bool TryGetReserved(SettlerId settler, int needId, out StockReservation reservation)
        {
            reservation = default;
            return false;
        }

        public void Consume(in NeedConsumption consumption) => Taken.Add(consumption);

        public void Burn(in FuelBurn burn)
        {
        }
    }
}
