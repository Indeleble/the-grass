using System;
using System.Linq;
using System.Reflection;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Settlers;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Settlers.Needs;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

public sealed class AbsentPortsTests
{
    private static readonly SettlerId Settler = new(1);

    // CA-MON009-1: there is nothing to choose, nothing costs, and nothing is at a post.
    [Fact]
    public void Sources_HaveNoCandidatesNoPathsAndNoMealPlaces()
    {
        var sources = new SessionPorts().Sources;

        Assert.True(sources.CandidatesFor(Settler, 1).IsEmpty);
        Assert.False(sources.TryGetCost(new CostOrigin(Settler), 1, 1, out var cost));
        Assert.Equal(0, cost);
        Assert.True(sources.MealPlacesOf(Settler).IsEmpty);
        Assert.False(sources.TryGetCostFromPost(Settler, 1, out var fromPost));
        Assert.Equal(0, fromPost);
    }

    // CA-MON009-1: a withdrawal and a deposit go nowhere.
    [Fact]
    public void Water_AcceptsAndDropsWhatItIsAsked()
    {
        var ports = new SessionPorts();

        ports.Water.Withdraw(default);
        ports.Water.Deposit(1, 10);

        Assert.Equal(0, ports.HomeCells.HomeCellOf(Settler));
    }

    [Fact]
    public void Reservations_GrantNothing()
    {
        var reservations = new SessionPorts().Reservations;

        reservations.Reserve(new StockReservation(Settler, 1, 1, new Ratio(1, 1)));

        Assert.False(reservations.TryGetReserved(Settler, 1, out var granted));
        Assert.Equal(default, granted);
        reservations.Release(Settler);
    }

    [Fact]
    public void Movement_NeverArrives()
    {
        var movement = new SessionPorts().Movement;

        movement.HeadTo(Settler, Destination.Source(1));

        Assert.False(movement.HasArrived(Settler, Destination.Source(1)));
    }

    [Fact]
    public void Homes_HaveNoDwellingsAndNoFreePlaces()
    {
        var ports = new SessionPorts();

        Assert.True(ports.HousingPlaces.Dwellings.IsEmpty);
        Assert.Equal(0, ports.HomeCapacity.FreePlacesAtHome(Settler));
    }

