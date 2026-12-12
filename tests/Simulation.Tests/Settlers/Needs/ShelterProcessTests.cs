using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Settlers.Needs;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.Content;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Needs;

/// <summary><c>needs.shelter</c> as the loop runs it (story montaje-008b), with the values of data/.</summary>
public sealed class ShelterProcessTests
{
    private const int StepSeconds = 60;
    private const int StartSecondOfDay = 21_600;
    private const int StepsPerDay = 1_440;
    private const int FirstDayClose = 1_080;
    private const int Building = 7;
    private const string Player = "player";

    private static readonly ContentSet Content = DataFolderTests.LoadBaseGame();
    private static readonly NeedsDefinition Needs = Typed<NeedsDefinition>(NeedsDefinitionValidator.NeedsName);
    private static readonly ScheduleDefinition Schedule =
        Typed<ScheduleDefinition>(NeedsDefinitionValidator.ScheduleName);

    [Fact]
    public void Descriptor_IsThatOfNeedsShelter()
    {
        var colony = new Colony(0, []);

        Assert.Equal(ShelterAssignment.Descriptor, colony.Process.Descriptor);
    }

    // CA-MON008b-1
    [Fact]
    public void Run_AtADayClose_GivesTheLivingTheirPlacesInIdOrder()
    {
        var colony = new Colony(3, [new Dwelling(2, 1), new Dwelling(1, 1)]);

        colony.RunSteps(FirstDayClose - 1);
        Assert.False(colony.Shelter.HasPlace(new SettlerId(1)));
        colony.RunSteps(1);

        Assert.Equal([1, 2, 0], colony.Dwellings());
    }

    // CA-MON008b-3
    [Fact]
    public void Run_WithASettlerDrawnToDie_GivesItNoPlace()
    {
        var colony = new Colony(3, [new Dwelling(1, 2)]);
        colony.Dying.Add(new SettlerId(1));

        colony.RunSteps(FirstDayClose);

        Assert.Equal([0, 1, 1], colony.Dwellings());
    }

    // CA-MON008b-3: rule 16, nobody loses a place while its dwelling offers it, not even the drawn.
    [Fact]
    public void Run_WithADrawnSettlerWhoHadAPlace_DoesNotGiveItsPlaceAway()
    {
        var colony = new Colony(2, [new Dwelling(1, 1)]);
        colony.RunSteps(FirstDayClose);
        colony.Dying.Add(new SettlerId(1));

        colony.RunSteps(StepsPerDay);

        Assert.Equal([1, 0], colony.Dwellings());
    }

    // CA-MON008b-4
    [Fact]
    public void Run_WithoutHousing_GivesNobodyAPlace()
    {
        var colony = new Colony(3, AbsentHousingPlaces.Instance);

        colony.RunSteps(FirstDayClose);

        Assert.Equal([0, 0, 0], colony.Dwellings());
    }

    // CA-MON008b-2
    [Fact]
    public void Run_AWorkdayRequestedToday_RulesFromTheNextDay()
    {
        var colony = new Colony(1, []);
        var byDefault = colony.Workdays.ScheduleFor(Building);
        colony.RunSteps(10);
        colony.SetWorkday(Building, 36_000, 57_600);

        colony.RunSteps(FirstDayClose - 11);
        Assert.Equal(byDefault, colony.Workdays.ScheduleFor(Building));
        colony.RunSteps(1);

        Assert.NotEqual(byDefault, colony.Workdays.ScheduleFor(Building));
    }

    // CA-MON008b-2
    [Fact]
    public void Run_WithoutRequests_LeavesTheSchedules()
    {
        var colony = new Colony(1, []);
        var before = colony.Hash();

        colony.RunSteps(FirstDayClose);

        Assert.Equal(before, colony.Hash());
    }

    [Fact]
    public void TenDays_WithThePeopleAndDwellingsEnteredInAnotherOrder_GiveTheSameHash()
    {
        Assert.Equal(PlayTenDays(reversed: false), PlayTenDays(reversed: true));
    }

