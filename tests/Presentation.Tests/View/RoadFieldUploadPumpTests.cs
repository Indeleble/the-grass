using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Presentation.Tests.View;

// How the road tiles reach the drawn terrain, a capped batch per frame (render-del-terreno-y-camara 023a).
public class RoadFieldUploadPumpTests
{
    private const int ChunksX = 4;
    private const int TilesPerFrameMax = 2;

    private static readonly RoadFieldSettings Settings = new(4_000, 500, 2_000);

    private readonly RoadFieldTracker _tracker = new(Settings, ChunksX, 1);
    private readonly RoadFieldUploadPump _pump = new(Settings, ChunksX, 1, TilesPerFrameMax);
    private readonly RecordingRoadTarget _target = new();

    // CA-H023a-1
    [Fact]
    public void UploadFrame_MarkedChunk_IsWrittenWithItsTileAndCommittedOnce()
    {
        _pump.Mark([1]);

        _pump.UploadFrame([Road(0, 2_000, 15_000)], _target);

        Assert.Equal([1], _target.Written);
        Assert.Equal(1, _target.Commits);
        Assert.Empty(_target.Removed);
    }

    // CA-H023a-2
    [Fact]
    public void UploadFrame_MoreMarkedThanTheCap_UploadsTheCapEachFrameUntilAllAreUp()
    {
        var sections = new[] { Road(0, 2_000, 15_000) };
        _pump.Mark(_tracker.Update(sections));

        var perFrame = Enumerable.Range(0, 3).Select(_ => _pump.UploadFrame(sections, _target)).ToArray();

        Assert.Equal([2, 2, 0], perFrame);
        Assert.Equal([0, 1, 2, 3], _target.Written.Order());
    }

    // CA-H023a-2
    [Fact]
    public void UploadFrame_ChunkThatTheTrackerDidNotMark_IsNotUploaded()
    {
        var sections = new[] { Road(0, 2_000, 15_000) };
        _pump.Mark([2]);

        _pump.UploadFrame(sections, _target);

        Assert.Equal([2], _target.Written);
    }

    // CA-H023a-3
    [Fact]
    public void UploadFrame_ChunkLeftWithoutRoad_ArrivesAsRemoved()
    {
        var sections = new[] { Road(0, 2_000, 2_000) };
        _pump.Mark(_tracker.Update(sections));
        _pump.UploadFrame(sections, _target);
        _target.Clear();

        _pump.Mark(_tracker.Update([]));
        _pump.UploadFrame([], _target);

        Assert.Equal([0, 1], _target.Removed.Order());
        Assert.Empty(_target.Written);
        Assert.Equal(1, _target.Commits);
    }

    // CA-H023a-3
    [Fact]
    public void UploadFrame_ChunkMarkedTwiceWhileWaiting_GoesUpOnceWithTheNewestSections()
    {
        _pump.Mark([1]);
        _pump.Mark([1]);
        var newest = new[] { Road(0, 3_000, 15_000) };

        var uploaded = _pump.UploadFrame(newest, _target);

        Assert.Equal(1, uploaded);
        var expected = RoadFieldTile.Generate(Settings, 1, 0, newest)!;
        Assert.Equal(expected.DistanceMm(2, 3), _target.Tiles[1].DistanceMm(2, 3));
    }

    // CA-H023a-4
    [Fact]
    public void UploadFrame_NothingMarked_CallsNothingAndAllocatesNothing()
    {
        IReadOnlyList<RoadFieldSection> sections = [Road(0, 2_000, 15_000)];
        _pump.UploadFrame(sections, _target);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var uploaded = _pump.UploadFrame(sections, _target);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, uploaded);
        Assert.Equal(0, allocated);
        Assert.Equal(0, _target.Calls);
    }

    private static RoadFieldSection Road(int startX, int z, int endX) =>
        new(1, 1_000, RoadFieldKind.Built, [new Mm2(startX, z), new Mm2(endX, z)]);

    private sealed class RecordingRoadTarget : IRoadFieldTarget
    {
        public List<int> Written { get; } = [];

        public List<int> Removed { get; } = [];

        public Dictionary<int, RoadFieldTile> Tiles { get; } = [];

        public int Commits { get; private set; }

        public int Calls => Written.Count + Removed.Count + Commits;

        public void WriteTile(int chunkIndex, RoadFieldTile tile)
        {
            Written.Add(chunkIndex);
            Tiles[chunkIndex] = tile;
        }

        public void RemoveTile(int chunkIndex) => Removed.Add(chunkIndex);

        public void CommitTiles() => Commits++;

        public void Clear()
        {
            Written.Clear();
            Removed.Clear();
            Commits = 0;
        }
    }
}
