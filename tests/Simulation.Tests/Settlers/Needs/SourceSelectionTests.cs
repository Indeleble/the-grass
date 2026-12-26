using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Settlers.Needs;
using TheGrass.Simulation.Tests.Content;
using TheGrass.Simulation.Tests.Support;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Needs;

/// <summary>
/// Choice of source, reservations and shares (story necesidades-009: CA-22, CA-23, CA-55, CA-69, CA-70, CA-71,
/// CA-80 and CA-82). Needs and schedule are those of data/; stocks, water, paths and transport are doubles.
/// </summary>
public sealed class SourceSelectionTests
{
    private const int Water = 0;
    private const int Food = 1;
    private const int Warmth = 3;
    private const int StepSeconds = 60;
    private const int FoodSteps = 18;

    private static readonly ContentSet Content = DataFolderTests.LoadBaseGame();
    private static readonly NeedsDefinition Needs = Typed<NeedsDefinition>(NeedsDefinitionValidator.NeedsName);
    private static readonly ScheduleDefinition Schedule =
        Typed<ScheduleDefinition>(NeedsDefinitionValidator.ScheduleName);

    private static readonly DaySchedule Colony = DaySchedule.FromDefinition(Schedule);

    // CA-22: the lowest level reserves first and the other takes what is left.
    [Fact]
    public void Reservations_ScarceFood_GoToTheLowestLevelFirstAndTheRestIsPartial()
    {
        var world = new World();
        world.Stock.AddStorage(1, Food, "1.5");
        world.Settler(3, food: "50");
        world.Settler(7, food: "20");

        world.Step(At(12));
        world.Step(At(12, 1));

        Assert.Equal(Number("1"), world.Stock.Reserved(7));
        Assert.Equal(Number("0.5"), world.Stock.Reserved(3));
        Assert.Equal(Number("0"), world.Stock.Free(1));

        world.Arrive(3, Food);
        world.Arrive(7, Food);
        world.Step(At(12, 2));

        Assert.Equal(Number("52"), world.Service.Served(Food, Number("20"), world.Stock.ConsumedBy(7)));
        Assert.Equal(Number("66"), world.Service.Served(Food, Number("50"), world.Stock.ConsumedBy(3)));
    }

    // CA-22: same level, the lowest id takes it and the other waits.
    [Fact]
    public void Reservations_ATieOfLevels_GoesToTheLowestIdAndTheOtherSendsNothingWhileItWaits()
    {
        var world = new World();
        world.Stock.AddStorage(1, Food, "1");
        world.Settler(7, food: "40");
        world.Settler(3, food: "40");

        world.Step(At(12));
        world.Step(At(12, 1));
        var sent = world.Stock.Log.Count;
        world.Steps(At(12, 2), 10);

        Assert.Equal(Number("1"), world.Stock.Reserved(3));
        Assert.Equal(Number("0"), world.Stock.Reserved(7));
        Assert.Equal(["reserve 3 1"], world.Stock.Log.Take(sent));
        Assert.Equal(sent, world.Stock.Log.Count);
        Assert.Equal(Destination.Home, world.ActivityOf(7).Destination);
    }

    // CA-23.
    [Theory]
    [InlineData(500, 500, 1)]
    [InlineData(500, 400, 2)]
    [InlineData(300, 400, 1)]
    public void Claim_TwoStorages_TakesTheCheapestPathAndThenTheLowestId(long first, long second, long chosen)
    {
        var world = new World();
        world.Stock.AddStorage(1, Food, "3", cost: first);
        world.Stock.AddStorage(2, Food, "3", cost: second);
        world.Settler(1, food: "50");

        world.Step(At(12));
        world.Step(At(12, 1));

        Assert.Equal(chosen, world.PlaceOf(1)!.Value.SourceId);
        Assert.Equal(Number("3"), world.Stock.Free(chosen == 1 ? 2 : 1));
    }

