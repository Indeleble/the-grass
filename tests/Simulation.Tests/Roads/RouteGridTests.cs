using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Routing;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// The derived route grid and IPassability (ADR-0014 D3; historia 016). The ground is a double: heights are in tenths
// of a millimetre and the water bands are those historia 023 will give.
public class RouteGridTests
{
    private const int Width = 8;
    private const int Depth = 8;
    private const int BaseSpeedMmPerSecond = 1_000;

    private static readonly Ratio One = new(1, 1);
    private static readonly Ratio Half = new(1, 2);

    // tan 30 degrees, as in data/.
    private static readonly RouteGridRule Rule = new(new(577_350, 1_000_000), WadingFactor: Half, MudFactor: Half, SectorSideCells: 16);

    private readonly FakeCells _cells = new();
    private readonly DirtyCells _dirty = new();

    // ADR-0014 D3: 28 MB at 4 km.
    [Fact]
    public void ACell_TakesSevenBytes()
    {
        Assert.Equal(7, Unsafe.SizeOf<RouteCell>());
    }

    [Fact]
    public void TheGrid_IsBuiltFromWallsOccupancyAndWater()
    {
        _cells.EastWalls.Add((1, 1));
        _cells.Closed.Add((4, 4));
        _cells.Deep.Add((6, 6));
        var passability = Create();

        Assert.False(passability.CanStep(Node(1, 1), Node(2, 1)));
        Assert.False(passability.CanStep(Node(2, 1), Node(1, 1)));
        Assert.False(passability.CanStep(Node(3, 4), Node(4, 4)));
        Assert.False(passability.CanStep(Node(6, 6), Node(5, 5)));
        Assert.True(passability.CanStep(Node(1, 2), Node(2, 3)));
        Assert.False(passability.CanStep(Node(1, 2), Node(3, 2)));
        Assert.False(passability.CanStep(Node(1, 2), Node(1, 2)));
        Assert.False(passability.CanStep(Node(7, 1), Node(0, 2)));
    }

    // 2 m at 1 m/s on the flat; wading and mud halve the speed of the destination.
    [Fact]
    public void TheCost_ReadsTheSlownessOfTheDestination()
    {
        _cells.Wading.Add((2, 1));
        _cells.Muddy.Add((3, 3));
        var passability = Create();

        Assert.Equal(2_000, passability.StepCostMs(Node(1, 2), Node(2, 2)));
        Assert.Equal(4_000, passability.StepCostMs(Node(1, 1), Node(2, 1)));
        Assert.Equal(2_000, passability.StepCostMs(Node(2, 1), Node(1, 1)));
        Assert.Equal(4_000, passability.StepCostMs(Node(2, 3), Node(3, 3)));
    }

    [Fact]
    public void TheCost_IsDirectionalOnASlope()
    {
        _cells.Heights[(2, 1)] = 4_000;
        var passability = Create();

        Assert.True(passability.StepCostMs(Node(1, 1), Node(2, 1)) > passability.StepCostMs(Node(2, 1), Node(1, 1)));
    }

    [Fact]
    public void TheCost_OfAStepThatCannotBeTakenIsRefused()
    {
        _cells.EastWalls.Add((1, 1));
        var passability = Create();

        Assert.Throws<InvalidOperationException>(() => passability.StepCostMs(Node(1, 1), Node(2, 1)));
    }

    [Fact]
    public void ZoneOf_GivesOneZoneToEveryWalkableSite()
    {
        _cells.Closed.Add((4, 4));
        var passability = Create();

        var zone = passability.ZoneOf(Node(0, 0));
        Assert.NotEqual(ZoneId.None, zone);
        Assert.Equal(zone, passability.ZoneOf(Node(7, 7)));
        Assert.True(passability.IsMainland(zone));
        Assert.Equal(ZoneId.None, passability.ZoneOf(Node(4, 4)));
        Assert.False(passability.IsMainland(ZoneId.None));
    }

