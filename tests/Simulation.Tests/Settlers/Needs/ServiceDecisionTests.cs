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
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Needs;

/// <summary>
/// Decision of service by slot and urgency (story necesidades-008: CA-19, CA-20, CA-53, CA-54, CA-63, CA-64,
/// CA-66, CA-67, CA-68 and CA-83). The values are those of data/; transport, sources and stocks are doubles.
/// </summary>
public sealed class ServiceDecisionTests
{
    private const int Water = 0;
    private const int Food = 1;
    private const int Rest = 2;
    private const int Warmth = 3;
    private const int StepSeconds = 60;
    private const int WaterSteps = 6;
    private const int FoodSteps = 18;
    private const int WarmthSteps = 15;

    private static readonly SettlerId Settler = new(1);
    private static readonly ContentSet Content = DataFolderTests.LoadBaseGame();
    private static readonly NeedsDefinition Needs = Typed<NeedsDefinition>(NeedsDefinitionValidator.NeedsName);
    private static readonly ScheduleDefinition Schedule =
        Typed<ScheduleDefinition>(NeedsDefinitionValidator.ScheduleName);

    private static readonly DaySchedule Colony = DaySchedule.FromDefinition(Schedule);

    [Theory]
    [InlineData("90", true)]
    [InlineData("90.001", false)]
    public void Run_FoodAtTheServiceThresholdAtNoon_GoesToEatOnlyAtOrBelowIt(string food, bool goes)
    {
        var world = new World();

        var activity = world.Run(At(12), Levels(food: food));

        Assert.Equal(goes ? Destination.Source(Food) : Destination.Home, activity.Destination);
        Assert.Equal(goes ? ActivityKind.Service : ActivityKind.Free, activity.Kind);
    }

    [Fact]
    public void Run_FoodJustAboveTheThreshold_GoesInTheNextStepWhenItHasWorn()
    {
        var world = new World();
        world.Run(At(12), Levels(food: "90.001"));

        var activity = world.Run(At(12, 1), Levels(food: "89.9677"));

        Assert.Equal(Destination.Source(Food), activity.Destination);
    }

    [Fact]
    public void Run_UrgentWaterAtWork_InterruptsTheWorkAndGoesBackToThePost()
    {
        var world = new World();
        world.Run(At(8), Levels(), hasPost: true);

        var interrupted = world.Run(At(8, 1), Levels(water: "30"), hasPost: true);
        world.Arrive(Destination.Source(Water));
        world.Run(At(8, 2), Levels(water: "30"), hasPost: true);
        var back = world.RunSteps(At(8, 3), WaterSteps, Levels(), hasPost: true);

        Assert.Equal((ActivityKind.Service, Destination.Source(Water)), (interrupted.Kind, interrupted.Destination));
        Assert.Equal((ActivityKind.Work, Destination.Post), (back.Kind, back.Destination));
        Assert.Equal(
            [Destination.Post, Destination.Source(Water), Destination.Post], world.Movement.Headings(Settler));
    }

    [Fact]
    public void Run_WaterJustAboveTheUrgentThresholdAtWork_InterruptsOnlyInTheNextStep()
    {
        var world = new World();

        var first = world.Run(At(8), Levels(water: "30.001"), hasPost: true);
        var second = world.Run(At(8, 1), Levels(water: "29.9343"), hasPost: true);

        Assert.Equal(Destination.Post, first.Destination);
        Assert.Equal(Destination.Source(Water), second.Destination);
    }

    [Fact]
    public void Run_UrgentWaterWithNoReachableSource_StaysAtWork()
    {
        var world = new World();
        world.Sources.Unreachable.Add(Water);

        var activity = world.Run(At(8), Levels(water: "20"), hasPost: true);

        Assert.Equal((ActivityKind.Work, Destination.Post), (activity.Kind, activity.Destination));
    }

