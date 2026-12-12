using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Settlers.Needs;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Needs;

/// <summary>
/// Death by privation and what the life cycle reads from needs (story necesidades-012: CA-34, CA-35, CA-36,
/// CA-45, CA-92, and the privation part of CA-99 of the life cycle).
/// </summary>
public sealed class DeprivationDeathTests
{
    private const int Water = 0;
    private const int Food = 1;
    private const int Rest = 2;
    private const int Warmth = 3;
    private const int Shelter = 4;
    private const int StepsPerHour = 60;
    private const int WakeStep = 6 * StepsPerHour;
    private const int SleepStep = 22 * StepsPerHour;

    private static readonly SettlerId Settler = new(1);
    private static readonly Ratio OneMinute = new(1, StepsPerHour);

    // CA-34
    [Fact]
    public void Run_WaterExhaustedFromTheFirstStep_SendsTheDeathAtStep4321()
    {
        var world = new CountingWorld();

        world.Run(4_320, Levels(water: "0"));
        Assert.Empty(world.Sink.Sent);
        world.Run(1, Levels(water: "0"));

        Assert.Equal([(4_321L, Death(DeathCauses.WaterDeprivation))], world.Sink.Sent);
    }

    [Fact]
    public void Run_StillExhaustedAfterTheDeathWasSent_DoesNotSendItAgain()
    {
        var world = new CountingWorld();

        world.Run(4_400, Levels(water: "0"));

        Assert.Single(world.Sink.Sent);
    }

    // CA-35
    [Fact]
    public void Run_FoodExhausted_SendsTheDeathAtStep11521()
    {
        var world = new CountingWorld();

        world.Run(11_520, Levels(food: "0"));
        Assert.Empty(world.Sink.Sent);
        world.Run(1, Levels(food: "0"));

        Assert.Equal([(11_521L, Death(DeathCauses.FoodDeprivation))], world.Sink.Sent);
    }

    // CA-35: rest is not lethal.
    [Fact]
    public void Run_RestExhaustedFiveHundredHours_SendsNothing()
    {
        var world = new CountingWorld();

        world.Run(500 * StepsPerHour, Levels(rest: "0"));

        Assert.Empty(world.Sink.Sent);
    }

    [Fact]
    public void Run_ANeedJustAboveZero_IsNotExhausted()
    {
        var world = new CountingWorld();

        world.Run(4_321, Levels(water: "0.01"));

        Assert.Empty(world.Sink.Sent);
    }

    // CA-36
    [Fact]
    public void Run_WaterExhaustedDrunkAndExhaustedAgain_CountsFromZero()
    {
        var world = new CountingWorld();

        world.Run(2_400, Levels(water: "0"));
        world.Run(1, Levels(water: "48"));
        world.Run(4_321, Levels(water: "0"));

        Assert.Equal([(2_401L + 4_321, Death(DeathCauses.WaterDeprivation))], world.Sink.Sent);
    }

    [Fact]
    public void Run_OneNeedLeavingExhaustionWhileAnotherStays_RestartsOnlyThatOne()
    {
        var world = new CountingWorld();

        world.Run(2_400, Levels(water: "0", food: "0"));
        world.Run(4_321, Levels(water: "48", food: "0"));
        world.Run(4_800, Levels(water: "48", food: "0"));

        Assert.Equal([(11_521L, Death(DeathCauses.FoodDeprivation))], world.Sink.Sent);
    }

    [Theory]
    [InlineData("2", 121)]
    [InlineData("1.51", 91)]
    public void Run_TheLethalHoursOfTheData_SetTheStepOfTheDeath(string hours, long step)
    {
        var world = new CountingWorld(Needs(waterHours: hours));

        world.Run(200, Levels(water: "0"));

        Assert.Equal([(step, Death(DeathCauses.WaterDeprivation))], world.Sink.Sent);
    }

