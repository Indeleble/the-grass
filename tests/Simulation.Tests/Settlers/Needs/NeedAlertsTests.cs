using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Settlers.Needs;
using TheGrass.Simulation.Tests.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Needs;

/// <summary>
/// The shortage alerts of needs through a harness of the alerts system, which does not exist yet
/// (story necesidades-013: CA-37, CA-38, CA-75, CA-81).
/// </summary>
public sealed class NeedAlertsTests
{
    private const int Water = 0;
    private const int Food = 1;
    private const int Rest = 2;
    private const int Warmth = 3;

    private static readonly ContentSet Content = DataFolderTests.LoadBaseGame();

    private static NeedsDefinition Needs =>
        ((IContentTable<NeedsDefinition>)Content.Tables[NeedsDefinitionValidator.NeedsName]).Get(0);

    [Fact]
    public void BaseData_AlertTypes_AreACriticalShortageAndAnInformativeOutOfStock()
    {
        Assert.Equal(new NeedAlertType("settler_shortage", NeedAlertSeverity.Critical), Needs.AlertTypes.Shortage);
        Assert.Equal(new NeedAlertType("out_of_stock", NeedAlertSeverity.Informative), Needs.AlertTypes.OutOfStock);
    }

    // CA-37: 2 points of food per hour take 451/30 to exactly 15 in a step of 60 s.
    [Fact]
    public void Ca37_FoodReachingTheShortageThreshold_RaisesACriticalAlertThatPauses()
    {
        var world = new World();
        world.Levels(1, food: new Ratio(451, 30));
        world.Step();
        Assert.Empty(world.Alerts.Of(NeedAlertKind.Shortage));

        world.Levels(1, food: Number("15"));
        world.Step();

        var alert = Assert.Single(world.Alerts.Of(NeedAlertKind.Shortage));
        Assert.Equal(new NeedAlertKey(NeedAlertKind.Shortage, Food), alert.Key);
        Assert.True(alert.Active);
        Assert.Equal([1], alert.Settlers);
        Assert.Equal(1, world.Alerts.Pauses);
    }

    [Fact]
    public void Ca37_ASecondSettlerInShortage_UpdatesTheAlertWithoutAnotherPause()
    {
        var world = new World();
        world.Levels(2, food: Number("15"));
        world.Step();

        world.Levels(1, food: Number("0"));
        world.Step();

        var alert = Assert.Single(world.Alerts.Of(NeedAlertKind.Shortage));
        Assert.Equal([1, 2], alert.Settlers);
        Assert.Equal(1, world.Alerts.Pauses);
    }

    [Fact]
    public void Ca37_WhenEverySettlerIsAboveTheThreshold_TheAlertIsResolvedAndComesBackWithoutPause()
    {
        var world = new World();
        world.Levels(1, food: Number("15"));
        world.Levels(2, food: Number("10"));
        world.Step();

        world.Levels(1, food: new Ratio(451, 30));
        world.Step();
        Assert.Equal([2], Assert.Single(world.Alerts.Of(NeedAlertKind.Shortage)).Settlers);

        world.Levels(2, food: Number("16"));
        world.Step();
        Assert.False(Assert.Single(world.Alerts.Of(NeedAlertKind.Shortage)).Active);

        world.Levels(2, food: Number("15"));
        world.Step();
        Assert.True(Assert.Single(world.Alerts.Of(NeedAlertKind.Shortage)).Active);
        Assert.Equal(1, world.Alerts.Pauses);
    }

    [Fact]
    public void Ca37_NothingNewAmongTheSettlers_PublishesNothing()
    {
        var world = new World();
        world.Levels(1, food: Number("15"));
        world.Step();
        var published = world.Alerts.Log.Count;

        world.Levels(1, food: Number("14"));
        world.Step();

        Assert.Equal(published, world.Alerts.Log.Count);
    }

    [Theory]
    [InlineData(Water)]
    [InlineData(Food)]
    [InlineData(Rest)]
    [InlineData(Warmth)]
    public void EveryNeedWithALevel_HasItsOwnShortage(int need)
    {
        var world = new World();
        world.Level(1, need, Number("15"));
        world.Step();

        Assert.Equal(need, Assert.Single(world.Alerts.Of(NeedAlertKind.Shortage)).Key.NeedId);
    }

    [Theory]
    [InlineData(Food)]
    [InlineData(Warmth)]
    [InlineData(Water)]
    public void Ca38_AnUrgentNeedWithoutSource_RaisesAnOutOfStockAlertWithoutPause(int need)
    {
        var world = new World();
        world.Lacks(1, need);
        world.Level(1, need, Number("30"));
        world.Step();

        var alert = Assert.Single(world.Alerts.Of(NeedAlertKind.OutOfStock));
        Assert.Equal(need, alert.Key.NeedId);
        Assert.Equal([1], alert.Settlers);
        Assert.Equal(0, world.Alerts.Pauses);
    }