    [Fact]
    public void Claim_AStorageWithNoPath_IsNeverReserved()
    {
        var world = new World();
        world.Stock.AddStorage(1, Food, "3", cost: null);
        world.Settler(1, food: "50");

        world.Steps(At(12), 3);

        Assert.Empty(world.Stock.Log);
        Assert.Equal(Destination.Home, world.ActivityOf(1).Destination);
    }

    // CA-55: dry cells are discarded; of the visible ones the cheapest wins.
    [Theory]
    [InlineData(100, 200, 1)]
    [InlineData(200, 100, 2)]
    public void Claim_Water_DiscardsTheDryCellAndTakesTheCheapestVisibleOne(long flooded, long wet, long chosen)
    {
        var world = new World();
        world.Stock.AddWater(1, WaterState.Flooded, flooded);
        world.Stock.AddWater(2, WaterState.Wet, wet);
        world.Stock.AddWater(3, WaterState.Dry, 10);
        world.Settler(1, water: "50");

        world.Step(At(12));

        Assert.Equal(chosen, world.PlaceOf(1)!.Value.SourceId);
        Assert.Empty(world.Stock.Log);
    }

    [Fact]
    public void Claim_TheWaterDriesOnTheWay_ChoosesAnotherAndSendsTheSettlerAgain()
    {
        var world = new World();
        world.Stock.AddWater(1, WaterState.Wet, 100);
        world.Stock.AddWater(2, WaterState.Wet, 200);
        world.Settler(1, water: "50");
        world.Step(At(12));

        world.Stock.AddWater(1, WaterState.Dry, 100);
        world.Step(At(12, 1));

        Assert.Equal(2, world.PlaceOf(1)!.Value.SourceId);
        Assert.Equal([Destination.Source(Water), Destination.Source(Water)], world.Movement.HeadingsOf(1));
    }

    // Deferred balance (rule 13, TD-291): what was drunk is known some water steps later.
    [Fact]
    public void Claim_WaterNotYetAnswered_IsNotAskedForAgain()
    {
        var world = new World();
        world.Stock.AddWater(1, WaterState.Wet, 100);
        world.Settler(1, water: "40");

        Drink(world, At(12));
        world.Steps(At(12, 2), 20);
        var drunkWhileWaiting = world.Stock.Drunk;
        var waiting = world.ActivityOf(1).Destination;
        world.WaterAnswered(1);
        Drink(world, At(12, 22));

        Assert.Equal(1, drunkWhileWaiting);
        Assert.Equal(Destination.Home, waiting);
        Assert.Equal(2, world.Stock.Drunk);
    }

    // Story necesidades-013: for the alerts, a drink not yet answered is not a lack of water.
    [Fact]
    public void LacksSource_WaterNotYetAnswered_IsNotALackOfWater()
    {
        var world = new World();
        world.Stock.AddWater(1, WaterState.Wet, 100);
        world.Settler(1, water: "40");

        Drink(world, At(12));

        Assert.False(world.LacksSource(1, Water));
    }

    [Theory]
    [InlineData("0", true)]
    [InlineData("5", false)]
    public void LacksSource_AStorage_DependsOnItsFreeStock(string free, bool lacks)
    {
        var world = new World();
        world.Stock.AddStorage(1, Food, free);

        Assert.Equal(lacks, world.LacksSource(1, Food));
    }

    [Fact]
    public void WriteState_AnAnswerOfWaterStillPending_IsPartOfTheHash()
    {
        var waiting = new World();
        var answered = new World();
        foreach (var world in new[] { waiting, answered })
        {
            world.Stock.AddWater(1, WaterState.Wet, 100);
            world.Settler(1, water: "40");
            Drink(world, At(12));
        }

        answered.WaterAnswered(1);

        Assert.NotEqual(waiting.Hash(), answered.Hash());
    }