    // CA-MON009-2: a neutral has no state to hash and is given nothing, so it cannot read data/.
    [Fact]
    public void AbsentTypes_HaveNoStateNoHashAndNoInputs()
    {
        var absent = typeof(SessionPorts).Assembly.GetTypes()
            .Where(type => type.Name.StartsWith("Absent", StringComparison.Ordinal))
            .OrderBy(type => type.Name, StringComparer.Ordinal)
            .ToList();

        Assert.Equal(
            [
                "AbsentAttributesDaily", "AbsentDeclineAges", "AbsentHomeCapacity", "AbsentHomeCellSource",
                "AbsentHousingPlaces", "AbsentNeedAlerts", "AbsentNeedReservations", "AbsentNeedSources",
                "AbsentNeedSupply", "AbsentSettlerMovement", "AbsentWaterSource", "AbsentWorkAssign",
            ],
            absent.Select(type => type.Name));
        foreach (var type in absent)
        {
            Assert.Equal("TheGrass.Simulation.Session", type.Namespace);
            Assert.False(typeof(IHashableState).IsAssignableFrom(type), type.Name);
            Assert.All(
                type.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic),
                constructor => Assert.Empty(constructor.GetParameters()));

            // The only field a neutral may have is the one that keeps its single instance.
            Assert.All(
                type.GetFields(
                    BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic),
                field => Assert.Equal(type, field.FieldType));
        }
    }

    // CA-MON009-3
    [Fact]
    public void Processes_DeclareTheRealIdsOfTheSystemsTheyStandFor()
    {
        Assert.Equal(
            new ProcessDescriptor("attributes.daily", StepPhase.Daily, Cadence.DayClose, [], []),
            new AbsentAttributesDaily().Descriptor);
        Assert.Equal(
            new ProcessDescriptor("work.assign", StepPhase.PerStep, Cadence.EveryStep, [], []),
            new AbsentWorkAssign().Descriptor);
    }

    // CA-MON009-3: lifecycle.daily and needs.step are not processes yet, so they are stood in for with the
    // order each of them declares. The step runs a whole day, so the neutrals run in both cadences.
    [Fact]
    public void Step_WithTheNeutralsAndTheProcessesThatDependOnThem_RunsADay()
    {
        var runs = 0;
        var step = Step(
            new AbsentAttributesDaily(),
            new AbsentWorkAssign(),
            new Probe(LifecycleDailyProcess.Descriptor, () => runs++),
            new Probe(
                new ProcessDescriptor("needs.step", StepPhase.PerStep, Cadence.EveryStep, ["work.assign"], []),
                () => { }));

        for (var i = 0; i < 1_440; i++)
        {
            step.Run();
        }

        Assert.Equal(1, runs);
    }

    // CA-MON009-4: the real process takes the place of the neutral, never joins it.
    [Theory]
    [InlineData("attributes.daily")]
    [InlineData("work.assign")]
    public void Step_WithANeutralAndAnotherProcessOfItsId_FailsNamingIt(string id)
    {
        IStepProcess neutral = id == "work.assign" ? new AbsentWorkAssign() : new AbsentAttributesDaily();
        var real = new Probe(neutral.Descriptor, () => { });

        var error = Assert.Throws<InvalidOperationException>(() => Step(neutral, real));

        Assert.Contains($"'{id}' is declared twice", error.Message, StringComparison.Ordinal);
    }

    // CA-MON009-5: the list is in ordinal order, whatever the ports.
    [Fact]
    public void AbsentSystems_WithTheDefaults_ListsEverySystemWithANeutral()
    {
        Assert.Equal(
            ["attributes", "buildings", "needs_resources_bridge", "settler_transport", "storage", "water", "work"],
            new SessionPorts().AbsentSystems);
    }

    [Fact]
    public void AbsentSystems_WithAPortReplaced_NoLongerListsItsSystem()
    {
        var double_ = new Present();

        Assert.DoesNotContain("storage", new SessionPorts { Sources = double_ }.AbsentSystems);
        Assert.DoesNotContain("water", new SessionPorts { Water = double_ }.AbsentSystems);
        Assert.DoesNotContain(
            "needs_resources_bridge", new SessionPorts { Reservations = double_ }.AbsentSystems);
        Assert.DoesNotContain("settler_transport", new SessionPorts { Movement = double_ }.AbsentSystems);
    }

    // Buildings answers three ports: it stays absent while any of them is still neutral.
    [Fact]
    public void AbsentSystems_ListsBuildingsUntilItsThreePortsAreReplaced()
    {
        var double_ = new Present();
        var two = new SessionPorts { HomeCells = double_, HousingPlaces = double_ };

        Assert.Contains("buildings", two.AbsentSystems);
        Assert.DoesNotContain("buildings", (two with { HomeCapacity = double_ }).AbsentSystems);
    }

    private static SimulationStep Step(params IStepProcess[] processes)
    {
        var types = new CommandTypeRegistry();
        types.Close();
        return new SimulationStep(
            new WorldTimeParameters(60, 2_400, 15, 0), new CommandQueue(types, new EmitterTable([], [])), processes);
    }

    private sealed class Probe(ProcessDescriptor descriptor, Action run) : IStepProcess
    {
        public ProcessDescriptor Descriptor { get; } = descriptor;

        public void Run(in StepContext context) => run();
    }

    private sealed class Present
        : INeedSources, IWaterSource, IHomeCellSource, INeedReservations, ISettlerMovement, IHousingPlaces,
            IHomeCapacity
    {
        public ReadOnlySpan<Dwelling> Dwellings => default;

        public ReadOnlySpan<SupplyPoint> CandidatesFor(SettlerId settler, int needId) => default;

        public bool TryGetCost(in CostOrigin origin, int needId, long sourceId, out long costMs)
        {
            costMs = 0;
            return false;
        }

        public ReadOnlySpan<long> MealPlacesOf(SettlerId settler) => default;

        public bool TryGetCostFromPost(SettlerId settler, long building, out long costMs)
        {
            costMs = 0;
            return false;
        }

        public void Withdraw(in WaterWithdrawal withdrawal)
        {
        }

        public void Deposit(long cell, long units)
        {
        }

        public long HomeCellOf(SettlerId settler) => 0;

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

        public void HeadTo(SettlerId settler, Destination destination)
        {
        }

        public bool HasArrived(SettlerId settler, Destination destination) => false;

        public int FreePlacesAtHome(SettlerId settler) => 0;
    }
}
