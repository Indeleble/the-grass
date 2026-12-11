using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Settlers.Needs;
using TheGrass.Simulation.Tests.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Needs;

/// <summary>
/// Player orders, saving and mods (story necesidades-015: CA-47, CA-61, CA-78, round trip, determinism and cost).
/// The values are those of data/; everything outside needs is a double.
/// </summary>
public sealed class NeedsSavableStateTests
{
    private const int Water = 0;
    private const int Food = 1;
    private const int Warmth = 3;
    private const int StepSeconds = 60;

    private static readonly ContentSet Content = DataFolderTests.LoadBaseGame();
    private static readonly NeedsDefinition Needs = Typed<NeedsDefinition>(NeedsDefinitionValidator.NeedsName);
    private static readonly ScheduleDefinition Schedule =
        Typed<ScheduleDefinition>(NeedsDefinitionValidator.ScheduleName);

    private static readonly NeedsRules Data = new(Needs, Schedule);

    [Fact]
    public void ImportState_OfASavedColony_GivesTheSameStateBytesAndHash()
    {
        var saved = PlayedColony(settlers: 3);

        var loaded = Load(saved, Data);

        Assert.Equal(Bytes(saved), Bytes(loaded.State));
        Assert.Equal(Hash(saved), Hash(loaded.State));
    }

    [Fact]
    public void ImportState_ThenTheSameSteps_StaysEqualToTheGameThatNeverStopped()
    {
        var original = new Colony();
        original.State.StartNewGame();
        original.Populate(3);
        original.Play();
        var loaded = Load(original.State, Data);
        loaded.CopyWorldOf(original);

        original.Step(secondOfDay: At(12, 1));
        loaded.Step(secondOfDay: At(12, 1));

        Assert.Equal(Bytes(original.State), Bytes(loaded.State));
    }

    [Fact]
    public void ExportState_OfTwoEqualGames_GivesTheSameBytes()
    {
        Assert.Equal(Export(PlayedColony(settlers: 3)), Export(PlayedColony(settlers: 3)));
    }

    [Fact]
    public void CaptureForSave_ThenAnotherStep_KeepsTheBytesOfTheCapture()
    {
        var colony = new Colony();
        colony.State.StartNewGame();
        colony.Populate(2);
        colony.Play();
        var expected = Export(colony.State);

        var snapshot = colony.State.CaptureForSave(new SnapshotArena());
        colony.Step(secondOfDay: At(12, 1));

        var writer = new CanonicalWriter();
        snapshot.ExportState(writer);
        Assert.Equal(expected, writer.WrittenBytes.ToArray());
    }

    [Fact]
    public void ExportState_GrowsLinearlyWithTheSettlers()
    {
        var small = Export(PlayedColony(settlers: 12)).Length;
        var middle = Export(PlayedColony(settlers: 24)).Length;
        var large = Export(PlayedColony(settlers: 36)).Length;

        // Every settler past the two housed adds the same bytes, so equal increments of settlers add equal bytes.
        Assert.InRange((large - middle) - (middle - small), -64, 64);
    }

    [Fact]
    public void ImportState_WithAScheduleThresholdsAndWorkdayChangedByAMod_TheSavedOnesRule()
    {
        var saved = PlayedColony(settlers: 2);

        var loaded = Load(saved, ChangedByAMod());

        var rules = loaded.State.Rules;
        Assert.Equal(Needs.Needs[Water].ServiceThreshold, rules.Needs.Needs[Water].ServiceThreshold);
        Assert.Equal(Needs.Needs[Food].UrgentThreshold, rules.Needs.Needs[Food].UrgentThreshold);
        Assert.Equal(Needs.WorkdayDefaultStartSecond, rules.Needs.WorkdayDefaultStartSecond);
        Assert.Equal(Needs.WorkdayMaxHours, rules.Needs.WorkdayMaxHours);
        Assert.Equal(
            Schedule.Slots.Select(slot => (slot.TextId, slot.StartSecond, slot.EndSecond, slot.Activity)),
            rules.Schedule.Slots.Select(slot => (slot.TextId, slot.StartSecond, slot.EndSecond, slot.Activity)));
        Assert.Equal(
            Schedule.Slots.SelectMany(slot => slot.Covers), rules.Schedule.Slots.SelectMany(slot => slot.Covers));
    }