    // CA-69.
    [Fact]
    public void Reservations_AreAppliedInTheStepAfterTheDecision()
    {
        var world = new World();
        world.Stock.AddStorage(1, Food, "3");
        world.Settler(1, food: "30");

        world.Step(At(12));
        var atTheDecision = world.Stock.Free(1);
        world.Step(At(12, 1));

        Assert.Equal(Number("3"), atTheDecision);
        Assert.Equal(Number("2"), world.Stock.Free(1));
    }

    // CA-70.
    [Fact]
    public void SettlerDied_WithAReservationOnTheWay_ReleasesItWithoutConsuming()
    {
        var world = new World();
        world.Stock.AddStorage(1, Food, "3");
        world.Settler(1, food: "30");
        world.Steps(At(12), 2);

        world.Die(1);
        world.Step(At(12, 2));

        Assert.Equal(Number("3"), world.Stock.Free(1));
        Assert.Equal(Number("0"), world.Stock.ConsumedBy(1));
    }

    // CA-70.
    [Fact]
    public void Abandon_RestExhaustedBeforeArriving_ReleasesTheReservation()
    {
        var world = new World();
        world.Stock.AddStorage(1, Food, "3");
        world.Settler(1, food: "30");
        world.Steps(At(12), 2);

        world.Settler(1, food: "30", rest: "0");
        world.Steps(At(12, 2), 2);

        Assert.Equal(Number("3"), world.Stock.Free(1));
        Assert.Equal(Number("0"), world.Stock.ConsumedBy(1));
        Assert.Null(world.PlaceOf(1));
    }

    // CA-71.
    [Fact]
    public void Claim_NoStockForAHundredSteps_SendsNothingAndReactsInTheStepItComes()
    {
        var world = new World();
        world.Stock.AddStorage(1, Food, "0");
        world.Settler(1, food: "30");

        // Urgent food interrupts work, so the settler would go as soon as there were any.
        world.Steps(At(8), 100);
        var sentWhileEmpty = world.Stock.Log.Count;
        var headings = world.Movement.HeadingsOf(1);
        world.Stock.SetFree(1, "1");
        world.Step(At(9, 40));
        var freeAtTheDecision = world.Stock.Free(1);
        world.Step(At(9, 41));

        Assert.Equal(0, sentWhileEmpty);
        Assert.Equal([Destination.Home], headings);
        Assert.Equal(Number("1"), freeAtTheDecision);
        Assert.Equal(Number("0"), world.Stock.Free(1));
    }

    // Rule 12: a request that loses the race is chosen again in the next step.
    [Fact]
    public void Claim_ARejectedReservation_ChoosesAnotherSourceAndSendsTheSettlerAgain()
    {
        var world = new World();
        world.Stock.AddStorage(1, Food, "3", cost: 100);
        world.Stock.AddStorage(2, Food, "3", cost: 200);
        world.Settler(1, food: "30");
        world.Step(At(12));

        world.Stock.SetFree(1, "0");
        world.Step(At(12, 1));
        world.Step(At(12, 2));

        Assert.Equal(2, world.PlaceOf(1)!.Value.SourceId);
        Assert.Equal(Number("2"), world.Stock.Free(2));
        Assert.Equal([Destination.Source(Food), Destination.Source(Food)], world.Movement.HeadingsOf(1));
    }

    // CA-80: a storage with a limit of 0 or being retired is a source like any other while it has stock.
    [Fact]
    public void Claim_Firewood_BurnsFromEveryStorageWithStockAndNothingOnceTheyAreEmpty()
    {
        var world = new World();
        world.Stock.AddStorage(1, Warmth, "0.005");
        world.Stock.AddStorage(2, Warmth, "0.005");
        world.Settler(1, warmth: "10");

        for (var step = 0; step < 100; step++)
        {
            world.Step(At(20, step));
            world.ArriveWhereItGoes(1);
        }

        Assert.Equal(Number("0.01"), world.Stock.ConsumedBy(1));
        Assert.Equal((Number("0"), Number("0")), (world.Stock.Free(1), world.Stock.Free(2)));
        Assert.Equal(["reserve 1 0.005", "reserve 1 0.005"], world.Stock.Log);
    }

