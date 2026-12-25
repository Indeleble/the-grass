using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using Xunit;

namespace TheGrass.Presentation.Tests.View;

// Story render-del-terreno-y-camara 022: the distance field of the roads, one tile per chunk.
public sealed class RoadFieldTests(ITestOutputHelper output)
{
    private const int ChunkSideMm = 32_000;
    private const int Chunks = 3;
    private const int Width = 3_000;
    private const int Middle = 16_000;

    private static readonly RoadFieldSettings Settings = new(ChunkSideMm, 500, 2_000);
    private static readonly RoadFieldSection Road = Section(1, RoadFieldKind.Built, (4_000, Middle), (28_000, Middle));

    private readonly ITestOutputHelper _output = output;

    // CA-H022-1
    [Fact]
    public void Generate_OnTheAxis_IsNegativeByHalfTheWidth()
    {
        var tile = Tile(0, 0, Road);

        Assert.Equal(-1_500f, tile.DistanceMm(Middle / 500, Middle / 500));
    }

    // CA-H022-1
    [Fact]
    public void Generate_OutsideTheRoad_IsTheDistanceToItsEdge()
    {
        var tile = Tile(0, 0, Road);

        Assert.Equal(1_000f, tile.DistanceMm(Middle / 500, (Middle + 2_500) / 500));
    }

    // CA-H022-1
    [Fact]
    public void Generate_FarFromTheRoad_IsKeptAtTheMargin()
    {
        var tile = Tile(0, 0, Road);

        Assert.Equal(Settings.MarginMm, tile.DistanceMm(Middle / 500, 0));
    }

    // CA-H022-1
    [Fact]
    public void Generate_ChunkWithoutRoad_HasNoTile()
    {
        Assert.Null(RoadFieldTile.Generate(Settings, 2, 2, [Road]));
    }

    // CA-H022-1
    [Fact]
    public void Generate_RoadJustBeyondTheMargin_HasNoTile()
    {
        var far = Section(2, RoadFieldKind.Built, (0, ChunkSideMm + 1_500 + Settings.MarginMm + 1), (ChunkSideMm, ChunkSideMm + 1_500 + Settings.MarginMm + 1));

        Assert.Null(RoadFieldTile.Generate(Settings, 0, 0, [far]));
    }

    // CA-H022-3
    [Theory]
    [InlineData(RoadFieldKind.Built)]
    [InlineData(RoadFieldKind.InWorks)]
    public void Generate_SecondChannel_TellsTheKindOfTheNearestRoad(RoadFieldKind kind)
    {
        var tile = Tile(0, 0, Section(1, kind, (4_000, Middle), (28_000, Middle)));

        Assert.Equal(kind, tile.KindAt(Middle / 500, Middle / 500));
    }

    // CA-H022-3
    [Fact]
    public void Generate_BuiltAndInWorksSideBySide_EachKeepsItsOwnKind()
    {
        var built = Section(1, RoadFieldKind.Built, (4_000, 8_000), (28_000, 8_000));
        var inWorks = Section(2, RoadFieldKind.InWorks, (4_000, 24_000), (28_000, 24_000));
        var tile = Tile(0, 0, built, inWorks);

        Assert.Equal(RoadFieldKind.Built, tile.KindAt(16, 16));
        Assert.Equal(RoadFieldKind.InWorks, tile.KindAt(16, 48));
    }

    // CA-H022-4
    [Fact]
    public void Generate_NeighbouringTiles_AgreeOnTheirCommonEdge()
    {
        var crossing = Section(1, RoadFieldKind.InWorks, (20_000, 10_000), (44_000, 22_000));
        var west = Tile(0, 0, crossing);
        var east = Tile(1, 0, crossing);

        var last = west.SamplesPerSide - 1;
        for (var z = 0; z <= last; z++)
        {
            Assert.Equal(west.DistanceMm(last, z), east.DistanceMm(0, z));
            Assert.Equal(west.KindAt(last, z), east.KindAt(0, z));
        }
    }

    // CA-H022-4
    [Fact]
    public void Generate_JunctionOfThreeBranches_LeavesNoHoleInsideAnyOfThem()
    {
        var centre = (Middle, Middle);
        var branches = new[] { (4_000, Middle), (28_000, Middle), (Middle, 28_000) }
            .Select((end, index) => Section(index + 1, RoadFieldKind.Built, centre, end))
            .ToArray();
        var tile = Tile(0, 0, branches);

        Assert.Equal(-1_500f, tile.DistanceMm(Middle / 500, Middle / 500));
        Assert.All(
            Enumerable.Range(0, 20),
            step =>
            {
                Assert.True(tile.DistanceMm((Middle / 500) + step, Middle / 500) < 0);
                Assert.True(tile.DistanceMm(Middle / 500, (Middle / 500) + step) < 0);
            });
    }