    [Fact]
    public void ImportState_WithAConfiguredWorkday_TheBuildingKeepsItsSchedule()
    {
        var saved = PlayedColony(settlers: 2);

        var loaded = Load(saved, ChangedByAMod());

        var expected = saved.Parts.Workdays.ScheduleFor(5);
        var actual = loaded.State.Parts.Workdays.ScheduleFor(5);
        Assert.Equal(
            expected.Slots.Select(slot => (slot.StartSecond, slot.EndSecond)),
            actual.Slots.Select(slot => (slot.StartSecond, slot.EndSecond)));

        // The one asked for the next day is still pending, and rules once the day changes.
        saved.Parts.Workdays.StartNewDay();
        loaded.State.Parts.Workdays.StartNewDay();
        Assert.Equal(
            saved.Parts.Workdays.ScheduleFor(6).Slots.Select(slot => slot.StartSecond),
            loaded.State.Parts.Workdays.ScheduleFor(6).Slots.Select(slot => slot.StartSecond));
    }

    [Fact]
    public void StartNewGame_WithDataChangedByAMod_UsesTheNewValues()
    {
        var colony = new Colony(ChangedByAMod());

        colony.State.StartNewGame();

        Assert.Equal(new Ratio(55, 1), colony.State.Rules.Needs.Needs[Water].ServiceThreshold);
    }

    [Fact]
    public void ImportState_WithTheNeedsDeclaredInAnotherOrder_FollowsTheirTextIds()
    {
        var saved = PlayedColony(settlers: 2);
        var needs = Needs.Needs.ToArray();
        (needs[Water], needs[Food]) = (needs[Food] with { Id = Water }, needs[Water] with { Id = Food });

        var loaded = Load(saved, Data with { Needs = Needs with { Needs = needs } });

        var before = saved.Parts.Levels.LevelsOf(new SettlerId(1));
        var after = loaded.State.Parts.Levels.LevelsOf(new SettlerId(1));
        Assert.Equal(before[Food], after[Water]);
        Assert.Equal(before[Water], after[Food]);
        Assert.Equal(
            Mirrored(saved.Parts.Sources.PlaceOf(new SettlerId(1))?.NeedId),
            loaded.State.Parts.Sources.PlaceOf(new SettlerId(1))?.NeedId);

        static int? Mirrored(int? need) => need == Water ? Food : need == Food ? Water : need;
    }

    [Fact]
    public void ImportState_WithANeedAddedByAMod_GivesItTheInitialLevel()
    {
        var saved = PlayedColony(settlers: 2);

        var loaded = Load(saved, Data with { Needs = WithSalt() });

        var levels = loaded.State.Parts.Levels.LevelsOf(new SettlerId(2));
        Assert.Equal(Needs.Needs.Count + 1, levels.Length);
        Assert.Equal(Needs.InitialLevel, levels[Needs.Needs.Count]);
    }

    [Fact]
    public void ImportState_WithASavedNeedThatTheDataNoLongerHas_FailsNamingIt()
    {
        var saved = PlayedColony(settlers: 2);
        var without = Needs with { Needs = [.. Needs.Needs.Where(need => need.Id != Warmth)] };

        var error = Assert.Throws<InvalidDataException>(() => Load(saved, Data with { Needs = without }));

        Assert.Contains("warmth", error.Message);
    }

    [Fact]
    public void ImportState_OfAVersionFromTheFuture_Fails()
    {
        var colony = new Colony();

        Assert.Throws<InvalidDataException>(
            () => colony.State.ImportState(new CanonicalReader(Array.Empty<byte>()), 2, new LoadContext()));
    }

    // CA-47. The rules for needs and fuels of a mod are those of the base ones: they come from the definition.
    [Fact]
    public void ANeedOfAModWithItsOwnResource_IsServedByTheSameRules()
    {
        var colony = new Colony(Data with { Needs = WithSalt() });
        colony.State.StartNewGame();
        colony.Populate(1);
        var salt = Needs.Needs.Count;
        colony.State.Parts.Levels.LevelsOf(new SettlerId(1))[salt] = new Ratio(20, 1);

        colony.Step(secondOfDay: At(8));

        Assert.Equal(salt, colony.State.Parts.Sources.PlaceOf(new SettlerId(1))?.NeedId);
    }

    [Fact]
    public void AFuelOfAMod_CoversWarmthWithItsPoints()
    {
        var coal = new FuelDefinition("mod:coal", new Ratio(12_000, 1));
        var needs = Needs with { Burning = Needs.Burning with { Fuels = [.. Needs.Burning.Fuels, coal] } };
        var burning = new FuelBurning(needs, new FlowScale(new Ratio(1, 1)), new World());
        var cold = new WarmthStatus(new Ratio(40, 1), new Ratio(0, 1));

        var burnt = burning.NaturalAmount(coal, cold);

        Assert.Equal(new Ratio(5, 1_000), burnt);
        Assert.Equal(new Ratio(100, 1), burning.Burnt(coal, cold, burnt).Level);
    }