    [Fact]
    public void Run_TheSourceStopsBeingReachableOnTheWay_TheSettlerGivesUpTheService()
    {
        var world = new World();
        world.Run(At(8), Levels(water: "20"), hasPost: true);
        world.Sources.Unreachable.Add(Water);

        var activity = world.Run(At(8, 1), Levels(water: "20"), hasPost: true);

        Assert.Equal(Destination.Post, activity.Destination);
    }

    [Fact]
    public void Run_AsleepWithUrgentWater_NeitherGetsUpNorDrinks()
    {
        var world = new World();
        world.Run(At(3), Levels(water: "20"));
        world.Arrive(Destination.Home);

        var activity = world.RunSteps(At(3, 1), 10, Levels(water: "20"));

        Assert.Equal((ActivityKind.Sleep, Destination.Home), (activity.Kind, activity.Destination));
        Assert.Equal([Destination.Home], world.Movement.Headings(Settler));
        Assert.Empty(world.Supply.Consumed);
    }

    [Theory]
    [InlineData("100", "25", false)]
    [InlineData("25", "25", true)]
    public void Run_UrgentRestOrWaterDuringWork_OnlyWaterInterrupts(string water, string rest, bool interrupts)
    {
        var world = new World();

        var activity = world.Run(At(8), Levels(water: water, rest: rest), hasPost: true);

        Assert.Equal(interrupts ? Destination.Source(Water) : Destination.Post, activity.Destination);
    }

    [Fact]
    public void Run_AServiceThatCrossesTheEndOfItsSlot_EndsOnTimeAndDoesNotCountAsWork()
    {
        var world = new World();
        world.Run(At(7, 28), Levels(water: "50"), hasPost: true);
        world.Arrive(Destination.Source(Water));
        world.Run(At(7, 29), Levels(water: "50"), hasPost: true);

        var kinds = Enumerable.Range(0, 5)
            .Select(step => world.Run(At(7, 30 + step), Levels(water: "50"), hasPost: true).Kind)
            .ToList();
        var back = world.Run(At(7, 35), Levels(), hasPost: true);

        Assert.All(kinds, kind => Assert.Equal(ActivityKind.Service, kind));
        Assert.Equal((ActivityKind.Work, Destination.Post), (back.Kind, back.Destination));
    }

    [Fact]
    public void Run_AWarmthServiceStartedBeforeTheNight_EndsAtItsTimeAndTheSettlerDoesNotSleepUntilThen()
    {
        var world = new World();
        world.Run(At(21, 54), Levels(warmth: "50"));
        world.Arrive(Destination.Source(Warmth));
        world.Run(At(21, 55), Levels(warmth: "50"));

        var kinds = Enumerable.Range(1, WarmthSteps - 1)
            .Select(step => world.Run(At(21, 55) + (step * StepSeconds), Levels(), false).Kind)
            .ToList();
        var home = world.Run(At(22, 10), Levels());

        Assert.All(kinds, kind => Assert.Equal(ActivityKind.Service, kind));
        Assert.Equal((ActivityKind.Sleep, Destination.Home), (home.Kind, home.Destination));
    }

    [Fact]
    public void Run_WaterAboveTheUrgentThresholdWhenItsSlotHasClosed_DoesNotGoToDrink()
    {
        var world = new World();

        var activity = world.Run(At(7, 30), Levels(water: "50"), hasPost: true);

        Assert.Equal(Destination.Post, activity.Destination);
    }

    [Theory]
    [InlineData("20", "25")]
    [InlineData("25", "25")]
    public void Run_WaterAndFoodAtNoon_ServesWaterFirstThenFoodWithoutGoingHome(string water, string food)
    {
        var world = new World();
        world.Run(At(12), Levels(water: water, food: food));
        world.Arrive(Destination.Source(Water));
        world.Run(At(12, 1), Levels(water: water, food: food));

        var next = world.RunSteps(At(12, 2), WaterSteps, Levels(food: food));

        Assert.Equal((ActivityKind.Service, Destination.Source(Food)), (next.Kind, next.Destination));
        Assert.Equal([Destination.Source(Water), Destination.Source(Food)], world.Movement.Headings(Settler));
    }