    [Fact]
    public void Ca38_WithAReachableSource_ThereIsNoOutOfStockAlert()
    {
        var world = new World();
        world.Levels(1, food: Number("30"));
        world.Step();

        Assert.Empty(world.Alerts.Of(NeedAlertKind.OutOfStock));
    }

    [Fact]
    public void Ca38_AboveTheUrgentThreshold_ThereIsNoOutOfStockAlert()
    {
        var world = new World();
        world.Lacks(1, Food);
        world.Levels(1, food: Number("30.001"));
        world.Step();

        Assert.Empty(world.Alerts.Of(NeedAlertKind.OutOfStock));
    }

    [Fact]
    public void Ca38_RestHasNoStockToRunOutOf()
    {
        var world = new World();
        world.Lacks(1, Rest);
        world.Level(1, Rest, Number("0"));
        world.Step();

        Assert.Empty(world.Alerts.Of(NeedAlertKind.OutOfStock));
    }

    [Fact]
    public void Ca38_ASourceThatAppears_EndsTheOutOfStockAlert()
    {
        var world = new World();
        world.Lacks(1, Food);
        world.Levels(1, food: Number("20"));
        world.Step();

        world.Finds(1, Food);
        world.Step();

        Assert.False(Assert.Single(world.Alerts.Of(NeedAlertKind.OutOfStock)).Active);
    }

    // CA-75: the alert of the missing source stays while the settler goes into shortage.
    [Fact]
    public void Ca75_ADrought_GivesOutOfStockAndThenAShortageCausedByWater()
    {
        var world = new World();
        world.Lacks(1, Water);
        world.Levels(1, water: Number("30"));
        world.Step();
        Assert.Equal(Water, Assert.Single(world.Alerts.Of(NeedAlertKind.OutOfStock)).Key.NeedId);
        Assert.Empty(world.Alerts.Of(NeedAlertKind.Shortage));

        world.Levels(1, water: Number("15"));
        world.Step();

        var shortage = Assert.Single(world.Alerts.Of(NeedAlertKind.Shortage));
        Assert.True(shortage.LacksWater);
        Assert.True(Assert.Single(world.Alerts.Of(NeedAlertKind.OutOfStock)).Active);
    }

    [Fact]
    public void Ca75_WaterThatReturns_TakesTheCauseAwayFromTheShortage()
    {
        var world = new World();
        world.Lacks(1, Water);
        world.Levels(1, water: Number("15"));
        world.Step();

        world.Finds(1, Water);
        world.Step();

        var shortage = Assert.Single(world.Alerts.Of(NeedAlertKind.Shortage));
        Assert.True(shortage.Active);
        Assert.False(shortage.LacksWater);
        Assert.Equal(1, world.Alerts.Pauses);
    }

    [Fact]
    public void Ca75_AShortageOfFoodWithoutSource_IsNotCausedByWater()
    {
        var world = new World();
        world.Lacks(1, Food);
        world.Levels(1, food: Number("15"));
        world.Step();

        Assert.False(Assert.Single(world.Alerts.Of(NeedAlertKind.Shortage)).LacksWater);
    }

    // CA-81: a need of a mod is one more need of the data; its source is gone, so there is no candidate left.
    [Fact]
    public void Ca81_ANeedOfAModWhoseResourceIsGone_RaisesOutOfStockWhenUrgent()
    {
        var spice = Needs.Needs[Food] with { Id = Needs.Needs.Count, TextId = "spice" };
        var needs = Needs with { Needs = [.. Needs.Needs, spice] };
        var world = new World(needs);
        world.Lacks(1, spice.Id);
        world.Level(1, spice.Id, Number("30"));

        world.Step();

        Assert.Equal(spice.Id, Assert.Single(world.Alerts.Of(NeedAlertKind.OutOfStock)).Key.NeedId);
    }

    [Fact]
    public void ADeadSettler_LeavesItsAlerts()
    {
        var world = new World();
        world.Lacks(1, Food);
        world.Levels(1, food: Number("0"));
        world.Levels(2, food: Number("0"));
        world.Step();

        world.Die(1);
        world.Step();

        Assert.Equal([2], Assert.Single(world.Alerts.Of(NeedAlertKind.Shortage)).Settlers);
        Assert.False(Assert.Single(world.Alerts.Of(NeedAlertKind.OutOfStock)).Active);
    }

