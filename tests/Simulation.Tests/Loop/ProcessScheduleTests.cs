using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using TheGrass.Simulation.Loop;
using Xunit;

// Mirrors the namespace under test (see src/Simulation/Loop/GlobalSuppressions.cs).
[assembly: SuppressMessage(
    "Naming",
    "CA1716:Identifiers should not match keywords",
    Justification = "Mirrors the namespace fixed by ADR-0002.",
    Scope = "namespace",
    Target = "~N:TheGrass.Simulation.Tests.Loop")]

namespace TheGrass.Simulation.Tests.Loop;

public class ProcessScheduleTests
{
    // ADR-0014 D3: the processes that route, so the grid and the fields are fresh before them.
    private static readonly string[] RouteReaders =
        ["logistics.posts", "worksites.posts", "work.assign", "needs.step", "settler_transport.step"];

    // ADR-0015 D2: the processes that read the indexes of another system.
    private static readonly string[] IndexReaders =
        ["logistics.posts", "worksites.posts", "work.assign", "needs.step", "logistics.trips"];

    // CA-B005-1 (CA-23g a): the rescue id sorts before the other two, so only its anchor can put it last.
    [Fact]
    public void Build_WaterRiverAndAnchoredRescueRegisteredInReverse_RunsInDeclaredOrder()
    {
        var water = PerStep("hydrology.water");
        var river = PerStep("hydrology.river", after: ["hydrology.water"]);
        var rescue = PerStep("roads.rescue", anchor: Anchor.Last);

        var order = IdsIn(StepPhase.PerStep, [rescue, river, water]);

        Assert.Equal(["hydrology.water", "hydrology.river", "roads.rescue"], order);
    }

    [Fact]
    public void Build_FirstAnchor_RunsBeforeProcessesThatSortEarlier()
    {
        var order = IdsIn(
            StepPhase.PerStep,
            [PerStep("water.step"), PerStep("zones.start", anchor: Anchor.First), PerStep("worksites.step")]);

        Assert.Equal(["zones.start", "water.step", "worksites.step"], order);
    }

    [Fact]
    public void Build_AfterAndBeforeEdges_OverrideTheOrdinalOrder()
    {
        var order = IdsIn(
            StepPhase.PerStep,
            [
                PerStep("test.a", after: ["test.b"]),
                PerStep("test.b"),
                PerStep("test.c", before: ["test.b"]),
            ]);

        Assert.Equal(["test.c", "test.b", "test.a"], order);
    }

    [Fact]
    public void Build_SameEdgeDeclaredFromBothEnds_IsNotACycle()
    {
        var order = IdsIn(
            StepPhase.PerStep,
            [PerStep("test.b", after: ["test.a"]), PerStep("test.a", before: ["test.b"])]);

        Assert.Equal(["test.a", "test.b"], order);
    }

    // CA-B005-2: ordinal puts '1' before '_'; a culture comparison does the opposite.
    [Fact]
    public void Build_ProcessesWithoutEdges_AreOrderedByOrdinalComparisonInAnyRegistrationOrder()
    {
        ProcessDescriptor[] processes =
            [PerStep("test.x_"), PerStep("test.x1"), PerStep("test.a"), PerStep("water.z")];

        foreach (var registration in Registrations(processes))
        {
            Assert.Equal(
                ["test.a", "test.x1", "test.x_", "water.z"],
                IdsIn(StepPhase.PerStep, registration));
        }
    }

    // CA-B005-2 and CA-B028-1: fake descriptors with the edges of ADR-0002 D4 and its later notes,
    // against a golden list.
    [Fact]
    public void Build_FakeProcessesWithTheEdgesOfTheDesign_MatchTheGoldenListInAnyRegistrationOrder()
    {
        string[] perStep =
        [
            "water.inputs",
            "water.step",
            "water.publish",
            "buildings.waterlogged",
            "buildings.publish",
            "resources.indexes",
            "roads.underwater",
            "roads.route_grid",
            "settler_transport.invalidate",
            "storage.indexes",
            "logistics.posts",
            "worksites.posts",
            "zones.allocation",
            "work.assign",
            "needs.step",
            "leisure.step",
            "settler_transport.step",
            "logistics.trips",
            "roads.rescue",
        ];
        string[] daily =
        [
            "decay.daily",
            "hydrology.daily",
            "alerts.floods",
            "alerts.season_reset",
            "ripening.daily",
            "roads.daily",
            "roads.season_reset",
            "soil.daily",
            "vegetation.daily",
            "crops.daily",
            "walk.grid",
            "wells.daily",
            "work.daily",
            "attributes.daily",
            "lifecycle.daily",
            "needs.daily",
        ];

        foreach (var registration in Registrations(DesignProcesses()))
        {
            var schedule = ProcessSchedule.Build(registration);

            Assert.Equal(perStep, Ids(schedule.InPhase(StepPhase.PerStep)));
            Assert.Equal(daily, Ids(schedule.InPhase(StepPhase.Daily)));
            Assert.Equal(["alerts.resolve"], Ids(schedule.InPhase(StepPhase.Alerts)));
        }
    }

