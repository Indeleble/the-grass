using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Settlers;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Settlers.Needs;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Lifecycle;

public sealed class LifecycleSubscribersTests
{
    private const string LifecycleSystem = "lifecycle";

    private const long ApplyStep = 100;

    private const ulong Seed = 1;

    private static readonly string[] InOrdinalOrder = ["Zeta", "alpha", "beta"];

    private static readonly RollPurposeRegistry Registry = RollPurposeRegistry.Validate(LifecycleRollPurposes.TextIds);

    private static readonly SettlerNames Names = new(["Ana", "Rosa"], ["Juan", "Pedro"], ["Sol", "Alba", "Rio"]);

    public static TheoryData<string, string, string> RegistrationOrders() => new()
    {
        { "Zeta", "alpha", "beta" },
        { "Zeta", "beta", "alpha" },
        { "alpha", "Zeta", "beta" },
        { "alpha", "beta", "Zeta" },
        { "beta", "Zeta", "alpha" },
        { "beta", "alpha", "Zeta" },
    };

    // CA-MON006-1: ordinal, so an upper case id goes before the lower case ones.
    [Theory]
    [MemberData(nameof(RegistrationOrders))]
    public void Die_WithThreeSubscribers_TellsEachOneOnceInOrdinalOrder(string first, string second, string third)
    {
        var world = new World([first, second, third]);
        var (father, _) = world.Couple();

        world.Die(father);

        Assert.Equal(InOrdinalOrder.Select(id => new Heard(id, father, SheetSaysAlive: false)), world.Deaths);
    }

    // CA-MON006-2
    [Theory]
    [MemberData(nameof(RegistrationOrders))]
    public void GiveBirth_WithThreeSubscribers_TellsEachOneOnceInOrdinalOrder(string first, string second, string third)
    {
        var world = new World([first, second, third]);
        var (father, mother) = world.Couple();

        world.Birth(father, mother);

        var child = new SettlerId(3);
        Assert.Equal(InOrdinalOrder.Select(id => new Heard(id, child, SheetSaysAlive: true)), world.Births);
    }

