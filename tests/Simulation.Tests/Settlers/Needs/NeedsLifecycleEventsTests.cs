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
/// Birth, death and the hours a service takes from work (story necesidades-014: CA-41, CA-42, CA-43 and CA-46).
/// The values are those of data/; buildings, stocks, sources and transport are doubles.
/// </summary>
public sealed class NeedsLifecycleEventsTests
{
    private const int Water = 0;
    private const int Food = 1;
    private const int StepSeconds = 60;
    private const int NoDwelling = 0;

    private static readonly ContentSet Content = DataFolderTests.LoadBaseGame();
    private static readonly NeedsDefinition Needs = Typed<NeedsDefinition>(NeedsDefinitionValidator.NeedsName);
    private static readonly ScheduleDefinition Schedule =
        Typed<ScheduleDefinition>(NeedsDefinitionValidator.ScheduleName);

    private static readonly SettlerId Mother = new(1);
    private static readonly SettlerId Father = new(2);
    private static readonly SettlerId Child = new(9);

    [Fact]
    public void ChildBorn_ANewborn_HasEveryNeedAtTheInitialLevel()
    {
        var world = new World((1, 4));

        world.Events.ChildBorn(Child, Mother, Father);

        Assert.Equal(Number("100"), Needs.InitialLevel);
        Assert.Equal(Enumerable.Repeat(Needs.InitialLevel, Needs.Needs.Count), world.Levels.LevelsOf(Child).ToArray());
    }

    [Fact]
    public void ChildBorn_TheParentsDwellingHasAFreePlace_TakesItBeforeAnyoneElseWithoutOne()
    {
        var world = new World((1, 2), (2, 1));
        world.Shelter.Run([Mother, Father, new SettlerId(3)]);
        world.Housing.Set((1, 3), (2, 1));

        world.Events.ChildBorn(Child, Mother, Father);
        world.Shelter.Run([Mother, Father, new SettlerId(3), new SettlerId(4), Child]);

        Assert.Equal(1, world.Shelter.DwellingOf(Child));
        Assert.Equal(NoDwelling, world.Shelter.DwellingOf(new SettlerId(4)));
    }

    // Mother in dwelling 1 and father in dwelling 2.
    [Theory]
    [InlineData(3, 3, 1)]
    [InlineData(1, 2, 2)]
    [InlineData(1, 1, NoDwelling)]
    public void ChildBorn_ParentsInTwoDwellings_TakesTheMothersThenTheFathers(
        int placesOfFirst, int placesOfSecond, int expected)
    {
        var world = new World((1, 1), (2, 1));
        world.Shelter.Run([Mother, Father]);
        world.Housing.Set((1, placesOfFirst), (2, placesOfSecond), (3, 4));

        world.Events.ChildBorn(Child, Mother, Father);

        Assert.Equal(expected, world.Shelter.DwellingOf(Child));
    }

    [Fact]
    public void ChildBorn_TheParentsDwellingIsGone_HasNoPlace()
    {
        var world = new World((1, 4));
        world.Shelter.Run([Mother, Father]);
        world.Housing.Set((2, 4));

        world.Events.ChildBorn(Child, Mother, Father);

        Assert.False(world.Shelter.HasPlace(Child));
    }

    [Fact]
    public void ChildBorn_ParentsWithoutAPlace_HasNoPlace()
    {
        var world = new World();
        world.Shelter.Run([Mother, Father]);

        world.Events.ChildBorn(Child, Mother, Father);

        Assert.False(world.Shelter.HasPlace(Child));
    }

    [Fact]
    public void SettlerDied_ASettlerWithAReservation_ReleasesItAndLeavesTheStockAsItWas()
    {
        var world = new World((1, 4));
        world.Add(Mother);
        world.Shelter.Run([Mother]);
        world.Sources.Claim(new SourceClaim(Mother, Food, Number("20"), Fresh: true));
        world.Sources.SendReservations();
        Assert.True(world.Stock.TryGetReserved(Mother, Food, out _));

        world.Events.SettlerDied(Mother);

        Assert.False(world.Stock.TryGetReserved(Mother, Food, out _));
        Assert.Equal(StockDouble.InitialStock, world.Stock.Quantity);
        Assert.Null(world.Sources.PlaceOf(Mother));
    }

    [Fact]
    public void SettlerDied_ASettler_KeepsItsLevelsAsTheyWereAndFreesItsPlace()
    {
        var world = new World((1, 1));
        world.Add(Mother);
        world.Add(Father);
        world.Levels.LevelsOf(Mother)[Water] = Number("12.5");
        var levels = world.Levels.LevelsOf(Mother).ToArray();
        world.Shelter.Run([Mother, Father]);

        world.Events.SettlerDied(Mother);

        Assert.Equal(levels, world.Levels.LevelsOf(Mother).ToArray());
        Assert.False(world.Shelter.HasPlace(Mother));

        world.Shelter.Run([Father]);
        Assert.Equal(1, world.Shelter.DwellingOf(Father));
    }