    // CA-61: no order sends a settler to eat, drink, sleep or warm up, or changes places or stocks.
    [Fact]
    public void TheOnlyOrderOfNeedsIsTheWorkdayOfABuilding()
    {
        var commands = typeof(NeedsSavableState).Assembly.GetTypes()
            .Where(type => type.Namespace == typeof(NeedsSavableState).Namespace)
            .Where(type => type.GetInterfaces().Any(
                face => face.IsGenericType && face.GetGenericTypeDefinition() == typeof(ICommand<>)))
            .Select(type => type.Name);

        Assert.Equal([nameof(SetWorkdayCommand)], commands);
    }

    private static NeedsRules ChangedByAMod()
    {
        var needs = Needs.Needs.ToArray();
        needs[Water] = needs[Water] with { ServiceThreshold = new Ratio(55, 1) };
        needs[Food] = needs[Food] with { UrgentThreshold = new Ratio(11, 1) };
        var slots = Schedule.Slots.Select(slot => slot.TextId switch
        {
            "morning" => slot with { EndSecond = slot.EndSecond + 1_800 },
            "work_morning" => slot with { StartSecond = slot.StartSecond + 1_800 },
            _ => slot,
        });
        var changed = Needs with
        {
            Needs = needs,
            WorkdayDefaultStartSecond = Needs.WorkdayDefaultStartSecond + 3_600,
            WorkdayMaxHours = new Ratio(14, 1),
        };
        return new NeedsRules(changed, new ScheduleDefinition([.. slots]));
    }

    private static NeedsDefinition WithSalt()
    {
        var salt = Needs.Needs[Food] with
        {
            Id = Needs.Needs.Count,
            TextId = "mod:salt",
            Source = new NeedSource(NeedSourceKind.ResourceTag, "mod:salt"),
            LethalExhaustedHours = null,
            ScalesWithAge = false,
        };
        return Needs with { Needs = [.. Needs.Needs, salt] };
    }

    private static NeedsSavableState PlayedColony(int settlers)
    {
        var colony = new Colony();
        colony.State.StartNewGame();
        colony.Populate(settlers);
        colony.Play();
        return colony.State;
    }

    private static Colony Load(NeedsSavableState saved, NeedsRules data)
    {
        var colony = new Colony(data);
        var reader = new CanonicalReader(Export(saved));
        colony.State.ImportState(reader, saved.StateVersion, new LoadContext());
        colony.State.RebuildDerived(new LoadContext());
        return colony;
    }

    private static byte[] Bytes(NeedsSavableState state)
    {
        var writer = new CanonicalWriter();
        state.WriteState(writer);
        return writer.WrittenBytes.ToArray();
    }

    private static ulong Hash(NeedsSavableState state)
    {
        var writer = new CanonicalWriter();
        state.WriteState(writer);
        return writer.ComputeHash();
    }

    private static byte[] Export(NeedsSavableState state)
    {
        var writer = new CanonicalWriter();
        ((ISavableState)state).ExportState(writer);
        return writer.WrittenBytes.ToArray();
    }

    private static int At(int hour, int minute = 0) => (hour * 3_600) + (minute * StepSeconds);

    private static T Typed<T>(string name) => ((IContentTable<T>)Content.Tables[name]).Get(0);

    private sealed class LoadContext : ILoadContext
    {
        public SaveHeader Header => throw new NotSupportedException();