    // CA-H022-2
    [Theory]
    [InlineData(PublishedRoadSectionState.Built, false, RoadFieldKind.Built)]
    [InlineData(PublishedRoadSectionState.UnderConstruction, true, RoadFieldKind.InWorks)]
    [InlineData(PublishedRoadSectionState.Cut, true, RoadFieldKind.Built)]
    [InlineData(PublishedRoadSectionState.BeingReplaced, true, RoadFieldKind.Built)]
    [InlineData(PublishedRoadSectionState.Dismantling, true, RoadFieldKind.Built)]
    [InlineData(PublishedRoadSectionState.Blocked, true, RoadFieldKind.InWorks)]
    [InlineData(PublishedRoadSectionState.Blocked, false, RoadFieldKind.None)]
    [InlineData(PublishedRoadSectionState.ConfirmedNotStarted, false, RoadFieldKind.None)]
    [InlineData(PublishedRoadSectionState.Cancelled, false, RoadFieldKind.None)]
    [InlineData(PublishedRoadSectionState.Split, false, RoadFieldKind.None)]
    [InlineData(PublishedRoadSectionState.Dismantled, false, RoadFieldKind.None)]
    [InlineData(PublishedRoadSectionState.Replaced, false, RoadFieldKind.None)]
    public void KindOf_DrawsOnlyTheStatesThatHaveARoadOnTheGround(
        PublishedRoadSectionState state, bool hasStarted, RoadFieldKind expected)
    {
        Assert.Equal(expected, RoadFieldSection.KindOf(state, hasStarted));
    }

    // CA-H022-5
    [Fact]
    public void Update_FirstTime_MarksTheChunksTheRoadReaches()
    {
        var tracker = Tracker();

        Assert.Equal([0, 1], tracker.Update([Section(1, RoadFieldKind.Built, (20_000, Middle), (44_000, Middle))]));
    }

    // CA-H022-5
    [Fact]
    public void Update_SameNetwork_MarksNothing()
    {
        var tracker = Tracker();
        tracker.Update([Road]);

        Assert.Empty(tracker.Update([Road with { Axis = [.. Road.Axis] }]));
    }

    // CA-H022-5
    [Fact]
    public void Update_AddedSection_MarksOnlyItsChunks()
    {
        var tracker = Tracker();
        tracker.Update([Road]);
        var added = Section(2, RoadFieldKind.Built, (Middle, 4 * ChunkSideMm / 3), (Middle, 3 * ChunkSideMm / 2));

        Assert.Equal([3], tracker.Update([Road, added]));
    }

    // CA-H022-5
    [Fact]
    public void Update_RemovedSection_MarksItsChunks()
    {
        var tracker = Tracker();
        tracker.Update([Road]);

        Assert.Equal([0], tracker.Update([]));
    }

    // CA-H022-5
    [Fact]
    public void Update_ChangedWidthOrKind_MarksTheChunksOfTheSection()
    {
        var tracker = Tracker();
        tracker.Update([Road]);

        Assert.Equal([0], tracker.Update([Road with { WidthMm = Width + 500 }]));
        Assert.Equal([0], tracker.Update([Road with { WidthMm = Width + 500, Kind = RoadFieldKind.InWorks }]));
    }

    // CA-H022-5
    [Fact]
    public void Update_ChangedSection_MarksTheChunksOfBothTheOldAndTheNewAxis()
    {
        var tracker = Tracker();
        tracker.Update([Road]);
        var moved = Section(1, RoadFieldKind.Built, (Middle, 4_000), (Middle, 3 * ChunkSideMm / 2));

        Assert.Equal([0, 3], tracker.Update([moved]));
    }

    // CA-H022-5: the chunks left unmarked are the ones whose tile is the same, so the marked ones are enough.
    [Fact]
    public void Update_UnmarkedChunks_HaveTheSameTileBeforeAndAfter()
    {
        var before = new[] { Road, Section(2, RoadFieldKind.InWorks, (40_000, 40_000), (60_000, 40_000)) };
        var after = new[] { Road with { WidthMm = 5_000 }, before[1] };
        var tracker = Tracker();
        tracker.Update(before);
        var marked = tracker.Update(after);

        var unmarked = Enumerable.Range(0, Chunks * Chunks).Except(marked).ToList();
        Assert.NotEmpty(marked);
        Assert.All(unmarked, chunk => AssertSameTile(Generate(before, chunk), Generate(after, chunk)));
    }