    [Fact]
    public void SettlerDied_ASettlerWithAnActivityAndExhausted_IsForgottenByEveryListener()
    {
        var world = new World();
        var empty = Hash(world.Decision, world.Rest);
        world.Add(Mother);
        world.Levels.LevelsOf(Mother)[RestNeed] = Number("0");
        world.Decide(Mother, At(8));
        Assert.NotEqual(empty, Hash(world.Decision, world.Rest));

        world.Events.SettlerDied(Mother);

        Assert.Equal(empty, Hash(world.Decision, world.Rest));
    }

    [Fact]
    public void TheEventsOfAStep_InAnyOrder_LeaveTheSameState()
    {
        var first = Colony();
        var second = Colony();

        first.Events.SettlerDied(Mother);
        first.Events.SettlerDied(new SettlerId(3));
        first.Events.ChildBorn(Child, new SettlerId(5), new SettlerId(6));
        first.Events.ChildBorn(new SettlerId(10), new SettlerId(7), new SettlerId(8));

        second.Events.SettlerDied(new SettlerId(3));
        second.Events.SettlerDied(Mother);
        second.Events.ChildBorn(new SettlerId(10), new SettlerId(7), new SettlerId(8));
        second.Events.ChildBorn(Child, new SettlerId(5), new SettlerId(6));

        Assert.Equal(first.HashAll(), second.HashAll());
        Assert.NotEqual(Colony().HashAll(), first.HashAll());
    }

    [Fact]
    public void WriteState_ADifferentLevel_ChangesTheHash()
    {
        var one = new NeedLevels(Needs);
        var other = new NeedLevels(Needs);
        one.Add(Mother);
        other.Add(Mother);

        other.LevelsOf(Mother)[Water] = Number("99.5");

        Assert.NotEqual(Hash(one), Hash(other));
    }

    // CA-43: 24 steps of 60 s are the 0.4 h; 18 of them walking and 6 drinking. The hours of work are the steps
    // whose activity is work, which is what the work system reads.
    [Fact]
    public void Run_AWorkerThatStopsToDrink_DoesNotWorkMeanwhileAndGoesBackToItsPost()
    {
        var world = new World();
        world.Add(Mother);
        world.Levels.LevelsOf(Mother)[Water] = Number("20");
        world.Movement.StepsToArrive = 18;
        var activities = new List<SettlerActivity>();

        for (var step = 0; step < 60; step++)
        {
            var activity = world.Decide(Mother, At(8) + (step * StepSeconds));
            if (activity.ServiceStepsLeft > 0)
            {
                world.Levels.LevelsOf(Mother)[Water] = Number("100");
            }

            activities.Add(activity);
        }

        Assert.All(activities.Take(24), activity => Assert.Equal(ActivityKind.Service, activity.Kind));
        Assert.All(activities.Skip(24), activity => Assert.Equal(Destination.Post, activity.Destination));
        Assert.Equal(36, activities.Count(activity => activity.Kind == ActivityKind.Work));
    }

    // CA-46.
    [Fact]
    public void Run_ASettlerStartingAtEight_FollowsTheMorningWorkWithEveryNeedFull()
    {
        var world = new World();
        world.Add(Mother);

        var activity = world.Decide(Mother, At(8));

        Assert.Equal("work_morning", DaySchedule.FromDefinition(Schedule).SlotAt(At(8)).TextId);
        Assert.Equal(new SettlerActivity(ActivityKind.Work, Destination.Post, 0), activity);
        Assert.All(world.Levels.LevelsOf(Mother).ToArray(), level => Assert.Equal(Number("100"), level));
    }

    private static int RestNeed { get; } = Needs.Needs.First(need => need.Source.Kind == NeedSourceKind.Activity).Id;

    private static T Typed<T>(string name) => ((IContentTable<T>)Content.Tables[name]).Get(0);

    private static Ratio Number(string text) => Ratio.ParseDecimal(text);

    private static int At(int hour, int minute = 0) => (hour * 3600) + (minute * 60);

    private static ulong Hash(params IHashableState[] states) => new StateHasher(states).Compute().Total;

    // Eight settlers in dwellings of two with one place to spare in 3 and 4; the first four hold reservations.
    private static World Colony()
    {
        var world = new World((1, 2), (2, 2), (3, 2), (4, 2));
        var settlers = Enumerable.Range(1, 8).Select(id => new SettlerId(id)).ToArray();
        foreach (var settler in settlers)
        {
            world.Add(settler);
        }

        world.Shelter.Run(settlers);
        world.Housing.Set((1, 2), (2, 2), (3, 3), (4, 3));
        foreach (var settler in settlers.Take(4))
        {
            world.Sources.Claim(new SourceClaim(settler, Food, Number("20"), Fresh: true));
        }

        world.Sources.SendReservations();
        return world;
    }

