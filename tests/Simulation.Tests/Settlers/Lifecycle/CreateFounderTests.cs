using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Settlers.Lifecycle;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Lifecycle;

public class CreateFounderTests
{
    private const ulong Seed = 1;
    private const int Founders = 12;
    private const string FirstEmitter = "first";
    private const string SecondEmitter = "second";
    private const string ModEmitter = "some_mod";

    private static readonly RollPurposeRegistry Registry = RollPurposeRegistry.Validate(LifecycleRollPurposes.TextIds);

    private static readonly SettlerNames Names = new(
        ["Ana", "Rosa", "Lucia"], ["Juan", "Pedro", "Luis", "Mateo"], ["Sol", "Alba", "Rio", "Luna", "Mar"]);

    [Fact]
    public void CreateFounder_AgedThirty_IsBornTenThousandNineHundredAndFiftySevenAndAHalfDaysBeforeTheStart()
    {
        var game = new Game();

        game.Create(Years(30));

        Assert.Equal(new Ratio(-21_915, 2), game.Settlers.Get(new SettlerId(1)).BirthCounter);
    }

    [Theory]
    [InlineData(0, 1, 0, 1)]
    [InlineData(1, 1, -1461, 4)]
    [InlineData(33, 2, -48213, 8)]
    public void CreateFounder_AnyAge_CountsMeanNaturalYearsBack(
        long years, long yearsDenominator, long days, long daysDenominator)
    {
        var game = new Game();

        game.Create(new Ratio(years, yearsDenominator));

        Assert.Equal(new Ratio(days, daysDenominator), game.Settlers.Get(new SettlerId(1)).BirthCounter);
    }

    [Fact]
    public void CreateFounder_Applied_IsAliveWithoutParentsOrPartner()
    {
        var game = new Game();

        game.Create(Years(30));

        var founder = game.Settlers.Get(new SettlerId(1));
        Assert.Equal(LifecycleState.Alive, founder.State);
        Assert.Equal(default, founder.Mother);
        Assert.Equal(default, founder.Father);
        Assert.Equal(default, founder.Partner);
        Assert.Equal(1, game.Settlers.AliveCount);
    }

    [Fact]
    public void CreateFounder_TraitsComeFromTheRollsKeyedByTheNewId()
    {
        var game = new Game();
        var random = new KeyedRandom(new WorldSeed(Seed));
        var purposes = new LifecycleRollPurposes(Registry);

        for (var founder = 0; founder < 60; founder++)
        {
            game.Create(Years(30));
        }

        for (var id = 1L; id <= 60; id++)
        {
            var record = game.Settlers.Get(new SettlerId(id));
            var sex = random.Chance(new RollKey(purposes.ForSex, (ulong)id), 1, 2) ? Sex.Female : Sex.Male;
            // Three equal weights, in the order heterosexual, homosexual, bisexual.
            var orientation = (Orientation)random.Below(new RollKey(purposes.ForOrientation, (ulong)id), 3);
            var (list, size) = NameListOf(sex, orientation);
            var index = (int)random.Below(new RollKey(purposes.ForName, (ulong)id), (ulong)size);

            Assert.Equal(sex, record.Sex);
            Assert.Equal(orientation, record.Orientation);
            Assert.Equal(new NameRef(list, index), record.Name);
        }
    }

    [Fact]
    public void CreateFounder_Applied_ReturnsTheIdOfTheNewSettler()
    {
        var settlers = new SettlerTable();
        var handler = HandlerFor(settlers);
        var command = new CreateFounderCommand(Years(30));
        var context = default(CommandContext);

        Assert.True(handler.Validate(in command, in context).IsValid);
        var first = handler.Apply(in command, in context);
        var second = handler.Apply(in command, in context);

        Assert.Equal((1L, 2L), (first, second));
        Assert.Equal(2, settlers.Count);
    }

