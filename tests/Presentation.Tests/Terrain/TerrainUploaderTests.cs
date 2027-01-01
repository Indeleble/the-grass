using System;
using System.Collections.Generic;
using TheGrass.Game.Terrain;
using TheGrass.Presentation.Tests.View;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Publication;
using Xunit;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.Terrain;

// Story 028b-2: the uploader of the valley carries the colours of the substrate next to the heights (CA-H028b-3).
public sealed class TerrainUploaderTests : IDisposable
{
    private const int ChunkSide = 16;
    private const int Chunks = 4;
    private const int RegionSizeCells = 32;

    private static readonly LayerId Relief = new(1);
    private static readonly LayerId Substrate = new(2);
    private static readonly TerrainHeightLayout Layout = new(32, 32, ChunkSide, 2f);
    private static readonly UploadLimits Limits = new(2, 32, 8, 1);
    private static readonly UploadFocus Focus = new(new(16, 16), new(0, 0), new(64, 64));
    private static readonly PaintColour Clay = new(160, 96, 63);
    private static readonly PaintColour Rock = new(125, 122, 117);

    private readonly FakeGrid<byte> _substrate = new(Substrate, Chunks);
    private readonly MirrorLayer<int> _reliefReplica = new(Relief, Chunks);
    private readonly MirrorLayer<byte> _substrateReplica = new(Substrate, Chunks);
    private readonly ViewMirror _mirror;
    private readonly RecordingView _view = new();
    private TerrainUploader? _uploader;

    public TerrainUploaderTests() => _mirror = new ViewMirror(_reliefReplica, _substrateReplica);

    public void Dispose() => _uploader?.Dispose();

    [Fact]
    public void UploadFrame_ASubstrateChangeWithoutRelief_SendsTheColoursOfItsChunkAndCommits()
    {
        _uploader = UploaderWithColours();
        _uploader.UploadSnapshot();

        PublishSubstrate(step: 1, chunk: 2, cell: 5, substrate: 1);
        _uploader.UploadFrame(in Focus);

        Assert.Equal([(2, 5, Clay)], _view.Colours);
        Assert.Equal(["build", "heights 2", "colours 2", "commit"], _view.Calls);
    }

    [Fact]
    public void UploadFrame_WithoutColoursInTheSource_SendsNoColour()
    {
        _uploader = new TerrainUploader(_view, _mirror, new TerrainBuildSource(Layout, _reliefReplica, RegionSizeCells), Limits);
        _uploader.UploadSnapshot();

        PublishSubstrate(step: 1, chunk: 2, cell: 5, substrate: 1);
        _uploader.UploadFrame(in Focus);

        Assert.Empty(_view.Colours);
    }

    private TerrainUploader UploaderWithColours()
    {
        var palette = new SubstratePalette(
            ["rock", "clay"], new Dictionary<string, PaintColour> { ["rock"] = Rock, ["clay"] = Clay });
        var source = new TerrainBuildSource(Layout, _reliefReplica, RegionSizeCells)
        {
            Colours = new TerrainColourFeed(_substrateReplica, palette, _view),
        };
        return new TerrainUploader(_view, _mirror, source, Limits);
    }

    private void PublishSubstrate(long step, int chunk, int cell, byte substrate)
    {
        _substrate.Edit(step, chunk, cell, substrate);
        var registry = Registry(_substrate.Publish);
        registry.Publish(ContextOf(step));
        _mirror.Apply(Take(registry.View));
    }

    // Records what reaches the view: the calls in order, and the colour of each painted cell other than rock.
    private sealed class RecordingView : ITerrainView, ITerrainColourTarget
    {
        public List<string> Calls { get; } = [];

        public List<(int Chunk, int Cell, PaintColour Colour)> Colours { get; } = [];

        public void Build(TerrainBuildSource source) => Calls.Add("build");

        public void UploadChunk(int chunkIndex, ReadOnlySpan<int> heights) => Calls.Add($"heights {chunkIndex}");

        public void UploadColours(int chunkIndex, ReadOnlySpan<PaintColour> colours)
        {
            Calls.Add($"colours {chunkIndex}");
            for (var cell = 0; cell < colours.Length; cell++)
            {
                if (colours[cell] != Rock)
                {
                    Colours.Add((chunkIndex, cell, colours[cell]));
                }
            }
        }

        public void CommitUploads() => Calls.Add("commit");

        public bool HasStaleColourMipmaps => false;

        public void RefreshColourMipmaps(int regionsMax)
        {
        }

        public void WriteTile(int chunkIndex, RoadFieldTile tile) => Calls.Add($"road tile {chunkIndex}");

        public void RemoveTile(int chunkIndex) => Calls.Add($"road removed {chunkIndex}");

        public void CommitTiles() => Calls.Add("road commit");

        public bool WriteDugTile(int chunkIndex, DugFieldTile tile)
        {
            Calls.Add($"dug tile {chunkIndex}");
            return true;
        }

        public bool RemoveDugTile(int chunkIndex)
        {
            Calls.Add($"dug removed {chunkIndex}");
            return true;
        }

        public void CommitDugTiles() => Calls.Add("dug commit");

        public IDugFieldTarget Ditches { get; } = new SilentDitches();
    }

    private sealed class SilentDitches : IDugFieldTarget
    {
        public bool WriteDugTile(int chunkIndex, DugFieldTile tile) => true;

        public bool RemoveDugTile(int chunkIndex) => true;

        public void CommitDugTiles()
        {
        }
    }
}
