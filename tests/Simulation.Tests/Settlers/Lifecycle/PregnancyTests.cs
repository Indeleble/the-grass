using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Lifecycle;

public class PregnancyTests
{
    // Steps of 60 seconds from 06:00: the first day closes after 18 hours and each later one 24 hours after.
    private const long FirstDayClose = 1_080;
    private const long StepsPerDay = 1_440;

    private static readonly Calendar Calendar = new(60, 15, 6 * 3_600);

    // CA-31: conceived at the close of day 2; 45 days later 273.9375 < 274, 46 days later 280.025.
    [Fact]
    public void Run_FromAConception_SendsOneBirthOnTheFortySixthCloseAfterIt()
    {
        var world = new World();
        var (mother, father) = world.Couple();
        world.Conceive(Close(2));

        for (long day = 2; day <= 47; day++)
        {
            world.Run(Close(day));
        }

        Assert.Empty(world.Births);
        Assert.True(world.Pregnancies.IsPregnant(mother));

        world.Run(Close(48));
        world.Run(Close(49));

        var birth = Assert.Single(world.Births);
        var counterOfDay48 = new Ratio(191 * 487, 320); // 47.75 days of 6.0875 natural days
        Assert.Equal(new GiveBirthCommand(father, mother, counterOfDay48), birth);
    }

    [Theory]
    [InlineData(0, true)] // the counter of the close is exactly the end
    [InlineData(-1, true)]
    [InlineData(1, false)]
    public void Run_SendsTheBirthOnceTheCounterReachesTheEnd(long dueAfterTheCloseByThousandths, bool born)
    {
        var world = new World();
        var (mother, father) = world.Couple();
        var counter = Counter(Close(10));
        var due = new Ratio(
            (counter.Numerator * 1_000) + (dueAfterTheCloseByThousandths * counter.Denominator),
            counter.Denominator * 1_000);
        world.Pregnancies.Start(mother, new Pregnancy(father, due));

        world.Run(Close(10));

        Assert.Equal(born, world.Births.Count == 1);
        Assert.Equal(!born, world.Pregnancies.IsPregnant(mother));
    }

    [Fact]
    public void Run_WhenItSendsABirth_EndsThePregnancyAndStartsThePostpartumTime()
    {
        var world = new World();
        var (mother, father) = world.Couple();
        world.Due(mother, father);

        world.Run(Close(10));

        Assert.False(world.Pregnancies.IsPregnant(mother));
        Assert.True(world.Pregnancies.TryGetLastBirth(mother, out var lastBirth));
        Assert.Equal(Counter(Close(10)), lastBirth);
    }

    // CA-35: the mother dies during the pregnancy.
    [Fact]
    public void Run_WithADeceasedMother_LosesThePregnancyAndNobodyIsBorn()
    {
        var world = new World();
        var (mother, father) = world.Couple();
        world.Pregnancies.Start(mother, new Pregnancy(father, Counter(Close(20))));
        world.Die(mother);

        world.Run(Close(10));

        Assert.False(world.Pregnancies.IsPregnant(mother));

        world.Run(Close(20));

        Assert.Empty(world.Births);
        Assert.False(world.Pregnancies.TryGetLastBirth(mother, out _));
        Assert.True(world.IsWidowed(father));
    }

    // CA-35: the father dies; even with a new partner of the mother, the child is of who conceived it.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Run_WithADeceasedFather_SendsTheBirthWithBothParents(bool sheHasANewPartner)
    {
        var world = new World();
        var (mother, father) = world.Couple();
        world.Due(mother, father);
        world.Die(father);
        if (sheHasANewPartner)
        {
            world.Join(mother, world.Add(Sex.Male));
        }

        world.Run(Close(10));

        var birth = Assert.Single(world.Births);
        Assert.Equal((father, mother), (birth.Father, birth.Mother));
    }

    // CA-80: drawn to die she is still alive until phase 1, but her child is not sent.
    [Fact]
    public void Run_WithAMotherDrawnToDie_LosesHerPregnancyAndSendsTheOtherBirth()
    {
        var world = new World();
        var (doomed, doomedFather) = world.Couple();
        var (other, otherFather) = world.Couple();
        world.Due(doomed, doomedFather);
        world.Due(other, otherFather);

        world.Run(Close(10), doomed);

        Assert.Equal(other, Assert.Single(world.Births).Mother);
        Assert.False(world.Pregnancies.IsPregnant(doomed));
        Assert.False(world.Pregnancies.TryGetLastBirth(doomed, out _));
    }

    // CA-80: the loss is of the day of the draw, not of the day of the birth.
    [Fact]
    public void Run_WithAMotherDrawnToDieBeforeTheEnd_LosesThePregnancyThatDay()
    {
        var world = new World();
        var (mother, father) = world.Couple();
        world.Pregnancies.Start(mother, new Pregnancy(father, Counter(Close(20))));

        world.Run(Close(10), mother);

        Assert.False(world.Pregnancies.IsPregnant(mother));
        Assert.Empty(world.Births);
    }

