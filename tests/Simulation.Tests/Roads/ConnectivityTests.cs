using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Routing;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Connectivity by sectors (ADR-0014 D5; historia 019), checked against a brute-force flood fill over CanStep.
public class ConnectivityTests
{
    private const int Width = 12;
    private const int Depth = 12;

    private static readonly Ratio One = new(1, 1);

    // Small sectors, so that zones cross several of them.
    private static readonly RouteGridRule Rule = new(new(577_350, 1_000_000), One, One, SectorSideCells: 4);

    private readonly FlatCells _cells = new();
    private readonly Dirty _dirty = new();

    [Fact]
    public void TwoSites_ShareAZoneIfAndOnlyIfAStepPathJoinsThem()
    {
        BuildWall(column: 5);
        BuildWall(column: 9, gapAt: 6);
        var passability = Create();

        AssertMatchesFloodFill(passability);
        Assert.NotEqual(passability.ZoneOf(Node(0, 0)), passability.ZoneOf(Node(6, 0)));
        Assert.Equal(passability.ZoneOf(Node(6, 0)), passability.ZoneOf(Node(11, 0)));
    }

    [Fact]
    public void TheZone_IsNamedAfterItsLeastSiteIndex()
    {
        BuildWall(column: 5);
        var passability = Create();

        Assert.Equal(new ZoneId(0), passability.ZoneOf(Node(3, 3)));
        Assert.Equal(new ZoneId(6), passability.ZoneOf(Node(8, 9)));
    }

    [Fact]
    public void TheBiggestZone_IsTheMainland()
    {
        BuildWall(column: 8);
        var passability = Create();

        Assert.True(passability.IsMainland(passability.ZoneOf(Node(0, 0))));
        Assert.False(passability.IsMainland(passability.ZoneOf(Node(10, 5))));
        Assert.False(passability.IsMainland(ZoneId.None));
        Assert.Equal(ZoneId.None, passability.ZoneOf(Node(8, 3)));
    }

    // CA-85: the one cell that joins two zones is taken by a stockpile, then emptied.
    [Fact]
    public void AStockpileOnTheOnlyJoiningCell_SplitsTheZoneAndEmptyingItJoinsItAgain()
    {
        BuildWall(column: 5, gapAt: 6);
        var passability = Create();
        var west = Node(0, 0);
        var east = Node(11, 11);
        Assert.Equal(passability.ZoneOf(west), passability.ZoneOf(east));

        _cells.Closed.Add((5, 6));
        Run(passability, 1, (5, 6));
        Assert.NotEqual(passability.ZoneOf(west), passability.ZoneOf(east));
        AssertMatchesFloodFill(passability);

        _cells.Closed.Remove((5, 6));
        Run(passability, 2, (5, 6));
        Assert.Equal(passability.ZoneOf(west), passability.ZoneOf(east));
        AssertMatchesFloodFill(passability);
    }

    // CA-99: the labels agree with connection across seeded edits, and two runs give the same labels.
    [Fact]
    public void TheLabels_AgreeWithConnectionAfterEverySeededEditAndInTwoRuns()
    {
        var first = EditAndLabel(seed: 99);
        var second = EditAndLabel(seed: 99);

        Assert.Equal(first, second);
    }

    [Fact]
    public void AnUpdate_OnlyReadsTheSectorsItTouches()
    {
        BuildWall(column: 5, gapAt: 6);
        var passability = Create();

        _cells.Closed.Add((10, 10));
        Run(passability, 1, (10, 10));

        Assert.InRange(passability.SectorsRelabelledThisStep, 1, passability.SectorCount - 1);
    }

    private static List<int[]> EditAndLabel(int seed)
    {
        var cells = new FlatCells();
        var dirty = new Dirty();
        var passability = new Passability(
            new RouteGrid(Width, Depth, Rule, cells), new StepCost(new ToblerTable(), 1_000));
        var random = new Random(seed);
        var labels = new List<int[]>();
        for (var step = 1; step <= 120; step++)
        {
            var cell = (X: random.Next(Width), Z: random.Next(Depth));
            if (!cells.Closed.Remove(cell))
            {
                cells.Closed.Add(cell);
            }

            dirty.Cells = [new CellIndex((cell.Z * Width) + cell.X)];
            new RouteGridProcess(passability, dirty).Run(new(step, 60, default, default, step, One, ClosesDay: false));
            AssertMatchesFloodFill(passability);
            labels.Add(Labels(passability));
        }

        return labels;
    }