    // The whole of this system around its levels, wired as the loop is to wire it.
    private sealed class World
    {
        private readonly DaySchedule _schedule = DaySchedule.FromDefinition(Schedule);

        public World(params (int Id, int Places)[] dwellings)
        {
            Housing.Set(dwellings);
            var scale = new FlowScale(Number("1"));
            var supply = new NoSupply();
            var service = new NeedService(Needs, scale, supply, new Ratio(StepSeconds, 3600));
            var fuel = new FuelBurning(Needs, scale, supply);
            Levels = new NeedLevels(Needs);
            Shelter = new ShelterAssignment(Housing);
            Sources = new SourceSelection(
                Needs, new ServiceAmounts(service, fuel, scale), new SourcesDouble(), Stock);
            Rest = new ExhaustedRest(Needs);
            Decision = new ServiceDecision(
                Needs, Schedule, new ServiceDecisionPorts(service, fuel, Movement, Sources, Rest), StepSeconds);
            Events = new NeedsLifecycleEvents(Levels, Shelter, [Decision, Sources, Rest]);
        }

        public HousingDouble Housing { get; } = new();

        public StockDouble Stock { get; } = new();

        public MovementDouble Movement { get; } = new();

        public NeedLevels Levels { get; }

        public ShelterAssignment Shelter { get; }

        public SourceSelection Sources { get; }

        public ExhaustedRest Rest { get; }

        public ServiceDecision Decision { get; }

        public NeedsLifecycleEvents Events { get; }

        public void Add(SettlerId settler) => Levels.Add(settler);

        public SettlerActivity Decide(SettlerId settler, int secondOfDay)
        {
            Movement.Step();
            return Decision.Run(
                settler, secondOfDay, new SettlerDay(_schedule, HasPost: true), Levels.LevelsOf(settler));
        }

        public ulong HashAll() => Hash(Levels, Shelter, Sources, Decision, Rest);
    }

    private sealed class HousingDouble : IHousingPlaces
    {
        private Dwelling[] _dwellings = [];

        public ReadOnlySpan<Dwelling> Dwellings => _dwellings;

        public void Set(params (int Id, int Places)[] dwellings) =>
            _dwellings = [.. dwellings.Select(dwelling => new Dwelling(dwelling.Id, dwelling.Places))];
    }

    // Arrives once the given number of steps has gone by since it was sent.
    private sealed class MovementDouble : ISettlerMovement
    {
        private int _walked;

        public int StepsToArrive { get; set; }

        public void Step() => _walked++;

        public void HeadTo(SettlerId settler, Destination destination) => _walked = 0;

        public bool HasArrived(SettlerId settler, Destination destination) => _walked >= StepsToArrive;
    }

    private sealed class SourcesDouble : INeedSources
    {
        private readonly SupplyPoint[] _food = [new(1, Free: new Ratio(100, 1))];
        private readonly SupplyPoint[] _water = [new(2, Water: WaterState.Wet)];

        public ReadOnlySpan<SupplyPoint> CandidatesFor(SettlerId settler, int needId) =>
            needId == Water ? _water : _food;

        public bool TryGetCost(in CostOrigin origin, int needId, long sourceId, out long costMs)
        {
            costMs = 1;
            return true;
        }

        public ReadOnlySpan<long> MealPlacesOf(SettlerId settler) => [];

        public bool TryGetCostFromPost(SettlerId settler, long building, out long costMs)
        {
            costMs = 0;
            return false;
        }
    }

    // Releasing a reservation gives nothing back to the stock and takes nothing from it.
    private sealed class StockDouble : INeedReservations
    {
        public static readonly Ratio InitialStock = new(100, 1);

        private readonly List<StockReservation> _held = [];

        public Ratio Quantity { get; } = InitialStock;

        public void Reserve(in StockReservation reservation) => _held.Add(reservation);

        public void Release(SettlerId settler) => _held.RemoveAll(held => held.Settler == settler);

        public bool TryGetReserved(SettlerId settler, int needId, out StockReservation reservation)
        {
            reservation = _held.Find(held => held.Settler == settler && held.NeedId == needId);
            return reservation.Settler == settler;
        }
    }

    private sealed class NoSupply : IServiceSupply, IFuelBurnSupply
    {
        public void Consume(in NeedConsumption consumption)
        {
        }

        public void Burn(in FuelBurn burn)
        {
        }
    }
}