    [Fact]
    public void Run_WithTheFatherDrawnToDie_SendsTheBirth()
    {
        var world = new World();
        var (mother, father) = world.Couple();
        world.Due(mother, father);

        world.Run(Close(10), father);

        Assert.Equal(mother, Assert.Single(world.Births).Mother);
    }

    // Rule 16: the children get their ids in the order of the couples, that of the lower id of each.
    [Fact]
    public void Run_WithSeveralBirths_SendsThemByTheLowerIdOfEachCouple()
    {
        var world = new World();
        var (lastMother, lastFather) = (world.Add(Sex.Female), world.Add(Sex.Male)); // 1 and 2
        var firstFather = world.Add(Sex.Male); // 3
        var (middleMother, middleFather) = (world.Add(Sex.Female), world.Add(Sex.Male)); // 4 and 5
        var firstMother = world.Add(Sex.Female); // 6
        world.Join(firstMother, firstFather);
        world.Join(middleMother, middleFather);
        world.Join(lastMother, lastFather);
        world.Due(firstMother, firstFather);
        world.Due(middleMother, middleFather);
        world.Due(lastMother, lastFather);

        world.Run(Close(10));

        Assert.Equal([lastMother, firstFather, middleMother], world.Births.Select(LowerParent));
    }

    [Fact]
    public void Run_WithNoPregnancy_SendsNothing()
    {
        var world = new World();
        world.Couple();

        world.Run(Close(10));

        Assert.Empty(world.Births);
    }

    [Fact]
    public void Mothers_AreThoseWithAPregnancyUnderWayByTheirId()
    {
        var pregnancies = new PregnancyTable();
        var pregnancy = new Pregnancy(new SettlerId(1), new Ratio(10, 1));
        pregnancies.Start(new SettlerId(7), pregnancy);
        pregnancies.Start(new SettlerId(2), pregnancy);
        pregnancies.Start(new SettlerId(5), pregnancy);

        pregnancies.Lose(new SettlerId(5));
        pregnancies.Lose(new SettlerId(9));

        Assert.Equal([new SettlerId(2), new SettlerId(7)], pregnancies.Mothers.ToArray());
    }

    // Losing a pregnancy leaves the last birth of an earlier one as it was.
    [Fact]
    public void Lose_KeepsTheLastBirth()
    {
        var pregnancies = new PregnancyTable();
        var mother = new SettlerId(2);
        pregnancies.RecordBirth(mother, new Ratio(10, 1));
        pregnancies.Start(mother, new Pregnancy(new SettlerId(1), new Ratio(900, 1)));

        pregnancies.Lose(mother);

        Assert.True(pregnancies.TryGetLastBirth(mother, out var counter));
        Assert.Equal(new Ratio(10, 1), counter);
    }

    // TR-ciclo-007
    [Fact]
    public void Declaration_IsSentBySystemsOnly()
    {
        Assert.Equal("lifecycle.give_birth", GiveBirthCommand.Declaration.TextId);
        Assert.Equal([CommandOrigin.System], GiveBirthCommand.Declaration.Origins);
        Assert.Equal(ApplyStage.Births, GiveBirthCommand.Declaration.Stage);
    }

    // CA-C016-3: the list of the types of the Births stage is fixed, as the one of Terrain is.
    [Fact]
    public void BirthsStage_IsDeclaredByGiveBirthAlone()
    {
        var declarations = typeof(GiveBirthCommand).Assembly.GetTypes()
            .Select(type => type.GetProperty("Declaration", BindingFlags.Public | BindingFlags.Static))
            .Where(property => property?.PropertyType == typeof(CommandDeclaration))
            .Select(property => (CommandDeclaration)property!.GetValue(null)!)
            .Where(declaration => declaration.Stage == ApplyStage.Births);

        Assert.Equal(["lifecycle.give_birth"], declarations.Select(declaration => declaration.TextId));
    }

    [Theory]
    [InlineData(0, 2, false)]
    [InlineData(1, 0, false)]
    [InlineData(2, 2, false)]
    [InlineData(1, 2, true)]
    public void CheckShape_NeedsTwoDifferentParents(long father, long mother, bool wellFormed)
    {
        var command = new GiveBirthCommand(new SettlerId(father), new SettlerId(mother), new Ratio(10, 1));

        Assert.Equal(wellFormed, GiveBirthCommand.CheckShape(command) is null);
    }

    private static long Close(long day) => FirstDayClose + ((day - 1) * StepsPerDay);

    private static Ratio Counter(long completedSteps) => ClosingDay.Of(Calendar, completedSteps).Counter;