    // Rule 15: what the slot ends without burning is not burnt, so it must not stay reserved.
    [Fact]
    public void Claim_TheNightFireIsNoLongerOwedOnArrival_ReleasesTheFirewood()
    {
        var world = new World();
        world.Stock.AddStorage(1, Warmth, "1");
        world.Settler(1);
        world.Owe(1, "33.6");
        world.Steps(At(21, 58), 2);

        world.Owe(1, "0");
        world.ArriveWhereItGoes(1);
        world.Steps(At(22), 2);

        Assert.Equal(Number("1"), world.Stock.Free(1));
        Assert.Equal(Number("0"), world.Stock.ConsumedBy(1));
    }

    // CA-82.
    [Fact]
    public void Claim_TheMealOfTheWorkday_IsEatenByThePostWithTheFoodNearestToThatBuilding()
    {
        var world = new World();
        world.Stock.AddStorage(1, Food, "5", cost: 10);
        world.Stock.AddStorage(2, Food, "5", cost: 500);
        world.Stock.AddMealPlace(100, costFromPost: 50);
        world.Stock.AddMealPlace(101, costFromPost: 20);
        world.Stock.CostFromBuilding(101, 1, 90);
        world.Stock.CostFromBuilding(101, 2, 30);
        world.Settler(1, food: "30", hasPost: true);

        world.Step(At(12));
        var place = world.PlaceOf(1);
        world.Step(At(12, 1));
        world.Arrive(1, Food);
        world.Step(At(12, 2));
        world.Settler(1, food: "100", hasPost: true);
        world.Steps(At(12, 3), FoodSteps);
        world.Steps(At(13, 30), 1);

        Assert.Equal(new PlacedSource(Food, 2, 101), place);
        Assert.Equal(Number("1"), world.Stock.ConsumedBy(1));
        Assert.Equal(Destination.Post, world.ActivityOf(1).Destination);
    }

    // CA-82 and rule 12: no exception without a post, outside the middle of the workday or without a building.
    [Theory]
    [InlineData(12, false, true)]
    [InlineData(19, true, true)]
    [InlineData(6, true, true)]
    [InlineData(12, true, false)]
    public void Claim_OutsideTheMealOfTheWorkday_TakesTheFoodNearestToTheSettler(int hour, bool hasPost, bool place)
    {
        var world = new World();
        world.Stock.AddStorage(1, Food, "5", cost: 10);
        world.Stock.AddStorage(2, Food, "5", cost: 500);
        if (place)
        {
            world.Stock.AddMealPlace(101, costFromPost: 20);
            world.Stock.CostFromBuilding(101, 2, 30);
            world.Stock.CostFromBuilding(101, 1, 90);
        }

        world.Settler(1, food: "30", hasPost: hasPost);

        world.Step(At(hour));

        Assert.Equal(new PlacedSource(Food, 1, null), world.PlaceOf(1));
    }

    [Fact]
    public void Reservations_InAnyOrderOfSettlers_AreSentByLevelAndThenById()
    {
        var forwards = LogOfFiveSettlers([1, 2, 3, 4, 5]);
        var backwards = LogOfFiveSettlers([5, 4, 3, 2, 1]);

        Assert.Equal(["reserve 3 1", "reserve 5 1", "reserve 1 1", "reserve 2 1", "reserve 4 0.5"], forwards.Log);
        Assert.Equal(forwards.Log, backwards.Log);
        Assert.Equal(forwards.Hash, backwards.Hash);
    }

    [Fact]
    public void WriteState_ADifferentChoice_ChangesTheHashAndADeathForgetsIt()
    {
        var world = new World();
        world.Stock.AddStorage(1, Food, "3");
        var empty = world.Hash();
        world.Settler(1, food: "30");

        world.Step(At(12));
        var chosen = world.Hash();
        world.Die(1);

        Assert.NotEqual(empty, chosen);
        Assert.Equal(empty, world.Hash());
    }

