using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// The platform of a junction of roads (terraforming, rule 8; CA-96).
public class JunctionPlatformTests
{
    private const int Side = 64;
    private const int CellMm = 2000;
    private const int Ground = 100 * Elevation.UnitsPerMetre;

    // tan 10° and tan 8° in millionths, and the fall of a cell of 2 m at 10° in units of elevation.
    private const int TenDegreesPpm = 176_327;
    private const int EightDegreesPpm = 140_541;
    private const int FallPerCell = 3_527;

    // The node of the junction: the centre of cell (20, 20).
    private const int NodeX = 20;
    private const int NodeZ = 20;

    private static readonly GridShape Shape = new(Side, Side, chunkSideCells: 16);
    private static readonly RoadGroupId Road = new(1);

    // CA-96
    [Fact]
    public void Execute_APlatformRampedEast_IsLevelAcrossAndFallsAlongTheSlope()
    {
        var game = new Game(slopePpm: 0);

        game.Execute(game.Roads.Create(Road, [], [Platform(TenDegreesPpm, TenDegreesPpm)]));

        foreach (var (x, z) in Cells())
        {
            var level = game.Terrain.Surface(Cell(x, z)).Units;
            Assert.Equal(game.Terrain.Surface(Cell(x, NodeZ)).Units, level);
            Assert.InRange(level - Ground - ((x - NodeX) * FallPerCell), -2, 2);
        }
    }

    // CA-96: the plane of a platform on a slope leaves next to nothing to cut or fill.
    [Fact]
    public void Evaluate_APlatformThatFollowsTheSlope_HasNoCutAndNoFill()
    {
        var game = new Game(TenDegreesPpm);

        var evaluation = game.Roads.Evaluate(Road, [], [Platform(TenDegreesPpm, TenDegreesPpm)]);

        Assert.Equal(ReasonCode.None, evaluation.Reason);
        Assert.All(
            evaluation.Segments.SelectMany(segment => segment.Cells),
            cell => Assert.InRange(cell.Target.Units - game.Terrain.Surface(cell.Cell).Units, -1, 1));
    }

    // CA-96
    [Theory]
    [InlineData(TenDegreesPpm, 0, TenDegreesPpm, true)]
    [InlineData(TenDegreesPpm, 0, EightDegreesPpm, false)]
    [InlineData(-TenDegreesPpm, 0, EightDegreesPpm, false)]
    // Each axis within the limit and the slope of both past it.
    [InlineData(EightDegreesPpm, EightDegreesPpm, TenDegreesPpm, false)]
    public void Evaluate_APlatformSteeperThanItsRoad_IsNotBuildable(
        int riseEast, int riseSouth, int maxRise, bool isBuildable)
    {
        var game = new Game(slopePpm: 0);
        var platform = new JunctionPlatform(
            [.. Cells().Select(at => Cell(at.X, at.Z))], Plane(riseEast, riseSouth), maxRise);

        var evaluation = game.Roads.Evaluate(Road, [], [platform]);

        Assert.Equal(
            isBuildable ? ReasonCode.None : WorkOrderRejections.SlopeTooSteep, evaluation.Reason);
    }

    [Fact]
    public void Create_ACellOfTheStripUnderThePlatform_TakesTheLevelOfThePlane()
    {
        var game = new Game(slopePpm: 0);
        // Half a metre: a step the ground holds.
        const int sunk = Ground - (Elevation.UnitsPerMetre / 2);
        var strip = Enumerable.Range(NodeX, 8)
            .Select(x => new TargetCell(Cell(x, NodeZ), new Elevation(sunk)))
            .ToImmutableArray();

        game.Execute(game.Roads.Create(Road, strip, [Platform(0, TenDegreesPpm)]));

        Assert.Equal(Ground, game.Terrain.Surface(Cell(NodeX + 1, NodeZ)).Units);
        Assert.Equal(sunk, game.Terrain.Surface(Cell(NodeX + 6, NodeZ)).Units);
    }