    [Fact]
    public void Determinism_AlertsAndSettlersComeOutInOrderOfIdentifier()
    {
        var world = new World();
        world.Lacks(3, Water);
        world.Levels(3, water: Number("10"), food: Number("10"));
        world.Levels(1, water: Number("10"), food: Number("10"));
        world.Levels(2, food: Number("10"));

        world.Step();

        Assert.Equal(
            ["Shortage 0: 1,3", "Shortage 1: 1,2,3", "OutOfStock 0: 3"],
            world.Alerts.Log);
    }

    [Fact]
    public void Determinism_TheOrderOfTheSettlersDoesNotChangeTheState()
    {
        var one = new World();
        var other = new World();
        one.Levels(1, food: Number("10"));
        one.Levels(2, food: Number("10"));
        other.Levels(2, food: Number("10"));
        other.Levels(1, food: Number("10"));

        one.Step();
        other.Step();

        Assert.Equal(one.Hash(), other.Hash());
    }

    // What was published decides what is published next, so it is part of the state.
    [Fact]
    public void State_TheAffectedSettlersAreHashed()
    {
        var calm = new World();
        var hungry = new World();
        calm.Levels(1, food: Number("100"));
        hungry.Levels(1, food: Number("10"));

        calm.Step();
        hungry.Step();

        Assert.NotEqual(calm.Hash(), hungry.Hash());
    }

    private static Ratio Number(string text) => Ratio.ParseDecimal(text);

    private sealed class World
    {
        private readonly NeedsDefinition _needs;
        private readonly NeedAlerts _alerts;
        private readonly List<int> _order = [];
        private readonly Dictionary<int, Ratio[]> _levels = [];
        private readonly Missing _missing = new();

        public World(NeedsDefinition? needs = null)
        {
            _needs = needs ?? Needs;
            _alerts = new NeedAlerts(_needs, _missing);
            Alerts = new AlertsHarness(_needs.AlertTypes);
        }

        public AlertsHarness Alerts { get; }

        public void Levels(int id, Ratio? water = null, Ratio? food = null)
        {
            Level(id, Water, water ?? Number("100"));
            Level(id, Food, food ?? Number("100"));
        }

        public void Level(int id, int need, Ratio level)
        {
            if (!_levels.TryGetValue(id, out var levels))
            {
                _order.Add(id);
                _levels[id] = levels = [.. Enumerable.Repeat(Number("100"), _needs.Needs.Count)];
            }

            levels[need] = level;
        }

        public void Lacks(int id, int need) => _missing.Add(id, need);

        public void Finds(int id, int need) => _missing.Remove(id, need);

        public void Step()
        {
            foreach (var id in _order)
            {
                _alerts.Observe(new SettlerId(id), _levels[id]);
            }

            _alerts.Publish(Alerts);
        }

        public void Die(int id)
        {
            _order.Remove(id);
            _alerts.SettlerDied(new SettlerId(id));
        }

        public ulong Hash() => new StateHasher([_alerts]).Compute().Total;
    }

    private sealed class Missing : INeedShortfalls
    {
        private readonly HashSet<(long, int)> _missing = [];

        public void Add(int settler, int need) => _missing.Add((settler, need));

        public void Remove(int settler, int need) => _missing.Remove((settler, need));

        public bool LacksSource(SettlerId settler, int needId) => _missing.Contains((settler.Value, needId));
    }

    private sealed record Alert(NeedAlertKey Key, bool Active, int[] Settlers, bool LacksWater);

    /// <summary>
    /// What the alerts system will do with these publications (ADR-0022): one alert per key, a pause only when a
    /// critical one appears, and an ended one waits and comes back without appearing again.
    /// </summary>
    private sealed class AlertsHarness(NeedAlertTypes types) : INeedAlertSink
    {
        private readonly Dictionary<NeedAlertKey, Alert> _alerts = [];

        public int Pauses { get; private set; }

        public List<string> Log { get; } = [];

        public IEnumerable<Alert> Of(NeedAlertKind kind) => _alerts.Values.Where(alert => alert.Key.Kind == kind);

        public void Appear(in NeedAlertKey key, ReadOnlySpan<SettlerId> settlers, bool lacksWater)
        {
            var type = key.Kind == NeedAlertKind.Shortage ? types.Shortage : types.OutOfStock;
            if (!_alerts.ContainsKey(key) && type.Severity == NeedAlertSeverity.Critical)
            {
                Pauses++;
            }

            int[] ids = [.. settlers.ToArray().Select(settler => (int)settler.Value)];
            _alerts[key] = new Alert(key, true, ids, lacksWater);
            Log.Add($"{key.Kind} {key.NeedId}: {string.Join(',', ids)}");
        }

        public void Resolve(in NeedAlertKey key)
        {
            _alerts[key] = _alerts[key] with { Active = false };
            Log.Add($"end {key.Kind} {key.NeedId}");
        }
    }
}