    // Choosing costs what the index gives, and a settler on its way costs nothing (500 settlers).
    [Fact]
    public void Claim_FiveHundredSettlers_AsksCostsOnlyWhileChoosingAndThenDoesNotAllocate()
    {
        const int Settlers = 500;
        const int Storages = 300;
        var world = new World();
        for (var id = 1; id <= Storages; id++)
        {
            world.Stock.AddStorage(id, Food, "1000", cost: 1000 + id);
        }

        for (var id = 1; id <= Settlers; id++)
        {
            world.Settler(id, food: "30");
        }

        world.Step(At(12));
        var choosing = world.Stock.CostQueries;
        world.Steps(At(12, 1), 2);
        var after = world.Stock.CostQueries;
        // The same seven seconds of the day over and over, so that no pass walks into another slot of the schedule.
        var allocated = AllocationProbe.SteadyStateBytes(7, pass => world.Step(At(12, 3 + (pass % 7))));

        Assert.Equal(0, allocated);
        Assert.InRange(choosing, Settlers, Settlers * (Storages + 1));
        Assert.Equal(choosing, after);
        Assert.Equal(after, world.Stock.CostQueries);
    }

    private static (List<string> Log, ulong Hash) LogOfFiveSettlers(int[] order)
    {
        string[] food = ["30", "30", "10", "40", "20"];
        var world = new World();
        world.Stock.AddStorage(1, Food, "4.5");
        foreach (var id in order)
        {
            world.Settler(id, food: food[id - 1]);
        }

        world.Step(At(12));
        return (world.Stock.Log, world.Hash());
    }

    // Goes to the water and drinks on arrival.
    private static void Drink(World world, int second)
    {
        world.Step(second);
        world.Arrive(1, Water);
        world.Step(second + StepSeconds);
    }

    private static int At(int hour, int minute = 0) => (hour * 3600) + (minute * 60);

    private static Ratio Number(string text) => Ratio.ParseDecimal(text);

    private static T Typed<T>(string name) => ((IContentTable<T>)Content.Tables[name]).Get(0);

    private sealed class World
    {
        private readonly List<int> _order = [];
        private readonly Dictionary<int, (Ratio[] Levels, bool HasPost)> _settlers = [];
        private readonly Dictionary<int, SettlerActivity> _activities = [];
        private readonly Dictionary<int, NightWarmth> _nights = [];
        private readonly SourceSelection _selection;
        private readonly ServiceDecision _decision;

        public World()
        {
            var scale = new FlowScale(Number("1"));
            Service = new NeedService(Needs, scale, Stock, new Ratio(1, 60));
            var burning = new FuelBurning(Needs, scale, Stock);
            _selection = new SourceSelection(Needs, new ServiceAmounts(Service, burning, scale), Stock, Stock);
            var ports = new ServiceDecisionPorts(Service, burning, Movement, _selection, new ExhaustedRest(Needs));
            _decision = new ServiceDecision(Needs, Schedule, ports, StepSeconds);
        }

        public Warehouses Stock { get; } = new();

        public Walking Movement { get; } = new();

        public NeedService Service { get; }

        public void Settler(
            int id, string water = "100", string food = "100", string rest = "100", string warmth = "100",
            bool hasPost = false)
        {
            if (!_settlers.ContainsKey(id))
            {
                _order.Add(id);
            }

            _settlers[id] = ([Number(water), Number(food), Number(rest), Number(warmth), Number("100")], hasPost);
        }

        public void Owe(int id, string pending) =>
            _nights[id] = new NightWarmth(new NightFire(Needs, Warmth, Colony, new Mild()), Number(pending));

        // Phase 1 applies what was asked the step before; then every settler decides.
        public void Step(int second)
        {
            Stock.Apply();
            foreach (var id in _order)
            {
                var (levels, hasPost) = _settlers[id];
                var day = new SettlerDay(Colony, hasPost, Night: _nights.TryGetValue(id, out var night) ? night : null);
                _activities[id] = _decision.Run(new SettlerId(id), second, day, levels);
            }

            _selection.SendReservations();
        }