    [Fact]
    public void CreateFounder_TwelveSentInAnyCallOrder_GivesTheSameSheetsByCommandOrder()
    {
        var firstEmitterFirst = new Game();
        var secondEmitterFirst = new Game();

        firstEmitterFirst.Emit(FirstEmitter, 16, 6);
        firstEmitterFirst.Emit(SecondEmitter, 30, 6);
        firstEmitterFirst.Apply();
        secondEmitterFirst.Emit(SecondEmitter, 30, 6);
        secondEmitterFirst.Emit(FirstEmitter, 16, 6);
        secondEmitterFirst.Apply();

        var sheets = firstEmitterFirst.Sheets();
        Assert.Equal(sheets, secondEmitterFirst.Sheets());
        Assert.Equal(Enumerable.Range(1, Founders).Select(id => (long)id), sheets.Select(sheet => sheet.Id.Value));
        // The first emitter in ordinal order applies first, so its youngest founder is id 1.
        Assert.Equal(new Ratio(-5844, 1), sheets[0].BirthCounter);
        Assert.All(sheets, sheet => Assert.Equal(default, sheet.Partner));
    }

    [Fact]
    public void CreateFounder_NegativeAge_CannotEvenBeBuilt()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CreateFounderCommand(new Ratio(-1, 1000)));
    }

    [Fact]
    public void Declaration_IsAGeneralCommandThatOnlySystemsSend()
    {
        var declaration = CreateFounderCommand.Declaration;

        Assert.Equal("lifecycle.create_founder", declaration.TextId);
        Assert.Equal(1, declaration.Version);
        Assert.Equal(ApplyStage.General, declaration.Stage);
        Assert.Equal([CommandOrigin.System], declaration.Origins);
    }

    [Fact]
    public void CreateFounder_SentByAMod_IsNotAccepted()
    {
        var game = new Game();

        Assert.Throws<ArgumentException>(
            () => game.Queue.SinkForMod(ModEmitter).Emit(new CreateFounderCommand(Years(30))));
    }

    private static Ratio Years(long years) => new(years, 1);

    private static (NameList List, int Size) NameListOf(Sex sex, Orientation orientation) =>
        orientation != Orientation.Heterosexual ? (NameList.Neutral, Names.Neutral.Count)
        : sex == Sex.Female ? (NameList.Female, Names.Female.Count)
        : (NameList.Male, Names.Male.Count);

    private static CreateFounderHandler HandlerFor(SettlerTable settlers) =>
        new(
            settlers,
            new SettlerTraitsRoller(
                new KeyedRandom(new WorldSeed(Seed)), new LifecycleRollPurposes(Registry), Definition(), Names));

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

    private sealed class Game
    {
        public Game()
        {
            var types = new CommandTypeRegistry();
            types.Register<CreateFounderCommand, SettlerTable>(
                CreateFounderCommand.Declaration, (in CreateFounderCommand _) => null);
            Queue = new CommandQueue(types, new EmitterTable([FirstEmitter, SecondEmitter], [ModEmitter]));
            Queue.RegisterHandler(HandlerFor(Settlers));
        }

        public SettlerTable Settlers { get; } = new();

        public CommandQueue Queue { get; }

        public void Create(Ratio ageYears)
        {
            Queue.SinkForSystem(FirstEmitter).Emit(new CreateFounderCommand(ageYears));
            Apply();
        }

        public void Emit(string emitter, long youngestAgeYears, int count)
        {
            var sink = Queue.SinkForSystem(emitter);
            for (var older = 0; older < count; older++)
            {
                sink.Emit(new CreateFounderCommand(Years(youngestAgeYears + older)));
            }
        }

        // Step 0: the creation of a game applies without stepping (ADR-0024 D2).
        public void Apply() => Queue.ApplyPending(0);

        public List<SettlerRecord> Sheets() =>
            Enumerable.Range(1, Settlers.Count).Select(id => Settlers.Get(new SettlerId(id))).ToList();
    }
}