    [Fact]
    public void ANewWall_PublishesTheStepsItClosesInCellOrder()
    {
        var passability = Create();
        _cells.EastWalls.Add((2, 2));

        Run(passability, step: 5, (2, 2));

        // The orthogonal step and the four diagonals around the two corners of the face.
        RouteStep[] expected =
        [
            Step((2, 1), (3, 2)), Step((3, 1), (2, 2)), Step((2, 2), (3, 2)), Step((2, 2), (3, 3)),
            Step((3, 2), (2, 3)),
        ];
        Assert.Equal(expected, passability.StepsClosedThisStep.ToArray());
        Assert.Empty(passability.StepsOpenedThisStep.ToArray());
        Assert.Contains(Node(2, 2), passability.NodesChangedThisStep.ToArray());
        AssertAscending(passability.NodesChangedThisStep.ToArray());
        Assert.Equal(5, passability.RouteGridStep);
    }

    [Fact]
    public void ARemovedWall_PublishesTheStepsThatComeBackAndTheListsLastOneStep()
    {
        _cells.EastWalls.Add((2, 2));
        var passability = Create();
        _cells.EastWalls.Clear();

        Run(passability, step: 5, (2, 2));

        Assert.Equal(5, passability.StepsOpenedThisStep.Length);
        Assert.Empty(passability.StepsClosedThisStep.ToArray());

        Run(passability, step: 6);

        Assert.Empty(passability.StepsOpenedThisStep.ToArray());
        Assert.Empty(passability.NodesChangedThisStep.ToArray());
        Assert.Equal(5, passability.RouteGridStep);
    }

    // ADR-0014 D3: a change of cost alone, the water band or the height, is listed too.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AChangeOfCostAlone_PublishesOnlyTheCell(bool isHeight)
    {
        var passability = Create();
        if (isHeight)
        {
            _cells.Heights[(3, 3)] = 1_000;
        }
        else
        {
            _cells.Wading.Add((3, 3));
        }

        Run(passability, step: 9, (3, 3));

        Assert.Equal([Node(3, 3)], passability.NodesChangedThisStep.ToArray());
        Assert.Empty(passability.StepsClosedThisStep.ToArray());
        Assert.Empty(passability.StepsOpenedThisStep.ToArray());
        Assert.Equal(9, passability.RouteGridStep);
    }

    // ADR-0014 D3: the changed cells come with the bitmap of their sectors, row by row. A 40 x 20 map has 3 x 2.
    [Fact]
    public void TheChangedCells_ComeWithTheBitmapOfTheirSectors()
    {
        var passability = new Passability(new RouteGrid(40, 20, Rule, _cells), Cost());
        _cells.Heights[(20, 17)] = 1_000;
        _dirty.Cells = [new CellIndex((17 * 40) + 20)];
        var process = new RouteGridProcess(passability, _dirty);

        process.Run(Context(1));
        Assert.Equal([1UL << 4], passability.SectorsChangedThisStep.ToArray());

        _dirty.Cells = [];
        process.Run(Context(2));
        Assert.Equal([0UL], passability.SectorsChangedThisStep.ToArray());
    }

    // ADR-0014, "rebuilt = incremental", over seeded edits of every input.
    [Fact]
    public void TheIncrementalUpdate_GivesWhatRebuildingGives()
    {
        var random = new Random(16);
        var grid = new RouteGrid(Width, Depth, Rule, _cells);
        var passability = new Passability(grid, Cost());

        for (var step = 1; step <= 200; step++)
        {
            var before = OpenSteps(passability);
            var dirty = new List<(int X, int Z)>();
            for (var edit = 0; edit <= step % 3; edit++)
            {
                dirty.Add(_cells.Edit(random));
            }

            Run(passability, step, [.. dirty]);

            var rebuilt = new RouteGrid(Width, Depth, Rule, _cells);
            Assert.Equal(rebuilt.Cells.ToArray(), grid.Cells.ToArray());
            var after = OpenSteps(passability);
            Assert.Equal(before.Where(s => !after.Contains(s)), passability.StepsClosedThisStep.ToArray());
            Assert.Equal(after.Where(s => !before.Contains(s)), passability.StepsOpenedThisStep.ToArray());
            AssertAscending(passability.NodesChangedThisStep.ToArray());
        }
    }

