using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Preview;

// Story herramientas-de-trazado 015a: the readers of a capture give what the readers of the state give.
public sealed class CaptureReadersTests
{
    private const int ChunkSide = 16;
    private const int MapSide = 2 * ChunkSide;
    private const int Cells = MapSide * MapSide;
    private const int Surface = 100_000;
    private const byte Earth = 0;
    private const byte Rock = 1;
    private const long CapturedStep = 42;

    private const int Middle = (5 * MapSide) + 5;
    private const int Stacked = (20 * MapSide) + 20;
    private const int Unchanged = (25 * MapSide) + 3;

    private static readonly GridShape Shape = new(MapSide, MapSide, ChunkSide);

    private readonly TerrainGrid _grid = new(Terrain());
    private readonly RoadNetwork _network = new(4, 4, 64_000);
    private readonly PublisherRegistry _registry = new();
    private readonly RoadSectionId _first, _second, _third;
    private long _step;

    // Sloping relief, two fills stacked on one cell, a channel and a road network with sections in several states.
    public CaptureReadersTests()
    {
        _registry.Register(new RoadNetworkPublisher(_network));
        var road = _network.AddRoad();
        var (west, centre, east, south) = (new Mm2(10_000, 100_000), new Mm2(100_000, 100_000),
            new Mm2(200_000, 100_000), new Mm2(100_000, 220_000));
        var nodes = new[] { west, centre, east, south }
            .Select((at, i) => (Id: _network.AddNode(at, 10 * (i + 1)), At: at)).ToArray();
        _first = Add(road, nodes[0], nodes[1]);
        _second = Add(road, nodes[1], nodes[2]);
        _third = _network.AddSection(new(
            road, nodes[1].Id, nodes[3].Id, 3, 2_500, RoadPlanMode.Curve, RoadProfileMode.FixedGrade,
            new Stroke([new(centre), new(south)], [new Primitive(5_000)])));
        _network.Transition(_first, RoadSectionState.UnderConstruction);
        _network.Transition(_first, RoadSectionState.Blocked);
        _network.Transition(_second, RoadSectionState.Cancelled);
        var editor = new TerrainEditor(_grid);
        var channel = new FaceChannelRow(Shape.EastFace(new CellIndex(Middle)), 40, 3_000, 2_000, 1000, false);
        Assert.Empty(editor.Apply(TerrainEdit.ChannelPlacement(new[] { channel })));
    }

    [Fact]
    public void WorldCapture_KeepsTheStepTheShapeAndTheReferencesItWasGiven()
    {
        var published = PublishedObjects();

        var capture = new WorldCapture(CapturedStep, Shape, ChunksOfTheMap(), published);

        Assert.Equal(CapturedStep, capture.Step);
        Assert.Same(Shape, capture.Shape);
        Assert.Same(published.Roads, capture.Roads);
        Assert.Same(published.Earthworks, capture.Earthworks);
        Assert.Equal(Shape.ChunkCount, capture.Chunks.Count);
        Assert.Equal(Enumerable.Range(0, Shape.ChunkCount), capture.Chunks.Select(chunk => chunk.Chunk.Value));
    }

    [Fact]
    public void WorldCapture_IsACopy_ALayerChangedAfterwardsDoesNotShowInTheReaders()
    {
        var relief = new int[ChunkDeltaSet.ValuesPerChunk];
        var (ground, column) = LayersOf(new TerrainChunk(0));
        Array.Copy(ground.Relief, relief, relief.Length);
        var capture = new WorldCapture(
            CapturedStep, Shape, [new CapturedChunk(new TerrainChunk(0), ground, column)], PublishedObjects());
        var cell = new CellIndex(0);
        var before = new CaptureTerrainReader(capture).Surface(cell);

        ground.Relief[0] = before.Units + 1;

        Assert.Equal(relief[0], new CaptureTerrainReader(capture).Surface(cell).Units);
    }

    [Fact]
    public void RoadReader_GivesTheNodesSectionsAxesAndSectionsNearOfTheNetworkOfTheState()
    {
        var reader = new CaptureRoadReader(Capture());

        foreach (var id in _network.NodeIds)
        {
            Assert.Equal(_network.Node(id), reader.Node(id));
        }

        foreach (var id in _network.SectionIds)
        {
            var (expected, read) = (_network.Section(id), reader.Section(id));
            Assert.Equal(
                (expected.Id, expected.Road, expected.Start, expected.End, expected.TypeId, expected.WidthMm),
                (read.Id, read.Road, read.Start, read.End, read.TypeId, read.WidthMm));
            Assert.Equal(
                (expected.PlanMode, expected.ProfileMode, expected.Condition),
                (read.PlanMode, read.ProfileMode, read.Condition));
            Assert.Equal(_network.Axis(id).ToArray(), reader.Axis(id).ToArray());
        }
    }