    [Fact]
    public void Run_FoodLowerThanWater_ServesFoodFirst()
    {
        var world = new World();

        var activity = world.Run(At(12), Levels(water: "25", food: "20"));

        Assert.Equal(Destination.Source(Food), activity.Destination);
    }

    [Theory]
    [InlineData(17, Water, "90", true)]
    [InlineData(17, Water, "90.001", false)]
    [InlineData(20, Warmth, "90", true)]
    public void Run_AFreeSlotThatCoversANeed_GoesOutToServeItAndComesBackHome(
        int hour, int need, string level, bool goes)
    {
        var world = new World();
        var levels = Levels();
        levels[need] = Number(level);

        var first = world.Run(At(hour), levels);

        Assert.Equal(goes ? Destination.Source(need) : Destination.Home, first.Destination);
        Assert.Equal(goes ? ActivityKind.Service : ActivityKind.Free, first.Kind);
    }

    [Fact]
    public void Run_AFinishedServiceInAFreeSlot_SendsTheSettlerHomeAsFree()
    {
        var world = new World();
        world.Run(At(17), Levels(water: "90"));
        world.Arrive(Destination.Source(Water));
        world.Run(At(17, 1), Levels(water: "90"));

        var home = world.RunSteps(At(17, 2), WaterSteps, Levels());

        Assert.Equal((ActivityKind.Free, Destination.Home), (home.Kind, home.Destination));
    }

    [Fact]
    public void Run_ALevelStillAtTheThresholdAfterAService_RepeatsItWhileTheSlotIsOpen()
    {
        var world = new World();
        world.Run(At(12), Levels(food: "40"));
        world.Arrive(Destination.Source(Food));
        world.Run(At(12, 1), Levels(food: "40"));

        var again = world.RunSteps(At(12, 2), FoodSteps, Levels(food: "72"));

        Assert.Equal(FoodSteps, again.ServiceStepsLeft);
        Assert.Equal(2, world.Supply.Consumed.Count);
    }

    [Fact]
    public void Run_ArrivingAtTheFoodSource_ConsumesOnceAndLeavesAfterTheDuration()
    {
        var world = new World();
        world.Run(At(12, 9), Levels(food: "50"));
        world.Arrive(Destination.Source(Food));

        world.Run(At(12, 10), Levels(food: "50"));
        var consumedAtArrival = world.Supply.Consumed.Count;
        var lastAtSource = world.RunSteps(At(12, 11), FoodSteps - 1, Levels());
        var leaving = world.Run(At(12, 28), Levels());

        Assert.Equal(1, consumedAtArrival);
        Assert.Equal(Destination.Source(Food), lastAtSource.Destination);
        Assert.Equal(Destination.Home, leaving.Destination);
        Assert.Equal(Food, Assert.Single(world.Supply.Consumed).NeedId);
    }

    [Fact]
    public void Run_ArrivingForWarmth_BurnsTheFuelOfItsSourceOnceAndNothingElse()
    {
        var world = new World();
        world.Run(At(20), Levels(warmth: "50"));
        world.Arrive(Destination.Source(Warmth));

        world.RunSteps(At(20, 1), 3, Levels(warmth: "50"));

        var burn = Assert.Single(world.Fuel.Burns);
        // 50 points of firewood at 6000 per m³, and its ash at 0.02.
        Assert.Equal(
            new FuelBurn(Settler, "firewood", new Ratio(1, 120), "ash", new Ratio(1, 6000), ReachableDouble.Pile),
            burn);
        Assert.Empty(world.Supply.Consumed);
    }