    [Fact]
    public void Create_APlatformOffTheMap_IsNotOnMap()
    {
        var game = new Game(slopePpm: 0);
        var platform = new JunctionPlatform([new CellIndex(Side * Side)], Plane(0, 0), TenDegreesPpm);

        var evaluation = game.Roads.Evaluate(Road, [], [platform]);

        Assert.Equal(WorkOrderRejections.NotOnMap, evaluation.Reason);
    }

    // Five by five cells around the node.
    private static IEnumerable<(int X, int Z)> Cells() =>
        from z in Enumerable.Range(NodeZ - 2, 5)
        from x in Enumerable.Range(NodeX - 2, 5)
        select (x, z);

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private static PlatformPlane Plane(int riseEast, int riseSouth) =>
        new(new Mm2((NodeX * CellMm) + (CellMm / 2), (NodeZ * CellMm) + (CellMm / 2)), Ground, riseEast, riseSouth);

    private static JunctionPlatform Platform(int riseEast, int maxRise) =>
        new([.. Cells().Select(at => Cell(at.X, at.Z))], Plane(riseEast, 0), maxRise);

    // A plain or a hillside rising towards +X.
    private sealed class Game
    {
        private static readonly IReadOnlyList<Substrate> Substrates = [Soil()];

        private readonly CommandQueue _queue;
        private long _applied;

        public Game(int slopePpm)
        {
            var surface = Enumerable.Range(0, Side * Side)
                .Select(index => Plane(slopePpm, 0).HeightAt(new Mm2(
                    ((index % Side) * CellMm) + (CellMm / 2), ((index / Side) * CellMm) + (CellMm / 2))))
                .ToArray();
            Terrain = new TerrainGrid(new InitialTerrain
            {
                Shape = Shape,
                SubstrateIds = ["silt"],
                Surface = surface,
                ReferenceSurface = surface,
                TopLayerSubstrate = Enumerable.Repeat((byte)0, Side * Side).ToArray(),
                BottomSubstrate = Enumerable.Repeat((byte)0, Side * Side).ToArray(),
                BottomTop = surface.Select(level => level - (2 * Elevation.UnitsPerMetre)).ToArray(),
                Occupancy = new byte[Side * Side],
            });
            var orders = new WorkOrders();
            var forecast = SurplusDoubles.Surplus(
                Terrain, orders, SurplusDoubles.Empty(new ResourceState(SurplusDoubles.Catalogue)), ["silt"],
                Substrates, Side);
            Roads = new RoadWorkOrders(
                new WorkOrderValidation(Terrain, Substrates, TerraformingSamples.Parameters, orders, forecast),
                orders,
                SurplusDoubles.CancelHandler(Terrain, orders, ["silt"], Substrates));
            Orders = orders;

            var types = new CommandTypeRegistry();
            ApplySegment.Register(types);
            _queue = new CommandQueue(types, new EmitterTable(["works"], []));
            _queue.RegisterHandler(SurplusDoubles.ApplyHandler(
                Terrain, new TerrainEditor(Terrain), orders, ["silt"], Substrates, Side));
        }

        public TerrainGrid Terrain { get; }

        public WorkOrders Orders { get; }

        public RoadWorkOrders Roads { get; }

        public void Execute(WorkOrderId order)
        {
            foreach (var id in Orders.Segments.Of(order).ToArray())
            {
                var ticket = _queue.SinkForSystem("works").Emit(new ApplySegmentCommand(id, 0, HasSoil: false));
                _queue.ApplyPending(++_applied);
                Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome) && outcome.Applied);
            }
        }

        private static Substrate Soil() => new()
        {
            Type = SubstrateType.Soil,
            InfiltrationMmPerDay = new Ratio(1, 1),
            RetentionMmPerM = new Ratio(1, 1),
            PercolationMmPerDay = new Ratio(1, 1),
            LateralMmPerDay = new Ratio(1, 1),
            FieldCapacityPct = new Ratio(1, 1),
            MaxBatterAngleDeg = 25,
        };
    }
}