    // CA-H022-6
    [Fact]
    public void Update_VanishedSection_LeavesNoTileInTheChunksThatLoseTheirRoad()
    {
        var tracker = Tracker();
        tracker.Update([Road]);

        var marked = tracker.Update([]);

        Assert.All(marked, chunk => Assert.Null(Generate([], chunk)));
        Assert.NotEmpty(marked);
    }

    // CA-H023c-5
    [Fact]
    public void ReachWith_AllocatesNothing()
    {
        var road = LongRoad(1_000);
        var expected = road.ReachWith(Settings.MarginMm);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var reach = road.ReachWith(Settings.MarginMm);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(expected, reach);
        Assert.Equal(0, allocated);
    }

    // CA-H023c-5
    [Fact]
    public void Generate_ChunkThatNoRoadTouches_AllocatesNothing()
    {
        IReadOnlyList<RoadFieldSection> sections = [Road, Road with { Id = 2 }];
        Assert.Null(Generate(sections, 8));

        var before = GC.GetAllocatedBytesForCurrentThread();
        var tile = Generate(sections, 8);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Null(tile);
        Assert.Equal(0, allocated);
    }

    // CA-H023c-5: a tile only looks at the part of a road that reaches it, and that changes nothing in it.
    [Fact]
    public void Generate_LongRoad_IsTheSameTileAsThatOfItsPartNearTheChunk()
    {
        var whole = LongRoad(1_000);
        var near = whole with { Axis = [.. whole.Axis.Take(40)] };

        AssertSameTile(Generate([near], 0), Generate([whole], 0));
    }

    // CA-H023c-5: at the same distance of both, the built road shows whatever the order of the sections.
    [Fact]
    public void Generate_BuiltAndInWorksAtTheSameDistance_BuiltWinsInAnyOrder()
    {
        var inWorks = Road with { Id = 2, Kind = RoadFieldKind.InWorks };

        Assert.Equal(RoadFieldKind.Built, Tile(0, 0, Road, inWorks).KindAt(Middle / 500, Middle / 500));
        Assert.Equal(RoadFieldKind.Built, Tile(0, 0, inWorks, Road).KindAt(Middle / 500, Middle / 500));
    }

    // CA-H023c-5: a measurement for the record of the story, not a limit.
    [Theory]
    [InlineData(1_000)]
    [InlineData(10_000)]
    public void Generate_LongRoad_IsMeasured(int axisPoints)
    {
        const int Warmups = 5;
        const int Runs = 21;
        var road = LongRoad(axisPoints);
        var times = new List<double>();
        for (var run = 0; run < Warmups + Runs; run++)
        {
            var clock = Stopwatch.StartNew();
            Assert.NotNull(Generate([road], 0));
            if (run >= Warmups)
            {
                times.Add(clock.Elapsed.TotalMilliseconds);
            }
        }

        times.Sort();
        _output.WriteLine($"{axisPoints} axis points: median {times[Runs / 2]:F3} ms, worst {times[^1]:F3} ms");
    }

    private static RoadFieldTile? Generate(IReadOnlyList<RoadFieldSection> sections, int chunk) =>
        RoadFieldTile.Generate(Settings, chunk % Chunks, chunk / Chunks, sections);

    private static void AssertSameTile(RoadFieldTile? left, RoadFieldTile? right)
    {
        Assert.Equal(left is null, right is null);
        if (left is null || right is null)
        {
            return;
        }

        for (var z = 0; z < left.SamplesPerSide; z++)
        {
            for (var x = 0; x < left.SamplesPerSide; x++)
            {
                Assert.Equal(left.DistanceMm(x, z), right.DistanceMm(x, z));
                Assert.Equal(left.KindAt(x, z), right.KindAt(x, z));
            }
        }
    }

    private static RoadFieldTile Tile(int chunkX, int chunkZ, params RoadFieldSection[] sections) =>
        RoadFieldTile.Generate(Settings, chunkX, chunkZ, sections) ?? throw new Xunit.Sdk.XunitException("No tile.");

    private static RoadFieldTracker Tracker() => new(Settings, Chunks, Chunks);

    // An axis of points a metre apart that crosses the first chunk and goes on far beyond the map.
    private static RoadFieldSection LongRoad(int axisPoints) => new(
        1, Width, RoadFieldKind.Built, [.. Enumerable.Range(0, axisPoints).Select(i => new Mm2(i * 1_000, Middle + (i % 2 * 100)))]);

    private static RoadFieldSection Section(long id, RoadFieldKind kind, (int X, int Z) start, (int X, int Z) end) =>
        new(id, Width, kind, [new Mm2(start.X, start.Z), new Mm2(end.X, end.Z)]);
}