        public int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds) =>
            throw new NotSupportedException();
    }

    // The needs of a colony wired to doubles of everything else.
    private sealed class Colony
    {
        private readonly World _world = new();
        private int _settlers;

        public Colony(NeedsRules? data = null) => State = new NeedsSavableState(data ?? Data, Build);

        public NeedsSavableState State { get; }

        public void Populate(int settlers)
        {
            _settlers = settlers;
            for (var id = 1; id <= settlers; id++)
            {
                State.Parts.Levels.Add(new SettlerId(id));
            }
        }

        // The reservations and the settlers are state of other systems, which their own sections would load.
        public void CopyWorldOf(Colony other)
        {
            _settlers = other._settlers;
            foreach (var (key, value) in other._world.Reserved)
            {
                _world.Reserved[key] = value;
            }
        }

        // Leaves something in every table of needs.
        public void Play()
        {
            for (var id = 1; id <= _settlers; id++)
            {
                var levels = State.Parts.Levels.LevelsOf(new SettlerId(id));
                levels[Water] = new Ratio(id % 3 == 1 ? 20 : 100, 1);
                levels[Food] = new Ratio(id % 3 == 2 ? 20 : 100, 1);
                if (id % 3 == 0)
                {
                    levels[Water] = new Ratio(0, 1);
                    levels[2] = new Ratio(0, 1);
                }
            }

            State.Parts.Workdays.Request(5, new Workday(25_200, 57_600));
            State.Parts.Workdays.StartNewDay();
            State.Parts.Workdays.Request(6, new Workday(28_800, 61_200));
            State.Parts.Shelter.Run([.. Enumerable.Range(1, _settlers).Select(id => new SettlerId(id))]);
            Step(At(12));
            Step(At(12, 0) + StepSeconds);
        }

        public void Step(int secondOfDay)
        {
            var parts = State.Parts;
            var day = new SettlerDay(parts.Workdays.ScheduleFor(null), HasPost: false);
            for (var id = 1; id <= _settlers; id++)
            {
                var settler = new SettlerId(id);
                var levels = parts.Levels.LevelsOf(settler);
                parts.Decision.Run(settler, secondOfDay, day, levels);
                parts.Death.Run(settler, levels, _world);
                parts.Alerts.Observe(settler, levels);
            }

            parts.Sources.SendReservations();
            parts.Water.SendWithdrawals(parts.Sources);
            parts.Alerts.Publish(_world);
        }

        private NeedsParts Build(NeedsRules rules)
        {
            var scale = new FlowScale(new Ratio(1, 1));
            var stepHours = new Ratio(1, 60);
            var water = new WaterExtraction(rules.Needs, new WaterPorts(_world, _world, _world));
            var service = new NeedService(rules.Needs, scale, water, stepHours);
            var burning = new FuelBurning(rules.Needs, scale, _world);
            var sources = new SourceSelection(
                rules.Needs, new ServiceAmounts(service, burning, scale), _world, _world);
            var rest = new ExhaustedRest(rules.Needs);
            var decision = new ServiceDecision(
                rules.Needs, rules.Schedule,
                new ServiceDecisionPorts(service, burning, _world, sources, rest), StepSeconds);
            return new NeedsParts(
                new NeedLevels(rules.Needs), rest, decision, sources, water, new ShelterAssignment(_world),
                new DeprivationDeath(rules.Needs, stepHours), new NeedAlerts(rules.Needs, sources),
                new DayScheduleBook(new WorkdayDerivation(rules.Schedule, rules.Needs, StepSeconds)));
        }
    }

    private sealed class World : INeedSources, INeedReservations, ISettlerMovement, IWaterSource,
        IHomeCellSource, IServiceSupply, IFuelBurnSupply, IHousingPlaces, ICommandSink, INeedAlertSink
    {
        private static readonly SupplyPoint[] Wells = [new(10, Water: WaterState.Wet)];
        private static readonly SupplyPoint[] Stores = [new(20, Free: new Ratio(1_000, 1))];
        private static readonly Dwelling[] Houses = [new(1, 2)];

        public Dictionary<(SettlerId, int), StockReservation> Reserved { get; } = [];

        ReadOnlySpan<Dwelling> IHousingPlaces.Dwellings => Houses;

        public ReadOnlySpan<SupplyPoint> CandidatesFor(SettlerId settler, int needId) =>
            needId == NeedsSavableStateTests.Water ? Wells : Stores;

        public bool TryGetCost(in CostOrigin origin, int needId, long sourceId, out long costMs)
        {
            costMs = sourceId;
            return true;
        }

        public ReadOnlySpan<long> MealPlacesOf(SettlerId settler) => [];

        public bool TryGetCostFromPost(SettlerId settler, long building, out long costMs)
        {
            costMs = 0;
            return false;
        }

        public void Reserve(in StockReservation reservation) =>
            Reserved[(reservation.Settler, reservation.NeedId)] = reservation;

        public void Release(SettlerId settler)
        {
            foreach (var key in Reserved.Keys.Where(key => key.Item1 == settler).ToArray())
            {
                Reserved.Remove(key);
            }
        }

        public bool TryGetReserved(SettlerId settler, int needId, out StockReservation reservation) =>
            Reserved.TryGetValue((settler, needId), out reservation);

        public void HeadTo(SettlerId settler, Destination destination)
        {
        }

        public bool HasArrived(SettlerId settler, Destination destination) => true;

        public void Withdraw(in WaterWithdrawal withdrawal)
        {
        }

        public void Deposit(long cell, long units)
        {
        }

        public long HomeCellOf(SettlerId settler) => settler.Value * 100;

        public void Consume(in NeedConsumption consumption)
        {
        }

        public void Burn(in FuelBurn burn)
        {
        }

        public CommandTicket Emit<TCommand>(in TCommand command)
            where TCommand : struct => default;

        public void Appear(in NeedAlertKey key, ReadOnlySpan<SettlerId> settlers, bool lacksWater)
        {
        }

        public void Resolve(in NeedAlertKey key)
        {
        }
    }
}