    // CA-45 and CA-92: warmth reaches 0 at step 1,909 with a place and at step 953 in the open air.
    [Theory]
    [InlineData(true, 6_229)]
    [InlineData(false, 5_273)]
    public void Run_WarmthWornOutWithoutWood_SendsTheDeath4320StepsLater(bool hasPlace, long step)
    {
        var world = new CountingWorld();
        var needs = Needs();
        var wear = new WarmthWear(needs, new FixedCold(new Ratio(3, 1)), OneMinute);
        var cold = wear.ColdOfTheDay(Settler);
        var levels = Levels();

        for (var done = 0; done < 7_000 && world.Sink.Sent.Count == 0; done++)
        {
            var ofTheDay = (WakeStep + done) % (24 * StepsPerHour);
            var asleep = ofTheDay >= SleepStep || ofTheDay < WakeStep;
            levels[Warmth] = wear.Worn(levels[Warmth], cold, hasPlace, asleep);
            world.Run(1, levels);
        }

        Assert.Equal([(step, Death(DeathCauses.HeatDeprivation))], world.Sink.Sent);
    }

    // CA-92: the lethal hours are hours of the world, whatever a step lasts; no calendar factor is involved.
    [Fact]
    public void Run_StepsOfTwoMinutes_SendTheDeathAfterTheSameHours()
    {
        var world = new CountingWorld(stepHours: new Ratio(1, 30));

        world.Run(3_000, Levels(water: "0"));

        Assert.Equal([(2_161L, Death(DeathCauses.WaterDeprivation))], world.Sink.Sent);
    }

    [Fact]
    public void Run_TwoNeedsDueAtTheSameStep_SendsOneDeathForTheOneDeclaredFirst()
    {
        var world = new CountingWorld();

        world.Run(4_321, Levels(water: "0", warmth: "0"));

        Assert.Equal([(4_321L, Death(DeathCauses.WaterDeprivation))], world.Sink.Sent);
    }

    [Fact]
    public void Run_SettlersInEitherOrder_LeaveTheSameDeathsAndHash()
    {
        var forwards = RunTwoSettlers(new SettlerId(1), new SettlerId(2));
        var backwards = RunTwoSettlers(new SettlerId(2), new SettlerId(1));

        Assert.Equal(forwards, backwards);
    }

    [Fact]
    public void Hash_DifferentExhaustedSteps_Differ()
    {
        var one = new CountingWorld();
        var two = new CountingWorld();

        one.Run(1, Levels(water: "0"));
        two.Run(2, Levels(water: "0"));

        Assert.NotEqual(one.Hash(), two.Hash());
    }

    // Only the exhausted settlers are kept.
    [Fact]
    public void Hash_ASettlerThatLeftExhaustion_EqualsThatOfAnEmptyCounter()
    {
        var world = new CountingWorld();

        world.Run(10, Levels(water: "0"));
        world.Run(1, Levels(water: "48"));

        Assert.Equal(new CountingWorld().Hash(), world.Hash());
    }

    [Fact]
    public void SettlerDied_ForAnyCause_ForgetsItsExhaustedSteps()
    {
        var world = new CountingWorld();
        world.Run(10, Levels(water: "0"));

        world.Deprivation.SettlerDied(Settler);

        Assert.Equal(new CountingWorld().Hash(), world.Hash());
    }

    [Fact]
    public void New_ALethalNeedWithoutACauseOfDeath_Throws()
    {
        var needs = Needs() with { Needs = [Level(0, "mana", lethalHours: "10")] };

        var error = Assert.Throws<ArgumentException>(() => new DeprivationDeath(needs, OneMinute));
        Assert.Contains("mana", error.Message, StringComparison.Ordinal);
    }

    // CA-99 of the life cycle, the privation part; the cause of a mod is story ciclo-de-vida-011.
    [Theory]
    [InlineData(Water, DeathCauses.WaterDeprivation)]
    [InlineData(Food, DeathCauses.FoodDeprivation)]
    [InlineData(Warmth, DeathCauses.HeatDeprivation)]
    public void Die_ASettlerOfTwentyPastTheLethalHours_DiesWithTheCauseOfThatNeed(int need, string cause)
    {
        var world = new LifeWorld();
        var settler = world.AddSettlerOfTwenty();
        var levels = Levels();
        levels[need] = Ratio.ParseDecimal("0");

        var steps = 0;
        while (world.Settlers.IsAlive(settler) && steps < 12_000)
        {
            steps++;
            world.Step(settler, levels, steps);
        }

        var record = world.Settlers.Get(settler);
        Assert.Equal(LifecycleState.Deceased, record.State);
        Assert.Equal(DeathCauses.CodeOf(cause), record.Death.CauseCode);
        Assert.Equal(20, record.Death.AgeYears.Numerator / record.Death.AgeYears.Denominator);
        Assert.Empty(world.Rejections);
    }