        public void Steps(int second, int steps)
        {
            for (var step = 0; step < steps; step++)
            {
                Step(second + (step * StepSeconds));
            }
        }

        public void Die(int id)
        {
            _order.Remove(id);
            _decision.SettlerDied(new SettlerId(id));
            _selection.SettlerDied(new SettlerId(id));
        }

        public void Arrive(int id, int need) => Movement.Arrive(new SettlerId(id), Destination.Source(need));

        public void ArriveWhereItGoes(int id) => Movement.Arrive(new SettlerId(id), _activities[id].Destination);

        public SettlerActivity ActivityOf(int id) => _activities[id];

        public void WaterAnswered(int id) => _selection.WaterAnswered(new SettlerId(id));

        public bool LacksSource(int id, int need) => _selection.LacksSource(new SettlerId(id), need);

        public PlacedSource? PlaceOf(int id) => _selection.PlaceOf(new SettlerId(id));

        public ulong Hash() => new StateHasher([_selection]).Compute().Total;
    }

    private sealed class Mild : IHomeColdSource
    {
        public Ratio HomeMinimumCelsiusOf(SettlerId settler) => Number("3");
    }

    private sealed class Walking : ISettlerMovement
    {
        private readonly List<(SettlerId Settler, Destination Destination)> _headings = [];
        private readonly HashSet<(SettlerId, Destination)> _arrived = [];

        public void HeadTo(SettlerId settler, Destination destination) => _headings.Add((settler, destination));

        public bool HasArrived(SettlerId settler, Destination destination) =>
            _arrived.Contains((settler, destination));

        public void Arrive(SettlerId settler, Destination destination) => _arrived.Add((settler, destination));

        public List<Destination> HeadingsOf(int settler) =>
            [.. _headings.Where(heading => heading.Settler.Value == settler).Select(heading => heading.Destination)];
    }

    // The owners of stocks and water: they apply the commands of a step at the start of the next one.
    private sealed class Warehouses : INeedSources, INeedReservations, IServiceSupply, IFuelBurnSupply
    {
        private readonly SortedDictionary<long, (int Need, Ratio Free)> _storages = [];
        private readonly SortedDictionary<long, WaterState> _water = [];
        private readonly Dictionary<(long?, long), long?> _costs = [];
        private readonly List<(long Building, long Cost)> _places = [];
        private readonly Dictionary<int, StockReservation> _reserved = [];
        private readonly Dictionary<int, Ratio> _consumed = [];
        private readonly List<(StockReservation? Reserve, int Settler)> _pending = [];
        private long[] _buildings = [];

        // Kept between calls so that asking for candidates does not allocate.
        private readonly Dictionary<int, SupplyPoint[]> _index = [];

        public List<string> Log { get; } = [];

        public int CostQueries { get; private set; }

        public void AddStorage(long id, int need, string free, long? cost = 100)
        {
            _storages[id] = (need, Number(free));
            _costs[(null, id)] = cost;
            _index.Clear();
        }

        public void AddWater(long cell, WaterState state, long cost)
        {
            _water[cell] = state;
            _costs[(null, cell)] = cost;
            _index.Clear();
        }

        public void SetFree(long id, string free) => Change(id, Number(free));

        public void AddMealPlace(long building, long costFromPost)
        {
            _places.Add((building, costFromPost));
            _buildings = [.. _places.Select(place => place.Building)];
        }

        public void CostFromBuilding(long building, long source, long cost) => _costs[(building, source)] = cost;

        public Ratio Free(long id) => _storages[id].Free;

        public Ratio Reserved(int settler) =>
            _reserved.TryGetValue(settler, out var held) ? held.Amount : Number("0");

        public Ratio ConsumedBy(int settler) => _consumed.GetValueOrDefault(settler);