    [Fact]
    public void TheStoredSteps_AreThoseOfTheStepRule()
    {
        var random = new Random(7);
        for (var edit = 0; edit < 60; edit++)
        {
            _cells.Edit(random);
        }

        var passability = Create();
        var rule = new StepPassability(_cells, Rule.MaxWalkableRise);
        for (var z = 1; z < Depth - 1; z++)
        {
            for (var x = 1; x < Width - 1; x++)
            {
                foreach (var direction in StepGeometry.Directions)
                {
                    var (dx, dz) = StepGeometry.Offset(direction);
                    Assert.Equal(
                        rule.CanStep(x, z, direction), passability.CanStep(Node(x, z), Node(x + dx, z + dz)));
                }
            }
        }
    }

    [Fact]
    public void TheDailyChange_IsNotedAsTheFollowingStepAndPublishesNoList()
    {
        var passability = Create();
        _cells.Muddy.Add((3, 3));

        passability.ApplyDailyCosts(step: 1_440);

        Assert.Equal(1_441, passability.DailyChangeStep);
        Assert.Equal(1_441, passability.RouteGridStep);
        Assert.Equal(4_000, passability.StepCostMs(Node(2, 3), Node(3, 3)));
        Assert.Empty(passability.NodesChangedThisStep.ToArray());
    }

    [Fact]
    public void ADayThatChangesNoCost_NotesNothing()
    {
        var passability = Create();

        passability.ApplyDailyCosts(step: 1_440);

        Assert.Equal(0, passability.DailyChangeStep);
        Assert.Equal(0, passability.RouteGridStep);
    }

    [Fact]
    public void RoadsDaily_AppliesTheDailyCosts()
    {
        var passability = Create();
        var wear = new WearLayer(PathWearRule.From(new Ratio(1, 20), 100, 40, 50), new NoWater());
        var mud = new MudState(MudRule.From(2, 2), new NoMudGround(), new NoExcess());
        var process = new DailyRoadsProcess(wear, mud, passability);
        _cells.Muddy.Add((3, 3));

        process.Run(Context(1_440));

        Assert.Equal(1_441, passability.DailyChangeStep);
    }

    [Fact]
    public void BothChangeSteps_AreState()
    {
        var passability = Create();
        var untouched = Export(passability);

        Run(passability, step: 3, (1, 1));
        var changed = Export(passability);
        _cells.Muddy.Add((3, 3));
        passability.ApplyDailyCosts(step: 10);

        Assert.NotEqual(untouched, changed);
        Assert.NotEqual(changed, Export(passability));
    }

    [Fact]
    public void TheRouteGridProcess_RunsBetweenTheWaterAndTheReadersOfRoutes()
    {
        string[] earlier = ["water.publish", "roads.underwater"];
        string[] later =
            ["logistics.posts", "worksites.posts", "work.assign", "needs.step", "settler_transport.step"];
        var descriptor = new RouteGridProcess(Create(), _dirty).Descriptor;
        var others = earlier.Concat(later)
            .Select(id => new ProcessDescriptor(id, StepPhase.PerStep, Cadence.EveryStep, [], []));

        var order = ProcessSchedule.Build(others.Append(descriptor))
            .InPhase(StepPhase.PerStep).Select(process => process.Id).ToList();

        Assert.Equal("roads.route_grid", descriptor.Id);
        Assert.All(earlier, id => Assert.True(order.IndexOf(id) < order.IndexOf(descriptor.Id), id));
        Assert.All(later, id => Assert.True(order.IndexOf(id) > order.IndexOf(descriptor.Id), id));
    }

    private static NodeId Node(int x, int z) => new((z * Width) + x);

    private static RouteStep Step((int X, int Z) from, (int X, int Z) to) =>
        new(Node(from.X, from.Z), Node(to.X, to.Z));

    private static StepCost Cost() => new(new ToblerTable(), BaseSpeedMmPerSecond);

    private static StepContext Context(long step) => new(step, 60, default, default, step, One, ClosesDay: false);

