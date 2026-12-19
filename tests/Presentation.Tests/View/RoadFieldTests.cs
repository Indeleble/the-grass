using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using Xunit;

namespace TheGrass.Presentation.Tests.View;

// Story render-del-terreno-y-camara 022: the distance field of the roads, one tile per chunk.
public sealed class RoadFieldTests
{
    private const int ChunkSideMm = 32_000;
    private const int Chunks = 3;
    private const int Width = 3_000;
    private const int Middle = 16_000;

    private static readonly RoadFieldSettings Settings = new(ChunkSideMm, 500, 2_000);
    private static readonly RoadFieldSection Road = Section(1, RoadFieldKind.Built, (4_000, Middle), (28_000, Middle));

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

    private static RoadFieldTile? Generate(IEnumerable<RoadFieldSection> sections, int chunk) =>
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

    private static RoadFieldSection Section(long id, RoadFieldKind kind, (int X, int Z) start, (int X, int Z) end) =>
        new(id, Width, kind, [new Mm2(start.X, start.Z), new Mm2(end.X, end.Z)]);
}