        public void Apply()
        {
            foreach (var (reserve, settler) in _pending)
            {
                if (reserve is { } wanted)
                {
                    Grant(wanted);
                }
                else if (_reserved.Remove(settler, out var held))
                {
                    Change(held.SourceId, Add(Free(held.SourceId), held.Amount));
                }
            }

            _pending.Clear();
        }

        public ReadOnlySpan<SupplyPoint> CandidatesFor(SettlerId settler, int needId)
        {
            if (!_index.TryGetValue(needId, out var candidates))
            {
                candidates = needId == Water
                    ? [.. _water.Select(cell => new SupplyPoint(cell.Key, Water: cell.Value))]
                    : [.. _storages
                        .Where(storage => storage.Value.Need == needId && storage.Value.Free.Numerator > 0)
                        .Select(storage => new SupplyPoint(storage.Key, Free: storage.Value.Free))];
                _index[needId] = candidates;
            }

            return candidates;
        }

        public bool TryGetCost(in CostOrigin origin, int needId, long sourceId, out long costMs)
        {
            CostQueries++;
            var cost = _costs.GetValueOrDefault((origin.Building, sourceId));
            costMs = cost ?? 0;
            return cost.HasValue;
        }

        public ReadOnlySpan<long> MealPlacesOf(SettlerId settler) => _buildings;

        public bool TryGetCostFromPost(SettlerId settler, long building, out long costMs)
        {
            costMs = _places.Single(place => place.Building == building).Cost;
            return true;
        }

        public void Reserve(in StockReservation reservation)
        {
            Log.Add($"reserve {reservation.Settler.Value} {Text(reservation.Amount)}");
            _pending.Add((reservation, (int)reservation.Settler.Value));
        }

        public void Release(SettlerId settler)
        {
            Log.Add($"release {settler.Value}");
            _pending.Add((null, (int)settler.Value));
        }

        public bool TryGetReserved(SettlerId settler, int needId, out StockReservation reservation) =>
            _reserved.TryGetValue((int)settler.Value, out reservation) && reservation.NeedId == needId;

        public void Consume(in NeedConsumption consumption)
        {
            // The water drunk is not reserved and its answer comes from hydrology.
            if (consumption.NeedId == Water)
            {
                Drunk++;
            }
            else
            {
                Take((int)consumption.Settler.Value);
            }
        }

        public int Drunk { get; private set; }

        public void Burn(in FuelBurn burn) => Take((int)burn.Settler.Value);

        private void Take(int settler)
        {
            if (_reserved.Remove(settler, out var held))
            {
                _consumed[settler] = Add(ConsumedBy(settler), held.Amount);
            }
        }

        private void Grant(StockReservation wanted)
        {
            var free = Free(wanted.SourceId);
            var amount = wanted.Amount < free ? wanted.Amount : free;
            if (amount.Numerator > 0)
            {
                Change(wanted.SourceId, Subtract(free, amount));
                _reserved[(int)wanted.Settler.Value] = wanted with { Amount = amount };
            }
        }

        private void Change(long id, Ratio free)
        {
            _storages[id] = (_storages[id].Need, free);
            _index.Clear();
        }

        private static Ratio Add(Ratio first, Ratio second) => Reduced(
            ((Int128)first.Numerator * second.Denominator) + ((Int128)second.Numerator * first.Denominator),
            (Int128)first.Denominator * second.Denominator);

        private static Ratio Subtract(Ratio first, Ratio second) =>
            Add(first, new Ratio(-second.Numerator, second.Denominator));

        private static Ratio Reduced(Int128 numerator, Int128 denominator)
        {
            var (a, b) = (Int128.Abs(numerator), denominator);
            while (b != 0)
            {
                (a, b) = (b, a % b);
            }

            return new Ratio(checked((long)(numerator / a)), checked((long)(denominator / a)));
        }

        private static string Text(Ratio amount) =>
            ((decimal)amount.Numerator / amount.Denominator).ToString(
                "0.######", System.Globalization.CultureInfo.InvariantCulture);
    }
}