    private static ulong PlayTenDays(bool reversed)
    {
        Dwelling[] dwellings = [new(1, 2), new(2, 3), new(3, 1)];
        if (reversed)
        {
            Array.Reverse(dwellings);
        }

        var colony = new Colony(10, dwellings, reversed);
        colony.SetWorkday(Building, 36_000, 57_600);
        colony.RunSteps(FirstDayClose + (9 * StepsPerDay));

        Assert.Contains(colony.Dwellings(), dwelling => dwelling != 0);
        return colony.Hash();
    }

    private static T Typed<T>(string name) => ((IContentTable<T>)Content.Tables[name]).Get(0);

    private sealed class Stub(ProcessDescriptor descriptor) : IStepProcess
    {
        public ProcessDescriptor Descriptor => descriptor;

        public void Run(in StepContext context)
        {
        }
    }

    private sealed class Housing(Dwelling[] dwellings) : IHousingPlaces
    {
        public ReadOnlySpan<Dwelling> Dwellings => dwellings;
    }

    private sealed class Colony
    {
        private readonly SettlerTable _settlers = new();
        private readonly CommandQueue _queue;
        private readonly ICommandSink _player;
        private readonly SimulationStep _step;
        private readonly int _count;

        public Colony(int settlers, Dwelling[] dwellings, bool reversed = false)
            : this(settlers, new Housing(dwellings), reversed)
        {
        }

        public Colony(int settlers, IHousingPlaces housing, bool reversed = false)
        {
            _count = settlers;
            foreach (var _ in Enumerable.Range(0, settlers))
            {
                _settlers.Add(new NewSettler(
                    Sex.Female, Orientation.Heterosexual, new NameRef(NameList.Female, 0), new Ratio(-9_000, 1)));
            }

            var derivation = new WorkdayDerivation(Schedule, Needs, StepSeconds);
            Shelter = new ShelterAssignment(housing);
            Workdays = new DayScheduleBook(derivation);
            var parts = new NeedsParts(null!, null!, null!, null!, null!, Shelter, null!, null!, Workdays);
            Process = new ShelterProcess(_settlers, () => parts, () => Dying);

            var types = new CommandTypeRegistry();
            types.Register<SetWorkdayCommand, DayScheduleBook>(
                SetWorkdayCommand.Declaration, SetWorkdayCommand.CheckShape);
            _queue = new CommandQueue(types, new EmitterTable([Player], []));
            _queue.RegisterHandler(new SetWorkdayHandler(Workdays, derivation));
            _player = _queue.SinkForSystem(Player);

            IStepProcess[] processes =
                [new Stub(new("lifecycle.daily", StepPhase.Daily, Cadence.DayClose, [], [])), Process];
            if (reversed)
            {
                Array.Reverse(processes);
            }

            _step = new SimulationStep(
                new WorldTimeParameters(StepSeconds, 50, 15, StartSecondOfDay), _queue, processes);
        }

        public ShelterProcess Process { get; }

        public ShelterAssignment Shelter { get; }

        public DayScheduleBook Workdays { get; }

        public List<SettlerId> Dying { get; } = [];

        public void RunSteps(int steps)
        {
            for (var i = 0; i < steps; i++)
            {
                _step.Run();
            }
        }

        public void SetWorkday(int building, int start, int end) =>
            _player.Emit(new SetWorkdayCommand(building, start, end));

        public int[] Dwellings() =>
            Enumerable.Range(1, _count).Select(id => Shelter.DwellingOf(new SettlerId(id))).ToArray();

        public ulong Hash() => new StateHasher([Shelter, new Book(Workdays)]).Compute().Total;
    }

    private sealed class Book(DayScheduleBook book) : IHashableState
    {
        public string SystemId => "test.workdays";

        public void WriteState(ICanonicalWriter writer) => book.WriteState(writer);
    }
}