    [Theory]
    [InlineData(0, 0, 256_000, 256_000)]
    [InlineData(-50_000, -50_000, 500_000, 500_000)]
    [InlineData(0, 70_000, 40_000, 110_000)]
    [InlineData(70_000, 200_000, 120_000, 250_000)]
    [InlineData(200_000, 0, 250_000, 30_000)]
    public void RoadReader_SectionsNear_GivesWhatTheNetworkOfTheStateGivesInTheSameOrder(
        int minX, int minZ, int maxX, int maxZ)
    {
        var (min, max) = (new Mm2(minX, minZ), new Mm2(maxX, maxZ));

        var near = new CaptureRoadReader(Capture()).SectionsNear(min, max);

        Assert.Equal(_network.SectionsNear(min, max), near);
    }

    [Fact]
    public void TerrainReader_GivesTheSurfaceOccupancyAndLockOfEveryCellOfTheChunks()
    {
        var reader = new CaptureTerrainReader(Capture());

        Assert.Equal(Shape, reader.Shape);
        for (var value = 0; value < Cells; value++)
        {
            var cell = new CellIndex(value);
            Assert.Equal((_grid.Surface(cell), _grid.Occupancy(cell), _grid.IsColumnLocked(cell)),
                (reader.Surface(cell), reader.Occupancy(cell), reader.IsColumnLocked(cell)));
        }

        Assert.True(reader.IsColumnLocked(new CellIndex(Middle)));
        Assert.True(reader.Occupancy(new CellIndex(Middle)).HasFlag(CellOccupancy.ChannelCell));
    }

    [Fact]
    public void TerrainReader_GivesTheColumnOfEveryCellOfTheChunks()
    {
        var reader = new CaptureTerrainReader(Capture());

        for (var value = 0; value < Cells; value++)
        {
            var cell = new CellIndex(value);
            AssertSameColumn(_grid, reader, cell);
        }

        Assert.Equal(2, reader.Column(new CellIndex(Stacked)).FillCount);
        Assert.Equal(0, reader.Column(new CellIndex(Unchanged)).FillCount);
    }

    [Fact]
    public void TerrainReader_ACellOfAChunkNotCaptured_ThrowsNamingTheChunkAndNeverDefaults()
    {
        var capture = new WorldCapture(
            CapturedStep, Shape, [CapturedChunkOf(new TerrainChunk(0))], PublishedObjects());
        var reader = new CaptureTerrainReader(capture);
        var outside = new CellIndex(Stacked);
        var chunk = Shape.ChunkOf(outside);

        Assert.Equal(3, chunk.Value);
        Assert.Contains("chunk 3", Assert.Throws<InvalidOperationException>(() => reader.Surface(outside)).Message);
        Assert.Throws<InvalidOperationException>(() => reader.Occupancy(outside));
        Assert.Throws<InvalidOperationException>(() => reader.IsColumnLocked(outside));
        Assert.Throws<InvalidOperationException>(() => reader.Column(outside));
        Assert.Contains("chunk 3", Assert.Throws<InvalidOperationException>(() => capture.Chunk(chunk)).Message);
    }

    [Fact]
    public void CapturedChunk_ACellWithMoreFillsThanLayers_IsRefused()
    {
        var (ground, column) = LayersOf(new TerrainChunk(3));

        Assert.Throws<ArgumentException>(
            () => new CapturedChunk(new TerrainChunk(3), ground, column with { FillsByDepth = [] }));
    }

    // CA-H032-5: the layers handed over are kept, not copied again, and are still checked.
    [Fact]
    public void CapturedChunk_TakingOwnership_KeepsTheLayersItIsGiven_AndStillChecksThem()
    {
        var (ground, column) = LayersOf(new TerrainChunk(0));

        var owned = CapturedChunk.TakingOwnership(new TerrainChunk(0), ground, column);
        ground.Relief[0] = 12_345;

        Assert.Equal(12_345, owned.Surface(0).Units);
        Assert.Throws<ArgumentException>(
            () => CapturedChunk.TakingOwnership(new TerrainChunk(0), ground with { Occupancy = new byte[3] }, column));
        var (stacked, deepColumn) = LayersOf(new TerrainChunk(3));
        Assert.Throws<ArgumentException>(
            () => CapturedChunk.TakingOwnership(new TerrainChunk(3), stacked, deepColumn with { FillsByDepth = [] }));
    }