    // The night fire counts as pending level (rules 15 and 28.3, TD-290).
    [Theory]
    [InlineData(20, "0", false)]
    [InlineData(20, "33.6", true)]
    [InlineData(17, "33.6", false)]
    public void Run_WarmthFullWithANightPending_GoesToTheFireOnlyInASlotThatCoversWarmth(
        int hour, string pending, bool goes)
    {
        var world = new World();

        var activity = world.Decision.Run(Settler, At(hour), NightOf(pending), Levels());

        Assert.Equal(goes ? Destination.Source(Warmth) : Destination.Home, activity.Destination);
    }

    [Fact]
    public void Run_ArrivingForTheNightFire_BurnsWhatThePendingCosts()
    {
        var world = new World();
        world.Decision.Run(Settler, At(20), NightOf("33.6"), Levels());
        world.Arrive(Destination.Source(Warmth));

        world.Decision.Run(Settler, At(20, 1), NightOf("33.6"), Levels());

        // 33.6 points of firewood at 6000 per m³.
        Assert.Equal(Number("0.0056"), Assert.Single(world.Fuel.Burns).Fuel);
    }

    private static SettlerDay NightOf(string pending) => new(
        Colony,
        HasPost: false,
        Night: new NightWarmth(new NightFire(Needs, Warmth, Colony, new SameCold()), Number(pending)));

    private sealed class SameCold : IHomeColdSource
    {
        public Ratio HomeMinimumCelsiusOf(SettlerId settler) => Number("3");
    }

    [Fact]
    public void Run_ASettlerStillWalking_DoesNotConsumeNorRepeatTheOrder()
    {
        var world = new World();

        world.RunSteps(At(12), 5, Levels(food: "50"));

        Assert.Empty(world.Supply.Consumed);
        Assert.Equal([Destination.Source(Food)], world.Movement.Headings(Settler));
    }

    [Theory]
    [InlineData(3, false, "100", ActivityKind.Sleep, DestinationKind.Home)]
    [InlineData(12, false, "100", ActivityKind.Free, DestinationKind.Home)]
    [InlineData(8, true, "100", ActivityKind.Work, DestinationKind.Post)]
    [InlineData(8, false, "100", ActivityKind.Free, DestinationKind.Home)]
    [InlineData(21, true, "100", ActivityKind.Free, DestinationKind.Home)]
    [InlineData(8, true, "0", ActivityKind.Sleep, DestinationKind.Home)]
    public void Run_TheActivityOfTheSlot_DecidesTheDestination(
        int hour, bool hasPost, string rest, ActivityKind kind, DestinationKind destination)
    {
        var world = new World();

        var activity = world.Run(At(hour), Levels(rest: rest), hasPost);

        Assert.Equal((kind, destination), (activity.Kind, activity.Destination.Kind));
    }

    [Fact]
    public void Run_ServiceWithANeed_GoesToItsSource()
    {
        var world = new World();

        var activity = world.Run(At(12), Levels(water: "50"));

        Assert.Equal((ActivityKind.Service, Water), (activity.Kind, activity.ServingNeedId));
    }

    // CA-57.
    [Fact]
    public void Run_RestExhaustedDuringAService_EndsItAndThenSleepsAtHome()
    {
        var world = new World();
        world.Run(At(12), Levels(food: "50"));
        world.Arrive(Destination.Source(Food));
        world.Run(At(12, 1), Levels(food: "50"));

        var serving = world.Run(At(12, 2), Levels(food: "50", rest: "0"));
        var after = world.RunSteps(At(12, 3), FoodSteps - 1, Levels(rest: "0"));

        Assert.Equal((ActivityKind.Service, Destination.Source(Food), FoodSteps - 1),
            (serving.Kind, serving.Destination, serving.ServiceStepsLeft));
        Assert.Equal((ActivityKind.Sleep, Destination.Home, 0),
            (after.Kind, after.Destination, after.ServiceStepsLeft));
    }