    // CA-B028-2: the relations that must hold even if the golden list is rewritten.
    [Fact]
    public void Build_RouteAndIndexProcessesOfTheDesign_RunBeforeAssignmentAndNeeds()
    {
        var order = IdsIn(StepPhase.PerStep, DesignProcesses());

        AssertRunsBefore(order, "roads.route_grid", "settler_transport.invalidate");
        string[] refreshes =
            ["roads.route_grid", "settler_transport.invalidate", "storage.indexes", "resources.indexes"];
        foreach (var refresh in refreshes)
        {
            AssertRunsBefore(order, refresh, "work.assign");
            AssertRunsBefore(order, refresh, "needs.step");
        }

        Assert.Equal("roads.rescue", order[^1]);
    }

    [Fact]
    public void InPhase_PhaseWithoutProcesses_IsEmpty()
    {
        var schedule = ProcessSchedule.Build([PerStep("water.step")]);

        Assert.Empty(schedule.InPhase(StepPhase.Daily));
    }

    // TD-083: the lists are built once, empty phases included.
    [Fact]
    public void InPhase_CalledAgain_ReturnsTheSameListWithoutAllocating()
    {
        var schedule = ProcessSchedule.Build(DesignProcesses());
        var phases = Enum.GetValues<StepPhase>();
        var first = phases.Select(schedule.InPhase).ToArray();

        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        for (var call = 0; call < 1000; call++)
        {
            foreach (var phase in phases)
            {
                schedule.InPhase(phase);
            }
        }

        // The loop itself enumerates an array, which allocates nothing.
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - allocatedBefore);
        for (var index = 0; index < phases.Length; index++)
        {
            Assert.Same(first[index], schedule.InPhase(phases[index]));
        }
    }

    [Theory]
    [InlineData((StepPhase)0)]
    [InlineData((StepPhase)7)]
    public void InPhase_ValueThatIsNotAPhase_IsEmpty(StepPhase phase)
    {
        var schedule = ProcessSchedule.Build([PerStep("water.step")]);

        Assert.Empty(schedule.InPhase(phase));
    }

    // TD-087: a day close and a deferred process never run in the same step, so no edge can order them.
    [Theory]
    [InlineData(Cadence.DayClose, true)]
    [InlineData(Cadence.DayClose, false)]
    [InlineData(Cadence.DeferredDayClose, true)]
    [InlineData(Cadence.DeferredDayClose, false)]
    public void Build_EdgeBetweenDayCloseAndDeferred_ThrowsNamingBoth(Cadence declaring, bool declaredAsAfter)
    {
        var other = declaring == Cadence.DayClose ? Cadence.DeferredDayClose : Cadence.DayClose;
        string[] edge = ["test.other"];

        var message = BuildError(
            OfDay("test.one", declaring, declaredAsAfter ? edge : [], declaredAsAfter ? [] : edge),
            OfDay("test.other", other));

        Assert.Contains("test.one", message);
        Assert.Contains("test.other", message);
        Assert.Contains(nameof(Cadence.DayClose), message);
        Assert.Contains(nameof(Cadence.DeferredDayClose), message);
    }

    // The deferred chain of ADR-0002 D5 and ADR-0022 D5, next to a day close one.
    [Fact]
    public void Build_EdgesWithinEachDailyCadence_AreAccepted()
    {
        var order = IdsIn(
            StepPhase.Daily,
            [
                OfDay("soil.daily", Cadence.DayClose, after: ["hydrology.daily"]),
                OfDay("hydrology.daily", Cadence.DayClose),
                OfDay("roads.season_reset", Cadence.DeferredDayClose, after: ["alerts.floods"]),
                OfDay("alerts.season_reset", Cadence.DeferredDayClose, after: ["alerts.floods"]),
                OfDay("alerts.floods", Cadence.DeferredDayClose, after: ["hydrology.states"]),
                OfDay("hydrology.states", Cadence.DeferredDayClose),
            ]);

        Assert.Equal(
            [
                "hydrology.daily",
                "hydrology.states",
                "alerts.floods",
                "alerts.season_reset",
                "roads.season_reset",
                "soil.daily",
            ],
            order);
    }

    // The clock and the climate share the step that closes the day, so their edge is honoured.
    [Fact]
    public void Build_EdgeBetweenEveryStepAndDayCloseInTheClockPhase_IsAccepted()
    {
        var order = IdsIn(
            StepPhase.ClockAndClimate,
            [
                new ProcessDescriptor(
                    "climate.daily", StepPhase.ClockAndClimate, Cadence.DayClose, ["time.clock"], []),
                Process("time.clock", StepPhase.ClockAndClimate),
            ]);

        Assert.Equal(["time.clock", "climate.daily"], order);
    }

    // CA-B005-3: the process that only hangs from the cycle is not part of it and is not named.
    [Fact]
    public void Build_Cycle_ThrowsNamingTheProcessesOfTheCycle()
    {
        var message = BuildError(
            PerStep("test.one", after: ["test.three"]),
            PerStep("test.two", after: ["test.one"]),
            PerStep("test.three", after: ["test.two"]),
            PerStep("water.dangling", after: ["test.three"]));

        Assert.Contains("test.one", message);
        Assert.Contains("test.two", message);
        Assert.Contains("test.three", message);
        Assert.DoesNotContain("water.dangling", message);
    }

    [Fact]
    public void Build_ProcessAfterItself_ThrowsNamingIt()
    {
        var message = BuildError(PerStep("test.one", after: ["test.one"]));

        Assert.Contains("test.one", message);
    }

    [Fact]
    public void Build_EdgeThatContradictsAnAnchor_ThrowsACycle()
    {
        var message = BuildError(
            PerStep("test.final", before: ["test.other"], anchor: Anchor.Last),
            PerStep("test.other"));

        Assert.Contains("test.final", message);
        Assert.Contains("test.other", message);
    }

    [Fact]
    public void Build_AfterAnUnknownId_ThrowsNamingBoth()
    {
        var message = BuildError(PerStep("test.one", after: ["test.nobody"]));

        Assert.Contains("test.one", message);
        Assert.Contains("test.nobody", message);
    }

    [Fact]
    public void Build_BeforeAnUnknownId_ThrowsNamingBoth()
    {
        var message = BuildError(PerStep("test.one", before: ["test.nobody"]));

        Assert.Contains("test.one", message);
        Assert.Contains("test.nobody", message);
    }

    [Theory]
    [InlineData(Anchor.First)]
    [InlineData(Anchor.Last)]
    public void Build_TwoEqualAnchorsInAPhase_ThrowsNamingBoth(Anchor anchor)
    {
        var message = BuildError(
            PerStep("test.one", anchor: anchor),
            PerStep("test.two", anchor: anchor));

        Assert.Contains("test.one", message);
        Assert.Contains("test.two", message);
    }

    [Fact]
    public void Build_SameAnchorInDifferentPhases_IsAllowed()
    {
        var schedule = ProcessSchedule.Build(
            [
                PerStep("test.one", anchor: Anchor.Last),
                Daily("test.two", anchor: Anchor.Last),
            ]);

        Assert.Equal(["test.one"], Ids(schedule.InPhase(StepPhase.PerStep)));
        Assert.Equal(["test.two"], Ids(schedule.InPhase(StepPhase.Daily)));
    }

    [Fact]
    public void Build_RepeatedId_ThrowsNamingIt()
    {
        var message = BuildError(PerStep("test.repeated"), Daily("test.repeated"));

        Assert.Contains("test.repeated", message);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Build_EdgeBetweenPhases_ThrowsNamingBoth(bool declaredAsAfter)
    {
        string[] edge = ["test.daily"];
        var perStep = declaredAsAfter
            ? PerStep("test.step", after: edge)
            : PerStep("test.step", before: edge);

        var message = BuildError(perStep, Daily("test.daily"));

        Assert.Contains("test.step", message);
        Assert.Contains("test.daily", message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("water")]
    [InlineData(".step")]
    [InlineData("water.")]
    [InlineData("water.step.extra")]
    [InlineData("water step")]
    [InlineData("water.step\n")]
    [InlineData("water.step@2")]
    [InlineData("1water.step")]
    [InlineData("Water.step")]
    [InlineData("test.Z")]
    public void Descriptor_IdNotOfTheForm_ThrowsArgumentException(string id)
    {
        Assert.Throws<ArgumentException>(() => PerStep(id));
    }

    [Theory]
    [InlineData((StepPhase)0)]
    [InlineData((StepPhase)7)]
    public void Descriptor_ValueThatIsNotAPhase_ThrowsArgumentException(StepPhase phase)
    {
        Assert.Throws<ArgumentException>(() => Process("water.step", phase));
    }

    [Theory]
    [InlineData(StepPhase.Commands)]
    [InlineData(StepPhase.Alerts)]
    public void Descriptor_FirstAndLastPhase_AreAccepted(StepPhase phase)
    {
        Assert.Equal(phase, Process("water.step", phase).Phase);
    }

    private static ProcessDescriptor Process(
        string id,
        StepPhase phase,
        string[]? after = null,
        string[]? before = null,
        Anchor anchor = Anchor.None)
    {
        var cadence = phase == StepPhase.Daily ? Cadence.DayClose : Cadence.EveryStep;
        return new ProcessDescriptor(id, phase, cadence, after ?? [], before ?? [], anchor);
    }

    private static ProcessDescriptor PerStep(
        string id, string[]? after = null, string[]? before = null, Anchor anchor = Anchor.None) =>
        Process(id, StepPhase.PerStep, after, before, anchor);

    private static ProcessDescriptor Daily(
        string id, string[]? after = null, string[]? before = null, Anchor anchor = Anchor.None) =>
        Process(id, StepPhase.Daily, after, before, anchor);

    private static ProcessDescriptor OfDay(
        string id, Cadence cadence, string[]? after = null, string[]? before = null) =>
        new(id, StepPhase.Daily, cadence, after ?? [], before ?? []);

    private static ProcessDescriptor[] DesignProcesses() =>
    [
        PerStep("water.inputs"),
        PerStep("water.step", after: ["water.inputs"]),
        PerStep("water.publish", after: ["water.step"]),
        PerStep("buildings.waterlogged", after: ["water.publish"]),
        PerStep("buildings.publish", after: ["buildings.waterlogged"], before: ["needs.step"]),
        PerStep("roads.underwater", after: ["water.publish"]),
        PerStep("roads.route_grid", after: ["water.publish", "roads.underwater"], before: RouteReaders),
        PerStep("settler_transport.invalidate", after: ["roads.route_grid"], before: RouteReaders),
        PerStep("storage.indexes", after: ["water.publish", "buildings.publish"], before: IndexReaders),
        PerStep("resources.indexes", after: ["water.publish", "buildings.publish"], before: IndexReaders),
        PerStep("worksites.posts", after: ["water.publish", "roads.underwater"], before: ["work.assign"]),
        PerStep("logistics.posts", before: ["work.assign"]),
        PerStep("zones.allocation", before: ["work.assign"]),
        PerStep("work.assign"),
        PerStep("needs.step", after: ["work.assign"]),
        PerStep("settler_transport.step", after: ["needs.step"]),
        PerStep("logistics.trips", after: ["settler_transport.step"]),
        PerStep("leisure.step", after: ["needs.step", "work.assign"]),
        PerStep("roads.rescue", anchor: Anchor.Last),
        Daily("hydrology.daily"),
        Daily("soil.daily", after: ["hydrology.daily"]),
        Daily("vegetation.daily", after: ["soil.daily"]),
        Daily("crops.daily", after: ["vegetation.daily"]),
        Daily("roads.daily", after: ["hydrology.daily"]),
        Daily("alerts.floods", after: ["hydrology.daily"]),
        Daily("alerts.season_reset", after: ["alerts.floods"]),
        Daily("roads.season_reset", after: ["alerts.floods"]),
        Daily("work.daily"),
        Daily("attributes.daily", after: ["work.daily"]),
        Daily("lifecycle.daily", after: ["attributes.daily"]),
        Daily("needs.daily", after: ["lifecycle.daily"]),
        Daily("wells.daily"),
        Daily("walk.grid"),
        Daily("ripening.daily"),
        Daily("decay.daily"),
        Process("alerts.resolve", StepPhase.Alerts),
    ];

    // Fixed permutations: the declared one, its reverse and every rotation.
    private static IEnumerable<ProcessDescriptor[]> Registrations(ProcessDescriptor[] processes)
    {
        yield return processes.Reverse().ToArray();
        for (var shift = 0; shift < processes.Length; shift++)
        {
            yield return processes.Skip(shift).Concat(processes.Take(shift)).ToArray();
        }
    }

    // Presence is checked first: a missing id has index -1 and would pass as "earlier".
    private static void AssertRunsBefore(string[] order, string earlier, string later)
    {
        Assert.Contains(earlier, order);
        Assert.Contains(later, order);
        Assert.True(
            Array.IndexOf(order, earlier) < Array.IndexOf(order, later),
            $"{earlier} must run before {later}.");
    }

    private static string[] Ids(IEnumerable<ProcessDescriptor> processes) =>
        processes.Select(process => process.Id).ToArray();

    private static string[] IdsIn(StepPhase phase, ProcessDescriptor[] processes) =>
        Ids(ProcessSchedule.Build(processes).InPhase(phase));

    private static string BuildError(params ProcessDescriptor[] processes) =>
        Assert.Throws<InvalidOperationException>(() => ProcessSchedule.Build(processes)).Message;
}