    private static SettlerId LowerParent(GiveBirthCommand birth) =>
        birth.Father.Value < birth.Mother.Value ? birth.Father : birth.Mother;

    private sealed class NoDeprivation : IHealthInputs
    {
        public bool IsInDeprivation(SettlerId settler) => false;

        public Ratio EffectiveHealth(SettlerId settler) => throw new NotSupportedException();

        public Ratio ExtraYearlyRisk(SettlerId settler) => throw new NotSupportedException();
    }

    private sealed class RoomForEverybody : IHomeCapacity
    {
        public int FreePlacesAtHome(SettlerId settler) => 1;
    }

    // Stands for the handler of history 017: it only keeps what arrives in phase 1.
    private sealed class RecordingHandler : ICommandHandler<GiveBirthCommand>
    {
        public List<GiveBirthCommand> Applied { get; } = [];

        public CommandResult Validate(in GiveBirthCommand command, in CommandContext context) =>
            new(IsValid: true, ReasonCode.None);

        public long Apply(in GiveBirthCommand command, in CommandContext context)
        {
            Applied.Add(command);
            return 0;
        }
    }

    private sealed class World
    {
        private const string Lifecycle = "lifecycle";

        private readonly SettlerTable _settlers = new();
        private readonly RecordingHandler _handler = new();
        private CommandQueue? _queue;
        private ICommandSink? _sink;

        public PregnancyTable Pregnancies { get; } = new();

        public IReadOnlyList<GiveBirthCommand> Births => _handler.Applied;

        // Born 25 natural years (1,461 / 4 days each) before the start of the game.
        public SettlerId Add(Sex sex) => _settlers.Add(new NewSettler(
            sex, Orientation.Heterosexual, new NameRef(NameList.Neutral, 0), new Ratio(-1_461 * 25, 4)));

        public (SettlerId Mother, SettlerId Father) Couple()
        {
            var (mother, father) = (Add(Sex.Female), Add(Sex.Male));
            Join(mother, father);
            return (mother, father);
        }

        public void Join(SettlerId one, SettlerId other)
        {
            _settlers.SetPartner(one, other);
            _settlers.SetPartner(other, one);
        }

        public void Die(SettlerId settler) =>
            _settlers.MarkDeceased(settler, new Death(new Ratio(0, 1), new Ratio(25, 1), 0));

        public bool IsWidowed(SettlerId settler) =>
            _settlers.IsAlive(settler) && !_settlers.IsAlive(_settlers.Get(settler).Partner);

        // A pregnancy that ended long before any close of these tests.
        public void Due(SettlerId mother, SettlerId father) =>
            Pregnancies.Start(mother, new Pregnancy(father, new Ratio(0, 1)));

        // A rate of 60 a year is a chance of exactly 1 on a whole day.
        public void Conceive(long completedSteps)
        {
            var definition = new LifecycleDefinition(
                [], default, default, [], null!, default, null!,
                new ConceptionRules(new Ratio(60, 1), new Ratio(274, 1), new Ratio(1, 2)),
                Table(16, 18, 35, 45), Table(16, 18, 50, 65), default, null!, null!, MortalityFreeUntilAgeYears: default);
            var conditions = new ConceptionConditions(
                Pregnancies, definition.Conception, new NoDeprivation(), new RoomForEverybody());
            var roll = new ConceptionRoll(
                new KeyedRandom(new WorldSeed(20_261_208)),
                RollPurposeRegistry.Validate([ConceptionRoll.PurposeId]));
            new ConceptionStep(_settlers, Pregnancies, Calendar, definition, conditions, roll)
                .Run(completedSteps, []);
        }

        // The daily step of the close, then phase 1 of the next step.
        public void Run(long completedSteps, params SettlerId[] drawnToDie)
        {
            new BirthEmitter(_settlers, Pregnancies, Calendar).Run(completedSteps, drawnToDie, Sink());
            _queue!.ApplyPending(completedSteps);
        }

        private ICommandSink Sink()
        {
            if (_sink is null)
            {
                var types = new CommandTypeRegistry();
                types.Register<GiveBirthCommand, SettlerTable>(
                    GiveBirthCommand.Declaration, GiveBirthCommand.CheckShape);
                _queue = new CommandQueue(types, new EmitterTable([Lifecycle], []));
                _queue.RegisterHandler(_handler);
                _sink = _queue.SinkForSystem(Lifecycle);
            }

            return _sink;
        }

        private static List<AgePoint> Table(long start, long full, long decline, long end) =>
        [
            new(new Ratio(start, 1), new Ratio(0, 1)),
            new(new Ratio(full, 1), new Ratio(1, 1)),
            new(new Ratio(decline, 1), new Ratio(1, 1)),
            new(new Ratio(end, 1), new Ratio(0, 1)),
        ];
    }
}