    // CA-58.
    [Fact]
    public void Run_RestRunOutAtWork_SleepsUntilAboveTheShortageThresholdAndThenWorks()
    {
        var world = new World();
        world.Run(At(8), Levels(rest: "0"), hasPost: true);

        var atThreshold = world.Run(At(8, 1), Levels(rest: "15"), hasPost: true);
        var above = world.Run(At(8, 2), Levels(rest: "15.001"), hasPost: true);

        Assert.Equal((ActivityKind.Sleep, Destination.Home), (atThreshold.Kind, atThreshold.Destination));
        Assert.Equal((ActivityKind.Work, Destination.Post), (above.Kind, above.Destination));
    }

    [Fact]
    public void Run_RestExhaustedOnTheWayToASource_GivesItUpAndFreesWhatItReserved()
    {
        var world = new World();
        world.Run(At(12), Levels(food: "50"));

        var activity = world.Run(At(12, 1), Levels(food: "50", rest: "0"));

        Assert.Equal((ActivityKind.Sleep, Destination.Home), (activity.Kind, activity.Destination));
        Assert.Equal([Settler], world.Sources.Abandoned);
    }

    [Fact]
    public void Run_AGenericInLeisureDuringWork_StaysHomeAndGoesBackWhenItsPostHasWork()
    {
        var world = new World();

        var idle = world.RunSteps(At(8), 3, Levels(), hasPost: true, idle: true);
        var headingsWhileIdle = world.Movement.Headings(Settler);
        var recovered = world.Run(At(8, 3), Levels(), hasPost: true);

        Assert.Equal((ActivityKind.Free, Destination.Home), (idle.Kind, idle.Destination));
        Assert.Equal([Destination.Home], headingsWhileIdle);
        Assert.Equal((ActivityKind.Work, Destination.Post), (recovered.Kind, recovered.Destination));
    }

    [Fact]
    public void Run_InAnyOrderOfSettlers_DecidesTheSameForEachAndHashesTheSame()
    {
        var settlers = Enumerable.Range(1, 6).Select(id => new SettlerId(id)).ToList();

        var forwards = HashAfterNoon(settlers);
        var backwards = HashAfterNoon([.. Enumerable.Reverse(settlers)]);

        Assert.Equal(forwards, backwards);
    }

    [Fact]
    public void WriteState_ADifferentDecision_ChangesTheHash()
    {
        var eating = new World();
        var resting = new World();

        eating.Run(At(12), Levels(food: "50"));
        resting.Run(At(12), Levels());

        Assert.NotEqual(eating.Hash(), resting.Hash());
    }

    [Fact]
    public void SettlerDied_ASettlerWithADecision_ForgetsIt()
    {
        var world = new World();
        var empty = world.Hash();
        world.Run(At(12), Levels(food: "50"));

        world.Decision.SettlerDied(Settler);

        Assert.Equal(empty, world.Hash());
    }

