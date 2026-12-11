using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Lifecycle;

public class DieHandlerTests
{
    private const string NeedsSystem = "settlers.needs";

    // The step after the 4,321 steps of exhaustion of the water need (CA-16).
    private const long StepOfDeath = 4_322;

    // Thirty natural years before the start of the game.
    private static readonly Ratio BirthCounter = new(-21_915, 2);

    [Fact]
    public void Die_OnALivingSettler_AppliesOnlyInPhaseOneOfTheNextStep()
    {
        var world = new World();
        var settler = world.AddFounder();

        world.Emit(settler, DeathCauses.WaterDeprivation);

        Assert.True(world.Settlers.IsAlive(settler));
        world.ApplyPhaseOne(StepOfDeath);
        Assert.False(world.Settlers.IsAlive(settler));
    }

    [Fact]
    public void Die_OnALivingSettler_RecordsTheCounterTheAgeAndTheCause()
    {
        var world = new World();
        var settler = world.AddFounder();

        world.Die(settler, DeathCauses.WaterDeprivation, StepOfDeath);

        var counter = NaturalDays.At(world.Calendar, StepOfDeath);
        var record = world.Settlers.Get(settler);
        Assert.Equal(LifecycleState.Deceased, record.State);
        Assert.Equal(counter, record.Death.Counter);
        Assert.Equal(SettlerAge.YearsAt(counter, BirthCounter), record.Death.AgeYears);
        Assert.Equal(DeathCauses.CodeOf(DeathCauses.WaterDeprivation), record.Death.CauseCode);
    }

    // The codes are kept in the sheet, so they can never be renumbered.
    [Theory]
    [InlineData("natural_causes", 1)]
    [InlineData("water_deprivation", 2)]
    [InlineData("food_deprivation", 3)]
    [InlineData("heat_deprivation", 4)]
    public void Die_WithACauseOfTheBaseGame_StoresItsStableCode(string causeId, int code)
    {
        var world = new World();
        var settler = world.AddFounder();

        world.Die(settler, causeId, StepOfDeath);

        Assert.Equal(code, world.Settlers.Get(settler).Death.CauseCode);
    }

    [Fact]
    public void Die_OnALivingSettler_KeepsItsSheetItsParentsAndItsPartner()
    {
        var world = new World();
        var mother = world.AddFounder();
        var father = world.AddFounder();
        var child = world.Settlers.Add(NewSettler() with { Mother = mother, Father = father });
        var partner = world.AddFounder();
        world.Pair(child, partner);
        var before = world.Settlers.Get(child);

        world.Die(child, DeathCauses.NaturalCauses, StepOfDeath);

        var after = world.Settlers.Get(child);
        Assert.Equal(before with { State = after.State, Death = after.Death }, after);
        Assert.Contains(child, world.Settlers.ChildrenOf(mother));
    }

    [Fact]
    public void Die_OfOneOfAPair_LeavesTheOtherAliveAndLinkedToTheDeceased()
    {
        var world = new World();
        var deceased = world.AddFounder();
        var widowed = world.AddFounder();
        world.Pair(deceased, widowed);

        world.Die(deceased, DeathCauses.NaturalCauses, StepOfDeath);

        // Widowhood is read from this link and the counter of the death of the partner.
        Assert.True(world.Settlers.IsAlive(widowed));
        Assert.Equal(deceased, world.Settlers.Get(widowed).Partner);
        Assert.Equal(NaturalDays.At(world.Calendar, StepOfDeath), world.Settlers.Get(deceased).Death.Counter);
        Assert.Equal(1, world.Settlers.AliveCount);
    }

    [Fact]
    public void Die_OnALivingSettler_PublishesTheDeathOnceWithTheSheetAlreadyDeceased()
    {
        var world = new World();
        var settler = world.AddFounder();
        world.AddFounder();

        world.Die(settler, DeathCauses.FoodDeprivation, StepOfDeath);

        Assert.Equal([new PublishedDeath(settler, IsAlive: false, IsExtinct: false)], world.Deaths);
    }

    [Fact]
    public void Die_OnADeceasedSettler_IsRejectedAndChangesNothing()
    {
        var world = new World();
        var settler = world.AddFounder();
        world.Die(settler, DeathCauses.WaterDeprivation, StepOfDeath);
        var hash = world.Hash();

        world.Die(settler, DeathCauses.NaturalCauses, StepOfDeath + 1);

        Assert.Equal(hash, world.Hash());
        Assert.Single(world.Deaths);
        Assert.Equal(
            new CommandResult(IsValid: false, DieRejections.AlreadyDeceased),
            world.Validate(settler, DeathCauses.NaturalCauses));
    }

    [Fact]
    public void Die_OnADeceasedSettler_CountsAsAnErrorOfItsEmitter()
    {
        var world = new World();
        var settler = world.AddFounder();
        world.Die(settler, DeathCauses.WaterDeprivation, StepOfDeath);

        world.Die(settler, DeathCauses.NaturalCauses, StepOfDeath + 1);

        // The needs system is the only emitter of this world, so its index is 0.
        Assert.Equal(
            [new RejectionCount("lifecycle.die", CommandOrigin.System, new EmitterId(0), 1)],
            world.Rejections);
    }

    [Fact]
    public void Die_TwiceInTheSameStep_TheFirstOneApplied()
    {
        var world = new World();
        var settler = world.AddFounder();

        world.Emit(settler, DeathCauses.HeatDeprivation);
        world.Emit(settler, DeathCauses.NaturalCauses);
        world.ApplyPhaseOne(StepOfDeath);

        Assert.Equal(
            DeathCauses.CodeOf(DeathCauses.HeatDeprivation), world.Settlers.Get(settler).Death.CauseCode);
        Assert.Single(world.Deaths);
    }