    // The life cycle reads rest too: F2 counts every need with a level.
    [Theory]
    [InlineData(Water, "15", true)]
    [InlineData(Water, "0", true)]
    [InlineData(Water, "15.01", false)]
    [InlineData(Food, "10", true)]
    [InlineData(Rest, "10", true)]
    [InlineData(Warmth, "10", true)]
    [InlineData(Shelter, "0", false)]
    public void IsInDeprivation_ANeedAtALevel_AnswersForDeprivedOrExhausted(int need, string level, bool expected)
    {
        var levels = Levels();
        levels[need] = Ratio.ParseDecimal(level);

        Assert.Equal(expected, Inputs(levels).IsInDeprivation(Settler));
    }

    [Fact]
    public void ExtraYearlyRisk_InTheMvp_IsZero()
    {
        Assert.Equal(Ratio.ParseDecimal("0"), Inputs(Levels()).ExtraYearlyRisk(Settler));
    }

    // CA-MON026-1: dying from the step that sends the death until the command is applied.
    [Fact]
    public void IsDying_IsTrueFromTheStepThatSendsTheDeath()
    {
        var world = new CountingWorld();
        for (var step = 0; step < 4_320; step++)
        {
            world.Deprivation.Run(Settler, Levels(water: "0"), world.Sink);
        }

        Assert.False(world.Deprivation.IsDying(Settler));
        world.Deprivation.Run(Settler, Levels(water: "0"), world.Sink);

        Assert.True(world.Deprivation.IsDying(Settler));
        world.Deprivation.SettlerDied(Settler);
        Assert.False(world.Deprivation.IsDying(Settler));
    }

    [Fact]
    public void EffectiveHealth_IsReadFromItsSource()
    {
        Assert.Equal(new Ratio(63, 2), Inputs(Levels()).EffectiveHealth(Settler));
    }

    private static HealthInputs Inputs(Ratio[] levels)
    {
        var source = new FixedSettler(levels, new Ratio(63, 2));
        return new HealthInputs(Needs(), source, source, AbsentExtraDeathRisk.Instance);
    }

    private static (string Deaths, ulong Hash) RunTwoSettlers(SettlerId first, SettlerId second)
    {
        var world = new CountingWorld();
        for (var step = 0; step < 4_321; step++)
        {
            world.Deprivation.Run(first, Levels(water: "0"), world.Sink);
            world.Deprivation.Run(second, Levels(water: "0"), world.Sink);
        }

        var deaths = world.Sink.Sent.ConvertAll(static sent => sent.Command.ToString());
        deaths.Sort(StringComparer.Ordinal);
        return (string.Join(';', deaths), world.Hash());
    }

    private static DieCommand Death(string cause) => new(Settler, DeathCauses.CodeOf(cause));

    private static Ratio[] Levels(
        string water = "100", string food = "100", string rest = "100", string warmth = "100") =>
    [
        Ratio.ParseDecimal(water),
        Ratio.ParseDecimal(food),
        Ratio.ParseDecimal(rest),
        Ratio.ParseDecimal(warmth),
        default,
    ];

    private static NeedDefinition Level(int id, string textId, string? lethalHours) => new(
        id,
        textId,
        NeedKind.Level,
        WearPerHour: Ratio.ParseDecimal("4"),
        ServiceThreshold: Ratio.ParseDecimal("90"),
        UrgentThreshold: Ratio.ParseDecimal("30"),
        ShortageThreshold: Ratio.ParseDecimal("15"),
        ShortageFactor: Ratio.ParseDecimal("0.6"),
        LethalExhaustedHours: lethalHours is null ? null : Ratio.ParseDecimal(lethalHours),
        new NeedSource(NeedSourceKind.None, string.Empty),
        ServiceDurationHours: default);