    // CA-MON006-3
    [Fact]
    public void Constructor_WithADeathSystemIdTwice_ThrowsNamingIt()
    {
        var listener = new Silent();

        var error = Assert.Throws<ArgumentException>(() => new LifecycleSubscribers(
            [new DeathSubscriber("beta", listener), new DeathSubscriber("beta", listener)], []));

        Assert.Contains("'beta'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Constructor_WithABirthSystemIdTwice_ThrowsNamingIt()
    {
        var listener = new Silent();

        var error = Assert.Throws<ArgumentException>(() => new LifecycleSubscribers(
            [], [new BirthSubscriber("alpha", listener), new BirthSubscriber("alpha", listener)]));

        Assert.Contains("'alpha'", error.Message, StringComparison.Ordinal);
    }

    // A system that listens to both deaths and births uses one id, once in each list.
    [Fact]
    public void Constructor_WithOneIdInBothLists_IsAccepted()
    {
        var listener = new Silent();

        var subscribers = new LifecycleSubscribers(
            [new DeathSubscriber("beta", listener)], [new BirthSubscriber("beta", listener)]);

        Assert.NotNull(subscribers);
    }

    // CA-MON006-4
    [Fact]
    public void DieAndGiveBirth_WithNoSubscribers_StillChangeTheSheets()
    {
        var world = new World([]);
        var (father, mother) = world.Couple();

        world.Birth(father, mother);
        world.Die(father);

        Assert.Equal(3, world.Settlers.Count);
        Assert.False(world.Settlers.IsAlive(father));
    }

    // Each subscriber writes to one shared journal, so a different order of calls would change the hash.
    [Fact]
    public void Hash_AfterADeath_DoesNotDependOnTheRegistrationOrder()
    {
        Assert.Equal(HashAfterADeath(["beta", "Zeta", "alpha"]), HashAfterADeath(["alpha", "beta", "Zeta"]));
    }

    [Fact]
    public void NeedsSystemId_IsTheOneOfItsSavedSection()
    {
        Assert.Equal("settlers.needs", NeedsLifecycleEvents.SystemId);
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

    private static ulong HashAfterADeath(string[] registrationOrder)
    {
        var world = new World(registrationOrder);
        var (father, _) = world.Couple();
        world.Die(father);
        return world.Hash();
    }

    private readonly record struct Heard(string Subscriber, SettlerId Settler, bool SheetSaysAlive);

    private sealed class Silent : IDeathEvents, IBirthSubscribers
    {
        public void SettlerDied(SettlerId settler)
        {
        }

        public void ChildBorn(SettlerId child, SettlerId mother, SettlerId father)
        {
        }
    }

    private sealed class Listener(string id, World world) : IDeathEvents, IBirthSubscribers
    {
        public void SettlerDied(SettlerId settler) =>
            world.Deaths.Add(new Heard(id, settler, world.Settlers.IsAlive(settler)));

        public void ChildBorn(SettlerId child, SettlerId mother, SettlerId father) =>
            world.Births.Add(new Heard(id, child, world.Settlers.IsAlive(child)));
    }

    private sealed class Journal(List<Heard> deaths) : IHashableState
    {
        public string SystemId => "test.journal";

        public void WriteState(ICanonicalWriter writer)
        {
            writer.WriteCount(deaths.Count);
            foreach (var heard in deaths)
            {
                writer.Write(heard.Subscriber);
            }
        }
    }

    private sealed class World
    {
        private readonly CommandQueue _queue;
        private readonly ICommandSink _sink;

        public World(string[] registrationOrder)
        {
            var types = new CommandTypeRegistry();
            types.Register<GiveBirthCommand, SettlerTable>(GiveBirthCommand.Declaration, GiveBirthCommand.CheckShape);
            types.Register<DieCommand, SettlerTable>(DieCommand.Declaration, DieCommand.CheckShape);
            _queue = new CommandQueue(types, new EmitterTable([LifecycleSystem], []));
            var listeners = registrationOrder.Select(id => (Id: id, Listener: new Listener(id, this))).ToList();
            var subscribers = new LifecycleSubscribers(
                listeners.Select(entry => new DeathSubscriber(entry.Id, entry.Listener)),
                listeners.Select(entry => new BirthSubscriber(entry.Id, entry.Listener)));
            var traits = new SettlerTraitsRoller(
                new KeyedRandom(new WorldSeed(Seed)), new LifecycleRollPurposes(Registry), Definition(), Names);
            _queue.RegisterHandler(new GiveBirthHandler(Settlers, traits, subscribers));
            _queue.RegisterHandler(new DieHandler(Settlers, new Calendar(60, 15, 0), subscribers));
            _sink = _queue.SinkForSystem(LifecycleSystem);
        }

        public SettlerTable Settlers { get; } = new();

        public List<Heard> Deaths { get; } = [];

        public List<Heard> Births { get; } = [];

        public (SettlerId Father, SettlerId Mother) Couple()
        {
            var father = Settlers.Add(Founder(Sex.Male));
            var mother = Settlers.Add(Founder(Sex.Female));
            return (father, mother);
        }

        public void Birth(SettlerId father, SettlerId mother)
        {
            _sink.Emit(new GiveBirthCommand(father, mother, new Ratio(1, 1)));
            _queue.ApplyPending(ApplyStep);
        }

        public void Die(SettlerId settler)
        {
            _sink.Emit(new DieCommand(settler, DeathCauses.CodeOf(DeathCauses.NaturalCauses)));
            _queue.ApplyPending(ApplyStep);
        }

        public ulong Hash() => new StateHasher([Settlers, new Journal(Deaths)]).Compute().Total;

        private static NewSettler Founder(Sex sex) =>
            new(sex, Orientation.Heterosexual, new NameRef(NameList.Female, 0), new Ratio(-21_915, 2));
    }
}