    [Fact]
    public void Run_AWarmColony_DoesNotAllocate()
    {
        var world = new World(record: false);
        var levels = Levels(water: "50", food: "50");
        var day = new SettlerDay(Colony, HasPost: true);
        var settlers = Enumerable.Range(1, 100).Select(id => new SettlerId(id)).ToArray();
        foreach (var settler in settlers)
        {
            world.Decision.Run(settler, At(12), day, levels);
            world.Decision.Run(settler, At(12, 1), day, levels);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var step = 2; step < 60; step++)
        {
            foreach (var settler in settlers)
            {
                world.Decision.Run(settler, At(12, step), day, levels);
            }
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    private static ulong HashAfterNoon(IReadOnlyList<SettlerId> settlers)
    {
        var world = new World();
        var day = new SettlerDay(Colony, HasPost: true);
        for (var step = 0; step < 3; step++)
        {
            foreach (var settler in settlers)
            {
                var food = settler.Value % 2 == 0 ? "50" : "100";
                world.Decision.Run(settler, At(12, step), day, Levels(food: food));
                world.Arrive(settler, Destination.Source(Food));
            }
        }

        return world.Hash();
    }

    private static int At(int hour, int minute = 0) => (hour * 3600) + (minute * 60);

    private static Ratio Number(string text) => Ratio.ParseDecimal(text);

    // By need id; shelter is a condition and its level is not read.
    private static Ratio[] Levels(
        string water = "100", string food = "100", string rest = "100", string warmth = "100") =>
        [Number(water), Number(food), Number(rest), Number(warmth), Number("100")];

    private static T Typed<T>(string name) => ((IContentTable<T>)Content.Tables[name]).Get(0);

    private sealed class World
    {
        public World(bool record = true)
        {
            Movement = new RecordingMovement(record);
            var service = new NeedService(Needs, new FlowScale(Number("1")), Supply, new Ratio(1, 60));
            var burning = new FuelBurning(Needs, new FlowScale(Number("1")), Fuel);
            var ports = new ServiceDecisionPorts(service, burning, Movement, Sources, new ExhaustedRest(Needs));
            Decision = new ServiceDecision(Needs, Schedule, ports, StepSeconds);
        }

        public RecordingFuel Fuel { get; } = new();

        public RecordingMovement Movement { get; }

        public RecordingSupply Supply { get; } = new();

        public ReachableDouble Sources { get; } = new();

        public ServiceDecision Decision { get; }

        public SettlerActivity Run(
            int second, Ratio[] levels, bool hasPost = false, bool idle = false) =>
            Decision.Run(Settler, second, new SettlerDay(Colony, hasPost, idle), levels);

        public SettlerActivity RunSteps(
            int second, int steps, Ratio[] levels, bool hasPost = false, bool idle = false)
        {
            SettlerActivity activity = default;
            for (var step = 0; step < steps; step++)
            {
                activity = Run(second + (step * StepSeconds), levels, hasPost, idle);
            }

            return activity;
        }

        public void Arrive(Destination destination) => Arrive(Settler, destination);

        public void Arrive(SettlerId settler, Destination destination) => Movement.Arrive(settler, destination);

        public ulong Hash() => new StateHasher([Decision]).Compute().Total;
    }

    private sealed class RecordingMovement(bool record) : ISettlerMovement
    {
        private readonly List<(SettlerId Settler, Destination Destination)> _headings = [];
        private readonly HashSet<(SettlerId, Destination)> _arrived = [];

        public void HeadTo(SettlerId settler, Destination destination)
        {
            if (record)
            {
                _headings.Add((settler, destination));
            }
        }

        public bool HasArrived(SettlerId settler, Destination destination) =>
            _arrived.Contains((settler, destination));

        public void Arrive(SettlerId settler, Destination destination) => _arrived.Add((settler, destination));

        public List<Destination> Headings(SettlerId settler) =>
            [.. _headings.Where(heading => heading.Settler == settler).Select(heading => heading.Destination)];
    }

    private sealed class RecordingSupply : IServiceSupply
    {
        public List<NeedConsumption> Consumed { get; } = [];

        public void Consume(in NeedConsumption consumption) => Consumed.Add(consumption);
    }

    private sealed class RecordingFuel : IFuelBurnSupply
    {
        public List<FuelBurn> Burns { get; } = [];

        public void Burn(in FuelBurn burn) => Burns.Add(burn);
    }

    private sealed class ReachableDouble : IReachableSources
    {
        public HashSet<int> Unreachable { get; } = [];

        public static Mm2 Pile { get; } = new(8000, 16000);

        public bool HasReachableSource(SettlerId settler, int needId) => !Unreachable.Contains(needId);

        public BurnSite SiteOf(SettlerId settler, int needId) =>
            new(settler, Needs.Burning.Fuels.Single(fuel => fuel.ResourceId == "firewood"), Pile);

        public bool Claim(in SourceClaim claim) => false;

        public bool CanServe(SettlerId settler, int needId) => true;

        public void Served(SettlerId settler, int needId)
        {
        }

        public List<SettlerId> Abandoned { get; } = [];

        public void Abandon(SettlerId settler) => Abandoned.Add(settler);
    }
}
