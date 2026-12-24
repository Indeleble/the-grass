using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Lifecycle;

public class GiveBirthHandlerTests
{
    private const string LifecycleSystem = "lifecycle";
    private const ulong Seed = 1;

    // The close of the first day, in steps of 60 seconds from 06:00.
    private const long FirstDayClose = 1_080;

    // Steps of 60 seconds from 06:00, as in the pregnancy tests; step 1 is the one that applies what step 0 emitted.
    private const long ApplyStep = 1;

    private static readonly Calendar Calendar = new(60, 15, 6 * 3_600);
    private static readonly RollPurposeRegistry Registry = RollPurposeRegistry.Validate(LifecycleRollPurposes.TextIds);
    private static readonly SettlerNames Names = new(["Ana", "Rosa"], ["Juan", "Pedro"], ["Sol", "Alba", "Rio"]);
    private static readonly Ratio BirthCounter = new(100, 3);

    // CA-32 and CA-33.
    [Fact]
    public void GiveBirth_Applied_OpensTheSheetOfTheChildWithTheNextIdAndBothParents()
    {
        var world = new World();
        var (father, mother) = world.Couple();

        world.Birth(father, mother);

        var child = world.Settlers.Get(new SettlerId(3));
        Assert.Equal(LifecycleState.Alive, child.State);
        Assert.Equal(mother, child.Mother);
        Assert.Equal(father, child.Father);
        Assert.Equal(BirthCounter, child.BirthCounter);
        Assert.Equal(default, child.Partner);
        Assert.Equal(new Ratio(0, 1), SettlerAge.YearsAt(BirthCounter, child.BirthCounter));
        Assert.Equal(3, world.Settlers.AliveCount);
    }

    [Fact]
    public void GiveBirth_Applied_TakesSexOrientationAndNameFromTheRollsOfTheNewId()
    {
        var world = new World();
        var (father, mother) = world.Couple();
        var expected = world.Roller.Roll(new SettlerId(3));

        world.Birth(father, mother);

        var child = world.Settlers.Get(new SettlerId(3));
        Assert.Equal(new SettlerTraits(child.Sex, child.Orientation, child.Name), expected);
    }

    [Fact]
    public void GiveBirth_Applied_PublishesTheChildOnceWithItsSheetAlreadyWritten()
    {
        var world = new World();
        var (father, mother) = world.Couple();

        world.Birth(father, mother);

        Assert.Equal([new PublishedBirth(new SettlerId(3), mother, father, SheetWasWritten: true)], world.Births);
    }

    // CA-34: the emitter sorts by the lower id of the couple; the handler hands out the ids in that order.
    [Fact]
    public void GiveBirth_TwoCouplesTheSameDay_GetConsecutiveIdsInTheOrderOfTheCouples()
    {
        var world = new World();
        world.Couple();
        var (father34, mother34) = world.Couple();
        var (father56, mother56) = world.Couple();
        var due = new Pregnancy(father56, new Ratio(0, 1));
        world.Pregnancies.Start(mother56, due);
        world.Pregnancies.Start(mother34, due with { Father = father34 });

        world.EmitDueBirths();
        world.ApplyPhaseOne();

        Assert.Equal(new SettlerId(7), world.Settlers.Get(new SettlerId(7)).Id);
        Assert.Equal(father34, world.Settlers.Get(new SettlerId(7)).Father);
        Assert.Equal(father56, world.Settlers.Get(new SettlerId(8)).Father);
    }

    // CA-36.
    [Fact]
    public void GiveBirth_WithTheMotherDeceased_IsRejectedAndNobodyIsBornNorTold()
    {
        var world = new World();
        var (father, mother) = world.Couple();
        world.Die(mother);
        var hash = world.Hash();

        world.Birth(father, mother);

        Assert.Equal(hash, world.Hash());
        Assert.Empty(world.Births);
        Assert.Equal(
            new CommandResult(IsValid: false, BirthRejections.MotherNotAlive),
            world.Validate(father, mother));
    }

    [Fact]
    public void GiveBirth_WithAnUnknownFather_IsRejectedAndNobodyIsBorn()
    {
        var world = new World();
        var (_, mother) = world.Couple();

        world.Birth(new SettlerId(99), mother);

        Assert.Equal(2, world.Settlers.Count);
        Assert.Empty(world.Births);
        Assert.Equal(
            new CommandResult(IsValid: false, BirthRejections.UnknownFather),
            world.Validate(new SettlerId(99), mother));
    }

    // CA-35: the father dying, or the couple dissolving, does not stop the birth.
    [Fact]
    public void GiveBirth_WithTheFatherDeceased_StillBirthsTheChild()
    {
        var world = new World();
        var (father, mother) = world.Couple();
        world.Die(father);

        world.Birth(father, mother);

        Assert.Equal(father, world.Settlers.Get(new SettlerId(3)).Father);
        Assert.Single(world.Births);
    }

    [Fact]
    public void GiveBirth_WithTheCoupleDissolved_StillBirthsTheChild()
    {
        var world = new World();
        var (father, mother) = world.Couple();
        world.Settlers.SetPartner(father, default);
        world.Settlers.SetPartner(mother, default);

        world.Birth(father, mother);

        Assert.Single(world.Births);
    }