    private static NeedsDefinition Needs(string waterHours = "72") => new(
        [
            Level(Water, "water", waterHours),
            Level(Food, "food", "192"),
            Level(Rest, "rest", lethalHours: null),
            Level(Warmth, "warmth", "72"),
            new NeedDefinition(
                Shelter, "shelter", NeedKind.Condition, default, default, default, default, default, null,
                new NeedSource(NeedSourceKind.None, string.Empty), default),
        ],
        InitialLevel: Ratio.ParseDecimal("100"),
        RestRecoveryPerHour: Ratio.ParseDecimal("12.5"),
        WorkdayMaxHours: Ratio.ParseDecimal("10"),
        WorkdayDefaultStartSecond: 0,
        WorkdayDefaultEndSecond: 0,
        MealFractionBeforeBreak: Ratio.ParseDecimal("0.5625"),
        ChildConsumptionFactor: Ratio.ParseDecimal("0.5"),
        ComfortTemperatureCelsius: Ratio.ParseDecimal("10"),
        WarmthWearPerDegreeHour: Ratio.ParseDecimal("0.6"),
        ShelterlessWarmthFactor: Ratio.ParseDecimal("1.5"));

    // Keeps what is sent with the step it was sent in, without applying it.
    private sealed class RecordingSink : ICommandSink
    {
        public long Step { get; set; }

        public List<(long Step, object Command)> Sent { get; } = [];

        public CommandTicket Emit<TCommand>(in TCommand command)
            where TCommand : struct
        {
            Sent.Add((Step, command));
            return default;
        }
    }

    private sealed class CountingWorld(NeedsDefinition? needs = null, Ratio? stepHours = null)
    {
        public DeprivationDeath Deprivation { get; } = new(needs ?? Needs(), stepHours ?? OneMinute);

        public RecordingSink Sink { get; } = new();

        public void Run(long steps, Ratio[] levels)
        {
            for (var step = 0L; step < steps; step++)
            {
                Sink.Step++;
                Deprivation.Run(Settler, levels, Sink);
            }
        }

        public ulong Hash() => new StateHasher([Deprivation]).Compute().Total;
    }

    // The queue and the death handler wired as the game wires them: phase 1 applies, then phase 2 counts.
    private sealed class LifeWorld
    {
        private const string NeedsSystem = "settlers.needs";

        // Twenty natural years before the start of the game.
        private static readonly Ratio BirthCounter = new(-7_305, 1);

        private readonly CommandQueue _queue;
        private readonly ICommandSink _sink;
        private readonly DeprivationDeath _deprivation = new(Needs(), OneMinute);

        public LifeWorld()
        {
            var types = new CommandTypeRegistry();
            types.Register<DieCommand, SettlerTable>(DieCommand.Declaration, DieCommand.CheckShape);
            _queue = new CommandQueue(types, new EmitterTable([NeedsSystem], []));
            var calendar = new Calendar(worldStepSeconds: 60, daysPerSeason: 15, startSecondOfDay: 0);
            _queue.RegisterHandler(new DieHandler(Settlers, calendar, _deprivation));
            _sink = _queue.SinkForSystem(NeedsSystem);
        }

        public SettlerTable Settlers { get; } = new();

        public IReadOnlyList<RejectionCount> Rejections => _queue.Rejections.Entries();

        public SettlerId AddSettlerOfTwenty() => Settlers.Add(new NewSettler(
            Sex.Female, Orientation.Heterosexual, new NameRef(NameList.Female, 0), BirthCounter));

        public void Step(SettlerId settler, Ratio[] levels, long step)
        {
            _queue.ApplyPending(step);
            if (Settlers.IsAlive(settler))
            {
                _deprivation.Run(settler, levels, _sink);
            }
        }
    }

    private sealed class FixedCold(Ratio celsius) : IHomeColdSource
    {
        public Ratio HomeMinimumCelsiusOf(SettlerId settler) => celsius;
    }

    private sealed class FixedSettler(Ratio[] levels, Ratio health) : INeedLevelSource, IEffectiveHealthSource
    {
        public ReadOnlySpan<Ratio> LevelsOf(SettlerId settler) => levels;

        public Ratio EffectiveHealthOf(SettlerId settler) => health;
    }
}