    [Fact]
    public void Die_OnAnUnknownSettler_IsRejectedAndChangesNothing()
    {
        var world = new World();
        world.AddFounder();
        var hash = world.Hash();
        var unknown = new SettlerId(99);

        world.Die(unknown, DeathCauses.NaturalCauses, StepOfDeath);

        Assert.Equal(hash, world.Hash());
        Assert.Empty(world.Deaths);
        Assert.Equal(
            new CommandResult(IsValid: false, DieRejections.UnknownSettler),
            world.Validate(unknown, DeathCauses.NaturalCauses));
    }

    [Theory]
    [InlineData("")]
    [InlineData("risk")] // The former name of natural_causes: no alias is kept.
    [InlineData("Natural_causes")]
    [InlineData("old_age")]
    public void Emit_WithACauseThatIsNotKnown_Throws(string causeId)
    {
        var world = new World();
        var settler = world.AddFounder();

        Assert.Throws<ArgumentException>(() => world.Emit(settler, causeId));
    }

    [Theory]
    [InlineData(DeathCauses.NoCode)]
    [InlineData(5)]
    [InlineData(-1)]
    public void CheckShape_WithACodeThatIsNotKnown_Rejects(int code)
    {
        Assert.NotNull(DieCommand.CheckShape(new DieCommand(new SettlerId(1), code)));
    }

    [Fact]
    public void Emit_WithNoSettler_Throws()
    {
        var world = new World();

        Assert.Throws<ArgumentException>(() => world.Emit(default, DeathCauses.NaturalCauses));
    }

    // Not an order of the player, so it never enters the log of orders.
    [Fact]
    public void Declaration_IsSentBySystemsOnly()
    {
        Assert.Equal("lifecycle.die", DieCommand.Declaration.TextId);
        Assert.Equal([CommandOrigin.System], DieCommand.Declaration.Origins);
    }

    [Fact]
    public void IsExtinct_BeforeAnySettler_IsFalse()
    {
        var world = new World();

        Assert.False(world.Extinction.IsExtinct);
    }

    [Fact]
    public void IsExtinct_WithTheLastTwoDyingInTheSameStep_IsDeclaredByTheSecondOne()
    {
        var world = new World();
        var first = world.AddFounder();
        var second = world.AddFounder();

        world.Emit(first, DeathCauses.NaturalCauses);
        world.Emit(second, DeathCauses.NaturalCauses);
        world.ApplyPhaseOne(StepOfDeath);

        Assert.Equal(
            [
                new PublishedDeath(first, IsAlive: false, IsExtinct: false),
                new PublishedDeath(second, IsAlive: false, IsExtinct: true),
            ],
            world.Deaths);
        Assert.True(world.Extinction.IsExtinct);
    }

    [Fact]
    public void Hash_TwoRunsWithTheSameCommands_Match()
    {
        Assert.Equal(HashOfAScenario(), HashOfAScenario());
    }

    private static ulong HashOfAScenario()
    {
        var world = new World();
        var first = world.AddFounder();
        var second = world.AddFounder();
        world.Pair(first, second);
        world.Die(first, DeathCauses.NaturalCauses, StepOfDeath);
        return world.Hash();
    }

    private static NewSettler NewSettler() =>
        new(Sex.Female, Orientation.Heterosexual, new NameRef(NameList.Female, 0), BirthCounter);

    private readonly record struct PublishedDeath(SettlerId Settler, bool IsAlive, bool IsExtinct);

    // The queue wired as the game wires it, with a double that notes what each death shows when published.
    private sealed class World : IDeathEvents
    {
        private readonly CommandQueue _queue;
        private readonly DieHandler _handler;
        private readonly ICommandSink _needs;

        public World()
        {
            var types = new CommandTypeRegistry();
            types.Register<DieCommand, SettlerTable>(DieCommand.Declaration, DieCommand.CheckShape);
            _queue = new CommandQueue(types, new EmitterTable([NeedsSystem], []));
            _handler = new DieHandler(Settlers, Calendar, this);
            _queue.RegisterHandler(_handler);
            _needs = _queue.SinkForSystem(NeedsSystem);
            Extinction = new ExtinctionState(Settlers);
        }

        public SettlerTable Settlers { get; } = new();

        public Calendar Calendar { get; } = new(worldStepSeconds: 60, daysPerSeason: 15, startSecondOfDay: 0);

        public ExtinctionState Extinction { get; }

        public List<PublishedDeath> Deaths { get; } = [];

        public IReadOnlyList<RejectionCount> Rejections => _queue.Rejections.Entries();

        public SettlerId AddFounder() => Settlers.Add(NewSettler());

        public void Pair(SettlerId first, SettlerId second)
        {
            Settlers.SetPartner(first, second);
            Settlers.SetPartner(second, first);
        }

        public void Emit(SettlerId settler, string causeId) =>
            _needs.Emit(new DieCommand(settler, DeathCauses.CodeOf(causeId)));

        public void ApplyPhaseOne(long step) => _queue.ApplyPending(step);

        public void Die(SettlerId settler, string causeId, long step)
        {
            Emit(settler, causeId);
            ApplyPhaseOne(step);
        }

        public CommandResult Validate(SettlerId settler, string causeId) =>
            _handler.Validate(new DieCommand(settler, DeathCauses.CodeOf(causeId)), default);

        public ulong Hash() => new StateHasher([Settlers]).Compute().Total;

        public void SettlerDied(SettlerId settler) =>
            Deaths.Add(new PublishedDeath(settler, Settlers.IsAlive(settler), Extinction.IsExtinct));
    }
}