    private static void AssertAscending(NodeId[] nodes) =>
        Assert.Equal(nodes.Select(n => n.Value).Distinct().Order(), nodes.Select(n => n.Value));

    // Every step that can be taken, once, in the canonical order of the lists.
    private static List<RouteStep> OpenSteps(Passability passability)
    {
        var steps = new List<RouteStep>();
        for (var from = 0; from < Width * Depth; from++)
        {
            for (var to = from + 1; to < Width * Depth; to++)
            {
                if (passability.CanStep(new(from), new(to)))
                {
                    steps.Add(new(new(from), new(to)));
                }
            }
        }

        return steps;
    }

    private static byte[] Export(Passability state)
    {
        var writer = new CanonicalWriter();
        state.WriteState(writer);

        return writer.WrittenBytes.ToArray();
    }

    private Passability Create() => new(new RouteGrid(Width, Depth, Rule, _cells), Cost());

    private void Run(Passability passability, long step, params (int X, int Z)[] dirty)
    {
        _dirty.Cells = dirty.Select(cell => new CellIndex(Node(cell.X, cell.Z).Value)).ToArray();
        new RouteGridProcess(passability, _dirty).Run(Context(step));
    }

    private sealed class DirtyCells : IRouteDirtyCells
    {
        public CellIndex[] Cells { get; set; } = [];

        public ReadOnlySpan<CellIndex> OfThisStep() => Cells;
    }

    private sealed class FakeCells : IRouteCellSource
    {
        public Dictionary<(int X, int Z), int> Heights { get; } = [];

        public HashSet<(int X, int Z)> EastWalls { get; } = [];

        public HashSet<(int X, int Z)> SouthWalls { get; } = [];

        public HashSet<(int X, int Z)> Closed { get; } = [];

        public HashSet<(int X, int Z)> Deep { get; } = [];

        public HashSet<(int X, int Z)> Wading { get; } = [];

        public HashSet<(int X, int Z)> Muddy { get; } = [];

        public HashSet<(int X, int Z)> Road { get; } = [];

        public (int X, int Z) Edit(Random random)
        {
            var cell = (X: random.Next(Width), Z: random.Next(Depth));
            HashSet<(int X, int Z)>[] layers = [EastWalls, SouthWalls, Closed, Deep, Wading, Muddy, Road];
            var choice = random.Next(layers.Length + 1);
            if (choice == layers.Length)
            {
                Heights[cell] = random.Next(3) * 8_000;
            }
            else if (!layers[choice].Remove(cell))
            {
                layers[choice].Add(cell);
            }

            return cell;
        }

        public bool HasEastWall(int x, int z) => EastWalls.Contains((x, z));

        public bool HasSouthWall(int x, int z) => SouthWalls.Contains((x, z));

        public CellOccupancy Occupancy(int x, int z) =>
            Closed.Contains((x, z)) ? CellOccupancy.NoWalking : CellOccupancy.None;

        public bool IsWaterImpassable(int x, int z) => Deep.Contains((x, z));

        public bool IsWading(int x, int z) => Wading.Contains((x, z));

        public int WalkedHeightTenthMm(int x, int z) => Heights.GetValueOrDefault((x, z));

        public bool IsBuiltRoad(int x, int z) => Road.Contains((x, z));

        public bool IsSameBuiltRoad(int x, int z, int otherX, int otherZ) =>
            IsBuiltRoad(x, z) && IsBuiltRoad(otherX, otherZ);

        public bool IsMuddy(int x, int z) => Muddy.Contains((x, z));

        public Ratio SurfaceFactor(int x, int z) => One;

        public Ratio VegetationFactor(int x, int z) => One;
    }

    private sealed class NoWater : IWearWater
    {
        public int DepthMm(CellIndex cell) => 0;
    }

    private sealed class NoMudGround : IMudGround
    {
        public MudGround At(CellIndex cell) => default;
    }

    private sealed class NoExcess : IDayExcess
    {
        public ReadOnlySpan<CellExcess> OfClosingDay() => [];
    }
}