    // CA-80: deaths of the step go first, so the mother who dies in the step does not give birth.
    [Fact]
    public void GiveBirth_WithTheMotherDyingInTheSameStep_IsRejectedBecauseDeathsGoFirst()
    {
        var world = new World();
        var (father, mother) = world.Couple();

        world.EmitBirth(father, mother);
        world.EmitDeath(mother);
        world.ApplyPhaseOne();

        Assert.False(world.Settlers.IsAlive(mother));
        Assert.Equal(2, world.Settlers.Count);
        Assert.Empty(world.Births);
    }

    // C17: with nobody alive after the deaths, a pending birth does not save the colony.
    [Fact]
    public void GiveBirth_WhenTheDeathsLeaveNobodyAlive_TheColonyIsExtinct()
    {
        var world = new World();
        var (father, mother) = world.Couple();

        world.EmitBirth(father, mother);
        world.EmitDeath(father);
        world.EmitDeath(mother);
        world.ApplyPhaseOne();

        Assert.True(new ExtinctionState(world.Settlers).IsExtinct);
        Assert.Empty(world.Births);
    }

    [Fact]
    public void Declaration_IsSentBySystemsOnTheBirthsStage()
    {
        Assert.Equal("lifecycle.give_birth", GiveBirthCommand.Declaration.TextId);
        Assert.Equal(ApplyStage.Births, GiveBirthCommand.Declaration.Stage);
    }

    private static LifecycleDefinition Definition() =>
        new(
            Stages: [],
            ChildhoodEndAgeYears: default,
            AdolescenceEndAgeYears: default,
            MortalityByAge: [],
            Health: new HealthRisk(default, default, default, default),
            DeprivationRiskFactor: default,
            Pairs: new PairRules(default, default, default, default),
            Conception: new ConceptionRules(default, default, default),
            FemaleFertilityByAge: [],
            MaleFertilityByAge: [],
            FemaleProbability: new Ratio(1, 2),
            Orientation: new OrientationWeights(new Ratio(1, 1), new Ratio(1, 1), new Ratio(1, 1)),
            Funerary: new FuneraryRules(default, []), MortalityFreeUntilAgeYears: default);

    private readonly record struct PublishedBirth(SettlerId Child, SettlerId Mother, SettlerId Father, bool SheetWasWritten);

    private sealed class World : IBirthSubscribers, IDeathEvents
    {
        private readonly CommandQueue _queue;
        private readonly GiveBirthHandler _handler;
        private readonly ICommandSink _sink;
        private readonly BirthEmitter _emitter;

        public World()
        {
            var types = new CommandTypeRegistry();
            types.Register<GiveBirthCommand, SettlerTable>(GiveBirthCommand.Declaration, GiveBirthCommand.CheckShape);
            types.Register<DieCommand, SettlerTable>(DieCommand.Declaration, DieCommand.CheckShape);
            _queue = new CommandQueue(types, new EmitterTable([LifecycleSystem], []));
            Roller = new SettlerTraitsRoller(
                new KeyedRandom(new WorldSeed(Seed)), new LifecycleRollPurposes(Registry), Definition(), Names);
            _handler = new GiveBirthHandler(Settlers, Roller, this);
            _queue.RegisterHandler(_handler);
            _queue.RegisterHandler(new DieHandler(Settlers, Calendar, this));
            _sink = _queue.SinkForSystem(LifecycleSystem);
            _emitter = new BirthEmitter(Settlers, Pregnancies, Calendar);
        }

        public SettlerTable Settlers { get; } = new();

        public PregnancyTable Pregnancies { get; } = new();

        public SettlerTraitsRoller Roller { get; }

        public List<PublishedBirth> Births { get; } = [];

        // Two founders who are a couple: the first is the father and the second the mother.
        public (SettlerId Father, SettlerId Mother) Couple()
        {
            var father = Settlers.Add(Founder(Sex.Male));
            var mother = Settlers.Add(Founder(Sex.Female));
            Settlers.SetPartner(father, mother);
            Settlers.SetPartner(mother, father);
            return (father, mother);
        }

        public void EmitBirth(SettlerId father, SettlerId mother) =>
            _sink.Emit(new GiveBirthCommand(father, mother, BirthCounter));

        public void EmitDeath(SettlerId settler) => _sink.Emit(new DieCommand(settler, DeathCauses.CodeOf(DeathCauses.NaturalCauses)));

        public void EmitDueBirths() => _emitter.Run(FirstDayClose, [], _sink);

        public void ApplyPhaseOne() => _queue.ApplyPending(ApplyStep);

        public void Birth(SettlerId father, SettlerId mother)
        {
            EmitBirth(father, mother);
            ApplyPhaseOne();
        }

        public void Die(SettlerId settler)
        {
            EmitDeath(settler);
            ApplyPhaseOne();
        }

        public CommandResult Validate(SettlerId father, SettlerId mother) =>
            _handler.Validate(new GiveBirthCommand(father, mother, BirthCounter), default);

        public ulong Hash() => new StateHasher([Settlers]).Compute().Total;

        public void ChildBorn(SettlerId child, SettlerId mother, SettlerId father) =>
            Births.Add(new PublishedBirth(child, mother, father, Settlers.TryGet(child, out _)));

        public void SettlerDied(SettlerId settler)
        {
        }

        private static NewSettler Founder(Sex sex) =>
            new(sex, Orientation.Heterosexual, new NameRef(NameList.Female, 0), new Ratio(-21_915, 2));
    }
}
