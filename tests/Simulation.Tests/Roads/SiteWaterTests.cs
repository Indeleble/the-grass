using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story caminos 023: the water of a site outside the footbridges (roads rule 8).
public sealed class SiteWaterTests
{
    private const int MaxWadeableMm = 500;
    private const int HysteresisMm = 50;
    private const int Cadence = 15;
    private const int Site = 4_321;

    // CA-74
    [Fact]
    public void Read_WaterThatRisesAndFalls_BlocksTheSiteUntilItFallsBelowTheHysteresis()
    {
        var world = new World(cadence: 1);

        world.Depths[Site] = 550;
        world.Run(1);
        Assert.True(world.State.IsImpassable(new(Site)));

        world.Depths[Site] = 480;
        world.Run(2);
        Assert.True(world.State.IsImpassable(new(Site)));
        Assert.Empty(world.State.ChangedThisStep.ToArray());

        world.Depths[Site] = 450;
        world.Run(3);
        Assert.False(world.State.IsImpassable(new(Site)));
        Assert.Equal([new CellIndex(Site)], world.State.ChangedThisStep.ToArray());
    }

    [Fact]
    public void Read_WaterBelowTheLimit_NeverBlocksAndNeverPublishes()
    {
        var world = new World(cadence: 1);
        world.Depths[Site] = 500;

        world.Run(1);

        Assert.False(world.State.IsImpassable(new(Site)));
        Assert.Empty(world.State.ChangedThisStep.ToArray());
    }

    // CA-97
    [Fact]
    public void Read_EveryCadenceSteps_DetectsAtTheReadingAndPublishesOnlyTheChange()
    {
        var world = new World(Cadence);
        var published = new List<(long Step, CellIndex[] Sites)>();

        for (var step = 1; step <= 30; step++)
        {
            if (step == 7)
            {
                world.Depths[Site] = 600;
            }

            world.Run(step);
            if (world.State.ChangedThisStep.Length > 0)
            {
                published.Add((step, world.State.ChangedThisStep.ToArray()));
            }
        }

        var only = Assert.Single(published);
        Assert.Equal(Cadence, only.Step);
        Assert.Equal([new CellIndex(Site)], only.Sites);
    }

    // CA-36: the section stays as it is; the water is the state of the sites.
    [Fact]
    public void Read_WaterOverABuiltRoad_BlocksItsSitesAndLeavesTheSectionBuilt()
    {
        var world = new World(cadence: 1);
        var network = new RoadNetwork(4, 4, 64_000);
        var (start, end) = (new Mm2(10_000, 10_000), new Mm2(20_000, 10_000));
        var section = network.AddSection(new(
            network.AddRoad(), network.AddNode(start, 0), network.AddNode(end, 0), 0, 4_000, RoadPlanMode.Straight,
            RoadProfileMode.FollowTerrain, new Stroke([new(start), new(end)], [default(Primitive)])));
        network.Transition(section, RoadSectionState.UnderConstruction);
        network.Transition(section, RoadSectionState.Built);
        world.Depths[Site] = 700;

        world.Run(1);

        Assert.True(world.State.IsImpassable(new(Site)));
        Assert.Equal(RoadSectionState.Built, network.Section(section).Condition.State);
    }

    [Fact]
    public void WriteState_IsSparseAndTheSameInTwoRuns()
    {
        byte[] Export()
        {
            var exported = new World(cadence: 1);
            exported.Depths[30] = 900;
            exported.Depths[10] = 900;
            exported.Depths[20] = 100;
            exported.Run(1);
            var writer = new CanonicalWriter();
            exported.State.WriteState(writer);

            return writer.WrittenBytes.ToArray();
        }

        var world = new World(cadence: 1);
        world.Depths[30] = 900;
        world.Depths[10] = 900;
        world.Run(1);
        Assert.Equal(2, world.State.Count);
        Assert.Equal(Export(), Export());
    }

