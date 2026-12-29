using System;
using System.Collections.Generic;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Presentation.Tests.View;

// The tiles of what has been dug go to the terrain a capped batch per frame (suavizado 006).
public class DugFieldUploadPumpTests
{
    private const int ChunkSide = 16;
    private const int MapSide = 4 * ChunkSide;
    private const int Chunks = 16;

    private static readonly TerrainHeightLayout Layout = new(MapSide, MapSide, ChunkSide, 2f);
    private static readonly GridShape Shape = new(MapSide, MapSide, ChunkSide);

    // A replica with every cell at height zero: a shape whose bottom is zero holds wherever it goes.
    private readonly DugField _field = new(new DugFieldSettings(500, 6_000, BankSlopeRatio: 1, ToeInsetMm: 300), Layout, new MirrorLayer<int>(new LayerId(1), Chunks));
    private readonly RecordingDugTarget _target = new();

    [Fact]
    public void UploadFrame_WithMoreTilesThanTheCap_UploadsTheCapAndTheRestLater()
    {
        var pump = new DugFieldUploadPump(Chunks, 2);
        pump.Mark(Dig(1, (10_000, 22_000), (120_000, 22_000)));

        Assert.Equal(2, pump.UploadFrame(_field, _target));
        Assert.Equal([0, 1], _target.Written);
        Assert.Equal(1, _target.Commits);
        Assert.Equal(2, pump.UploadFrame(_field, _target));
        Assert.Equal([0, 1, 2, 3], _target.Written);
    }

    [Fact]
    public void Mark_OfAChunkThatAlreadyWaits_KeepsItsPlaceAndUploadsItOnce()
    {
        var pump = new DugFieldUploadPump(Chunks, 8);
        Dig(1, (10_000, 22_000), (60_000, 22_000));

        pump.Mark([1, 0]);
        pump.Mark([0, 1]);

        Assert.Equal(2, pump.UploadFrame(_field, _target));
        Assert.Equal([1, 0], _target.Written);
    }

    [Fact]
    public void UploadFrame_OfAChunkWithNothingDugAnyMore_RemovesItsTile()
    {
        var pump = new DugFieldUploadPump(Chunks, 8);
        pump.Mark(Dig(1, (10_000, 22_000), (28_000, 22_000)));
        pump.UploadFrame(_field, _target);
        _field.Take([]);
        pump.Mark(_field.Update());

        pump.UploadFrame(_field, _target);

        Assert.Equal(_target.Written, _target.Removed);
        Assert.Equal(2, _target.Commits);
    }

    [Fact]
    public void UploadFrame_OfATileThatChangedWhileItWaited_UploadsTheNewestOne()
    {
        var pump = new DugFieldUploadPump(Chunks, 8);
        pump.Mark(Dig(1, (10_000, 22_000), (28_000, 22_000)));
        Dig(2, (10_000, 10_000), (28_000, 10_000));

        pump.UploadFrame(_field, _target);

        Assert.Same(_field.TileOf(0), _target.LastTile);
    }

    [Fact]
    public void UploadFrame_OfATileThatDidNotFit_WritesItOnceALayerIsFreed()
    {
        var pump = new DugFieldUploadPump(Chunks, 8);
        _target.LayersFree = 1;
        Dig(1, (10_000, 22_000), (60_000, 22_000));
        pump.Mark([0, 1]);
        pump.UploadFrame(_field, _target);
        Assert.Equal([0], _target.Written);

        // Nothing is freed yet: it is not tried every frame.
        Assert.Equal(0, pump.UploadFrame(_field, _target));

        _target.IsFreed = chunk => chunk == 9;
        pump.Mark([9]);
        pump.UploadFrame(_field, _target);
        pump.UploadFrame(_field, _target);

        Assert.Equal([0, 1], _target.Written);
    }

    [Fact]
    public void UploadFrame_RemovingAChunkThatHadNoLayer_DoesNotTryAgainTheTilesThatDidNotFit()
    {
        var pump = new DugFieldUploadPump(Chunks, 8);
        _target.LayersFree = 0;
        Dig(1, (10_000, 22_000), (28_000, 22_000));
        pump.Mark([0]);
        pump.UploadFrame(_field, _target);
        pump.Mark([9]);

        Assert.Equal(1, pump.UploadFrame(_field, _target));
        Assert.Equal(0, pump.UploadFrame(_field, _target));
        Assert.Equal(1, _target.Refused);
    }

    [Fact]
    public void UploadFrame_WithNothingWaiting_CommitsNothingAndAllocatesNothing()
    {
        var pump = new DugFieldUploadPump(Chunks, 2);
        pump.Mark(Dig(1, (10_000, 22_000), (28_000, 22_000)));
        while (pump.UploadFrame(_field, _target) > 0)
        {
        }

        var commits = _target.Commits;
        IdleFrame(pump);
        var before = GC.GetAllocatedBytesForCurrentThread();

        IdleFrame(pump);

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Equal(commits, _target.Commits);
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(16, 0)]
    public void Constructor_WithoutChunksOrCap_IsRejected(int chunkCount, int tilesPerFrameMax) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new DugFieldUploadPump(chunkCount, tilesPerFrameMax));

    private void IdleFrame(DugFieldUploadPump pump)
    {
        pump.Mark(_field.Update());
        pump.UploadFrame(_field, _target);
    }

    private readonly List<PublishedExcavation> _dug = [];

    // A straight trench of 4 m, added to those already dug.
    private IReadOnlyList<int> Dig(long order, (int X, int Z) from, (int X, int Z) to)
    {
        var shape = new ExcavationShape(
            [new Mm2(from.X, from.Z), new Mm2(to.X, to.Z)], 4_000, new Elevation(0));
        _dug.Add(new PublishedExcavation(
            order, [shape], [.. StrokeBand.Cells(shape.Axis.AsMemory(), shape.WidthMm, Shape)]));
        _field.Take([.. _dug]);

        return _field.Update();
    }

    private sealed class RecordingDugTarget : IDugFieldTarget
    {
        public List<int> Written { get; } = [];

        public List<int> Removed { get; } = [];

        public DugFieldTile? LastTile { get; private set; }

        public int Commits { get; private set; }

        public int Refused { get; private set; }

        public int LayersFree { get; set; } = int.MaxValue;

        public Predicate<int> IsFreed { get; set; } = _ => false;

        public bool WriteDugTile(int chunkIndex, DugFieldTile tile)
        {
            if (LayersFree == 0)
            {
                Refused++;
                return false;
            }

            LayersFree--;
            Written.Add(chunkIndex);
            if (chunkIndex == 0)
            {
                LastTile = tile;
            }

            return true;
        }

        public bool RemoveDugTile(int chunkIndex)
        {
            Removed.Add(chunkIndex);
            if (!IsFreed(chunkIndex))
            {
                return false;
            }

            LayersFree++;
            return true;
        }

        public void CommitDugTiles() => Commits++;
    }
}