    private static int[] Labels(Passability passability) =>
        [.. Enumerable.Range(0, Width * Depth).Select(i => passability.ZoneOf(new(i)).Value)];

    private static void AssertMatchesFloodFill(Passability passability)
    {
        var expected = new int[Width * Depth];
        Array.Fill(expected, -1);
        for (var start = 0; start < expected.Length; start++)
        {
            if (expected[start] != -1 || passability.ZoneOf(new(start)) == ZoneId.None)
            {
                continue;
            }

            var queue = new Queue<int>([start]);
            expected[start] = start;
            while (queue.Count > 0)
            {
                var from = queue.Dequeue();
                foreach (var to in Neighbours(from).Where(to => expected[to] == -1 && passability.CanStep(new(from), new(to))))
                {
                    expected[to] = start;
                    queue.Enqueue(to);
                }
            }
        }

        Assert.Equal(expected, Labels(passability));
        var mainland = expected.Where(label => label >= 0).GroupBy(label => label)
            .OrderByDescending(g => g.Count()).ThenBy(g => g.Key).FirstOrDefault();
        foreach (var label in expected.Where(label => label >= 0).Distinct())
        {
            Assert.Equal(label == mainland?.Key, passability.IsMainland(new(label)));
        }
    }

    private static IEnumerable<int> Neighbours(int index)
    {
        var (x, z) = (index % Width, index / Width);
        for (var dz = -1; dz <= 1; dz++)
        {
            for (var dx = -1; dx <= 1; dx++)
            {
                var (nx, nz) = (x + dx, z + dz);
                if ((dx != 0 || dz != 0) && nx >= 0 && nx < Width && nz >= 0 && nz < Depth)
                {
                    yield return (nz * Width) + nx;
                }
            }
        }
    }

    private void BuildWall(int column, int? gapAt = null)
    {
        for (var z = 0; z < Depth; z++)
        {
            if (z != gapAt)
            {
                _cells.Closed.Add((column, z));
            }
        }
    }

    private static NodeId Node(int x, int z) => new((z * Width) + x);

    private Passability Create() =>
        new(new RouteGrid(Width, Depth, Rule, _cells), new StepCost(new ToblerTable(), 1_000));

    private void Run(Passability passability, long step, params (int X, int Z)[] dirty)
    {
        _dirty.Cells = dirty.Select(cell => new CellIndex(Node(cell.X, cell.Z).Value)).ToArray();
        new RouteGridProcess(passability, _dirty).Run(new(step, 60, default, default, step, One, ClosesDay: false));
    }

    private sealed class Dirty : IRouteDirtyCells
    {
        public CellIndex[] Cells { get; set; } = [];

        public ReadOnlySpan<CellIndex> OfThisStep() => Cells;
    }

    private sealed class FlatCells : IRouteCellSource
    {
        public HashSet<(int X, int Z)> Closed { get; } = [];

        public bool HasEastWall(int x, int z) => false;

        public bool HasSouthWall(int x, int z) => false;

        public CellOccupancy Occupancy(int x, int z) =>
            Closed.Contains((x, z)) ? CellOccupancy.NoWalking : CellOccupancy.None;

        public bool IsWaterImpassable(int x, int z) => false;

        public bool IsWading(int x, int z) => false;

        public int WalkedHeightTenthMm(int x, int z) => 0;

        public bool IsBuiltRoad(int x, int z) => false;

        public bool IsSameBuiltRoad(int x, int z, int otherX, int otherZ) => false;

        public bool IsMuddy(int x, int z) => false;

        public Ratio SurfaceFactor(int x, int z) => new(1, 1);

        public Ratio VegetationFactor(int x, int z) => new(1, 1);
    }
}