    // CA-72: a road over deep water is buildable; the plan only says that the site cannot be crossed now.
    [Fact]
    public void Plan_OverWaterDeeperThanTheLimit_IsTheSamePlanWithTheNoteImpassableNow()
    {
        var plan = new RoadPlan([new(
            new Stroke([new StrokePoint(new(40_000, 100_000)), new StrokePoint(new(80_000, 100_000))], [default(Primitive)]),
            4_000)]);
        var dry = new RoadTestWorld(new RoadTestNetwork(), TestTerrain.Flat);
        var wet = new WetWorld(dry, new Water(cellColumn: 30, depthMm: 650));
        var roads = RoadRulesOfData.Rules;
        var rules = new RoadPlanRules(
            roads.MaxRoadWidthMm, roads.JunctionShape, roads.JunctionLimits, roads.Elevation, roads.Types,
            roads.SurfaceWorkPerM2)
        {
            Wading = new(10, MaxWadeableMm, new Ratio(2, 5)),
        };

        var seenDry = Evaluate(plan, dry, rules);
        var seenWet = Evaluate(plan, wet, rules);

        Assert.Equal(seenDry.Fingerprint(), seenWet.Fingerprint());
        Assert.Equal(PlanPartClass.Buildable, Assert.Single(seenWet.Parts).Class);
        Assert.Empty(seenDry.Notes);
        var note = Assert.Single(seenWet.Notes);
        Assert.Equal(SiteWaterState.ImpassableNowNote, note.Code);
        Assert.Equal([0, 650], note.Parameters);
    }

    [Fact]
    public void Plan_OverWadeableWater_HasNoNote()
    {
        var plan = new RoadPlan([new(
            new Stroke([new StrokePoint(new(40_000, 100_000)), new StrokePoint(new(80_000, 100_000))], [default(Primitive)]),
            4_000)]);
        var wet = new WetWorld(
            new RoadTestWorld(new RoadTestNetwork(), TestTerrain.Flat), new Water(cellColumn: 30, depthMm: MaxWadeableMm));
        var roads = RoadRulesOfData.Rules;
        var rules = new RoadPlanRules(
            roads.MaxRoadWidthMm, roads.JunctionShape, roads.JunctionLimits, roads.Elevation, roads.Types,
            roads.SurfaceWorkPerM2)
        {
            Wading = new(10, MaxWadeableMm, new Ratio(2, 5)),
        };

        Assert.Empty(Evaluate(plan, wet, rules).Notes);
    }

    private static PlanEvaluation Evaluate(RoadPlan plan, IWorldReaders world, IRoadRulesReader rules)
    {
        var evaluation = new PlanEvaluation();
        new RoadPlanEvaluator(rules).Evaluate(plan, world, evaluation);

        return evaluation;
    }

    private sealed class Water(int cellColumn, int depthMm) : IRoadWaterReader
    {
        public int DepthMm(CellIndex cell) => cell.Value % 128 == cellColumn ? depthMm : 0;
    }

    private sealed class WetWorld(IWorldReaders dry, IRoadWaterReader water) : IWorldReaders
    {
        public IRoadNetworkReader Roads => dry.Roads;

        public ITerrainReader Terrain => dry.Terrain;

        public IRoadEarthworksReader Earthworks => dry.Earthworks;

        public IRoadWaterReader Water => water;
    }

    private sealed class FakePort : IWaterDepthPort
    {
        public Dictionary<int, int> Depths { get; } = [];

        public ReadOnlySpan<CellDepth> CellsDeeperThan(int depthMm) =>
            Depths.Where(pair => pair.Value > depthMm).OrderBy(pair => pair.Key)
                .Select(pair => new CellDepth(new(pair.Key), pair.Value)).ToArray();

        public int DepthMm(CellIndex cell) => Depths.GetValueOrDefault(cell.Value);
    }

    private sealed class World
    {
        private readonly FakePort _port = new();
        private readonly SiteWaterProcess _process;

        public World(int cadence)
        {
            State = new SiteWaterState();
            _process = new SiteWaterProcess(State, _port, new RoadWadingRule(10, MaxWadeableMm, new Ratio(2, 5)), HysteresisMm, cadence);
        }

        public SiteWaterState State { get; }

        public Dictionary<int, int> Depths => _port.Depths;

        public void Run(long step) =>
            _process.Run(new StepContext(step, 60, default, default, step, new Ratio(1, 1), ClosesDay: false));
    }
}