    // CA-H033-1: a stroke has two points at least, so a section with no usable axis reads as the line between its
    // nodes.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void Section_WithAnAxisOfLessThanTwoDistinctPoints_IsTheStraightLineBetweenItsNodes_AndNeverThrows(
        int axisPoints)
    {
        var (start, end) = (new Mm2(0, 0), new Mm2(10_000, 0));
        var roads = new PublishedRoadNetwork(
            [new PublishedRoadNode(1, start, 0), new PublishedRoadNode(2, end, 0)],
            [new PublishedRoadSection(
                10, 1, 1, 2, 0, 2_000, PublishedRoadPlanMode.Straight, PublishedRoadProfileMode.FollowTerrain,
                PublishedRoadSectionState.Cancelled, HasStarted: false, IsCut: false)],
            [Enumerable.Repeat(start, axisPoints).ToArray()],
            [new HashSet<Mm2>()],
            (1, 1, 64_000, [[10]]));
        var capture = new WorldCapture(
            CapturedStep, Shape, [], new CapturedObjects(roads, new PublishedEarthworks([], [], [], [], 0)));

        var stroke = new CaptureRoadReader(capture).Section(new RoadSectionId(10)).Stroke;

        Assert.Equal([start, end], stroke.Points.ToArray().Select(point => point.Position));
        Assert.Single(stroke.Primitives.ToArray());
    }

    // CA-H036-1, CA-H036-2 and CA-H036-3: a section with no length has no geometry to query, so the query leaves it
    // out and still gives the normal ones.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void SectionsNear_ASectionWhoseNodesCoincideAndHasNoAxisToSpeakOf_IsLeftOut_AndNeverThrows(int axisPoints)
    {
        var (spot, far) = (new Mm2(5_000, 5_000), new Mm2(20_000, 5_000));
        var roads = new PublishedRoadNetwork(
            [new PublishedRoadNode(1, spot, 0), new PublishedRoadNode(2, spot, 0), new PublishedRoadNode(3, far, 0)],
            [
                new PublishedRoadSection(
                    10, 1, 1, 2, 0, 2_000, PublishedRoadPlanMode.Straight, PublishedRoadProfileMode.FollowTerrain,
                    PublishedRoadSectionState.Built, HasStarted: true, IsCut: false),
                new PublishedRoadSection(
                    11, 1, 2, 3, 0, 2_000, PublishedRoadPlanMode.Straight, PublishedRoadProfileMode.FollowTerrain,
                    PublishedRoadSectionState.Built, HasStarted: true, IsCut: false),
            ],
            [Enumerable.Repeat(spot, axisPoints).ToArray(), [spot, far]],
            [new HashSet<Mm2>(), new HashSet<Mm2>()],
            (1, 1, 64_000, [[10, 11]]));
        var capture = new WorldCapture(
            CapturedStep, Shape, [], new CapturedObjects(roads, new PublishedEarthworks([], [], [], [], 0)));
        var reader = new CaptureRoadReader(capture);

        var near = reader.SectionsNear(new Mm2(0, 0), new Mm2(30_000, 10_000));

        Assert.Equal([new RoadSectionId(11)], near);
        Assert.Equal(2, reader.Section(new RoadSectionId(11)).Stroke.Points.Length);
    }

    [Fact]
    public void Readers_OfferNoWater_AndNoReadingTheTaxationDoesNotUse()
    {
        IWorldReaders readers = new CaptureReaders(Capture());

        Assert.Null(readers.Water);
        Assert.IsType<CaptureRoadReader>(readers.Roads);
        Assert.IsType<CaptureTerrainReader>(readers.Terrain);
        Assert.Throws<NotSupportedException>(() => readers.Terrain.Channels(new TerrainChunk(0)));
        Assert.Throws<NotSupportedException>(() => readers.Terrain.ObstacleRises(new TerrainChunk(0)));
        // A capture built without ditches does not know which faces have a canal.
        Assert.Throws<NotSupportedException>(() => readers.Terrain.TryGetChannel(new FaceIndex(0), out _));
    }

    private static InitialTerrain Terrain()
    {
        var surfaces = Enumerable.Range(0, Cells).Select(cell => Surface + ((cell % MapSide) * 10)).ToArray();

        return new()
        {
            Shape = Shape,
            SubstrateIds = ["substrate.earth", "substrate.rock"],
            Surface = surfaces,
            ReferenceSurface = surfaces,
            TopLayerSubstrate = Enumerable.Repeat(Earth, Cells).ToArray(),
            BottomSubstrate = Enumerable.Repeat(Rock, Cells).ToArray(),
            BottomTop = Enumerable.Repeat(90_000, Cells).ToArray(),
            Occupancy = new byte[Cells],
            FillStrata =
            [
                new FillStratumRow(new CellIndex(Stacked), Rock, 500, HasSoil: false),
                new FillStratumRow(new CellIndex(Stacked), Earth, 300, HasSoil: true),
            ],
        };
    }

    private static void AssertSameColumn(TerrainGrid expected, CaptureTerrainReader actual, CellIndex cell)
    {
        var want = expected.Column(cell);
        var got = actual.Column(cell);
        Assert.Equal(
            (want.TopLayerSubstrate, want.TopLayerThickness, want.BottomSubstrate, want.BottomTop, want.FillCount),
            (got.TopLayerSubstrate, got.TopLayerThickness, got.BottomSubstrate, got.BottomTop, got.FillCount));
        for (var depth = 0; depth < want.FillCount; depth++)
        {
            Assert.Equal(want.FillFromTop(depth), got.FillFromTop(depth));
        }
    }

    private RoadSectionId Add(RoadId road, (RoadNodeId Id, Mm2 At) start, (RoadNodeId Id, Mm2 At) end) =>
        _network.AddSection(new(
            road, start.Id, end.Id, 0, 4_000, RoadPlanMode.Straight, RoadProfileMode.FollowTerrain,
            new Stroke([new(start.At), new(end.At)], [default(Primitive)])));

    private WorldCapture Capture() => new(CapturedStep, Shape, ChunksOfTheMap(), PublishedObjects());

    private CapturedObjects PublishedObjects()
    {
        var context = default(StepContext) with { Step = ++_step };
        _registry.Publish(in context);
        Assert.True(_registry.View.TryTakeNext(out var publication));
        var roads = Assert.Single(publication.Shared<PublishedRoadNetwork>().ToArray());
        _registry.View.Release(publication);

        return new(roads, new PublishedEarthworks([], [], [], [], 0));
    }

    private List<CapturedChunk> ChunksOfTheMap() =>
        [.. Enumerable.Range(0, Shape.ChunkCount).Select(chunk => CapturedChunkOf(new TerrainChunk(chunk)))];

    private CapturedChunk CapturedChunkOf(TerrainChunk chunk)
    {
        var (ground, column) = LayersOf(chunk);

        return new CapturedChunk(chunk, ground, column);
    }

    // Read cell by cell from the state, as the replica of the view will hold them.
    private (ChunkGroundLayers Ground, ChunkColumnLayers Column) LayersOf(TerrainChunk chunk)
    {
        var count = ChunkDeltaSet.ValuesPerChunk;
        var (relief, occupancy, locks) = (new int[count], new byte[count], new byte[count]);
        var (topSubstrate, topThickness, bottomSubstrate) = (new byte[count], new int[count], new byte[count]);
        var (bottomTop, fillCount) = (new int[count], new ushort[count]);
        var fills = new List<ColumnFill[]>();
        var first = ((chunk.Value / Shape.ChunksX) * ChunkSide * MapSide) + ((chunk.Value % Shape.ChunksX) * ChunkSide);
        for (var slot = 0; slot < count; slot++)
        {
            var cell = new CellIndex(first + ((slot / ChunkSide) * MapSide) + (slot % ChunkSide));
            relief[slot] = _grid.Surface(cell).Units;
            occupancy[slot] = (byte)_grid.Occupancy(cell);
            locks[slot] = _grid.IsColumnLocked(cell) ? (byte)1 : (byte)0;
            var column = _grid.Column(cell);
            (topSubstrate[slot], topThickness[slot]) = (column.TopLayerSubstrate, column.TopLayerThickness);
            (bottomSubstrate[slot], bottomTop[slot]) = (column.BottomSubstrate, column.BottomTop.Units);
            fillCount[slot] = (ushort)column.FillCount;
            for (var depth = 0; depth < column.FillCount; depth++)
            {
                while (fills.Count <= depth)
                {
                    fills.Add(new ColumnFill[count]);
                }

                var fill = column.FillFromTop(depth);
                fills[depth][slot] = new ColumnFill(fill.Substrate, fill.HasSoil, fill.Thickness);
            }
        }

        return (new(relief, occupancy, locks),
            new(topSubstrate, topThickness, bottomSubstrate, bottomTop, fillCount, fills));
    }
}
