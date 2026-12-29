using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>What is drawn instead of the replica where something has been dug with a shape.</summary>
public interface IDrawnGround
{
    /// <returns>The same heights when nothing of the chunk is drawn another way; otherwise they hold until the next
    /// call.</returns>
    ReadOnlySpan<int> HeightsOf(int chunk, ReadOnlySpan<int> heights);

    void Recolour(int chunk, Span<PaintColour> colours);

    /// <summary>Puts other spans in place of the two layers of grass where the chunk is drawn another way; they hold
    /// until the next call.</summary>
    void Regrass(int chunk, ref ReadOnlySpan<byte> green, ref ReadOnlySpan<byte> dry);
}

/// <summary>The sizes of what has been dug, from data/game/terrain_view/.</summary>
public readonly record struct ValleyDugSettings(
    DugFieldSettings Field, int FillRadiusCells, int FillChunksPerFrameMax, int TilesPerFrameMax);

/// <summary>
/// What has been dug as the valley draws it (suavizado 007): the tiles of its field go to the card and, in the chunks
/// whose tile is there, the ground goes up as if there were no trench, for the shader to carve it. Without its tile a
/// chunk goes up as it is: filled over, its trench would not be seen.
/// </summary>
public sealed class ValleyDug : IDrawnGround
{
    private readonly TerrainHeightLayout _layout;
    private readonly DugField _field;
    private readonly UndugGround _undug;
    private readonly DugFieldUploadPump _pump;
    private readonly Residency _tiles;
    private readonly int[] _heights = new int[ChunkDeltaSet.ValuesPerChunk];
    private readonly byte[] _green = new byte[ChunkDeltaSet.ValuesPerChunk];
    private readonly byte[] _dry = new byte[ChunkDeltaSet.ValuesPerChunk];

    public ValleyDug(
        ValleyDugSettings settings, TerrainHeightLayout layout, UndugSources sources, IDugFieldTarget target)
    {
        ArgumentNullException.ThrowIfNull(sources);
        ArgumentNullException.ThrowIfNull(target);
        var chunks = sources.Relief.ChunkCount;
        _layout = layout;
        _field = new DugField(settings.Field, layout, sources.Relief);
        _undug = new UndugGround(_field, sources, layout, settings.FillRadiusCells, settings.FillChunksPerFrameMax);
        _pump = new DugFieldUploadPump(chunks, settings.TilesPerFrameMax);
        _tiles = new Residency(target, chunks);
    }

    /// <summary>Takes what a publication says has been dug; one without earthworks says nothing about it.</summary>
    public void Take(StepPublication publication)
    {
        ArgumentNullException.ThrowIfNull(publication);
        var earthworks = publication.Shared<PublishedEarthworks>();
        if (earthworks.Length > 0)
        {
            Take(earthworks[^1].Excavations);
        }
    }

    public void Take(ImmutableArray<PublishedExcavation> excavations) => _field.Take(excavations);

    /// <summary>The handler of <see cref="ViewMirror.ChunkApplied"/>.</summary>
    public void OnChunkApplied(LayerId layer, int chunkIndex)
    {
        _field.OnChunkApplied(layer, chunkIndex);
        _undug.OnChunkApplied(layer, chunkIndex);
    }

    /// <summary>Spends one frame: remakes what changed and uploads a batch of tiles.</summary>
    /// <returns>The chunks of ground and grass to draw again; they hold until the next call.</returns>
    public IReadOnlyList<int> Frame()
    {
        _tiles.Redraw.Clear();
        var remade = _field.Update();
        var refilled = _undug.Update(remade);
        _pump.Mark(remade);
        _pump.UploadFrame(_field, _tiles);
        // By index: a 'foreach' over the interface would allocate an enumerator on the frames with nothing filled.
        for (var i = 0; i < refilled.Count; i++)
        {
            // One whose tile is not there is drawn as it is, whatever its filling says.
            if (_tiles.Holds(refilled[i]))
            {
                _tiles.Add(refilled[i]);
            }
        }

        return _tiles.Redraw;
    }

    public ReadOnlySpan<int> HeightsOf(int chunk, ReadOnlySpan<int> heights)
    {
        if (!_tiles.Holds(chunk))
        {
            return heights;
        }

        var isCopied = false;
        for (var i = 0; i < heights.Length; i++)
        {
            if (!_undug.TryGet(CellOf(chunk, i), out var undug))
            {
                continue;
            }

            if (!isCopied)
            {
                heights.CopyTo(_heights);
                isCopied = true;
            }

            _heights[i] = undug.HeightUnits;
        }

        return isCopied ? _heights : heights;
    }

    public void Recolour(int chunk, Span<PaintColour> colours)
    {
        if (!_tiles.Holds(chunk))
        {
            return;
        }

        for (var i = 0; i < colours.Length; i++)
        {
            if (_undug.TryGet(CellOf(chunk, i), out var undug))
            {
                colours[i] = undug.Colour;
            }
        }
    }

    public void Regrass(int chunk, ref ReadOnlySpan<byte> green, ref ReadOnlySpan<byte> dry)
    {
        if (!_tiles.Holds(chunk))
        {
            return;
        }

        var isCopied = false;
        for (var i = 0; i < green.Length; i++)
        {
            if (!_undug.TryGet(CellOf(chunk, i), out var undug))
            {
                continue;
            }

            if (!isCopied)
            {
                green.CopyTo(_green);
                dry.CopyTo(_dry);
                isCopied = true;
            }

            (_green[i], _dry[i]) = (undug.GrassGreen, undug.GrassDry);
        }

        if (isCopied)
        {
            green = _green;
            dry = _dry;
        }
    }

    // The row-major cell of the map of a value of a chunk.
    private int CellOf(int chunk, int index)
    {
        var side = _layout.ChunkSideCells;
        var chunksX = _layout.WidthCells / side;
        var column = ((chunk % chunksX) * side) + (index % side);
        var row = ((chunk / chunksX) * side) + (index / side);

        return (row * _layout.WidthCells) + column;
    }

    // Between the pump and the card: which chunks have their tile there, and which of them to draw again for it.
    private sealed class Residency(IDugFieldTarget target, int chunkCount) : IDugFieldTarget
    {
        private readonly bool[] _holds = new bool[chunkCount];

        public List<int> Redraw { get; } = [];

        public bool Holds(int chunk) => _holds[chunk];

        public void Add(int chunk)
        {
            if (!Redraw.Contains(chunk))
            {
                Redraw.Add(chunk);
            }
        }

        public bool WriteDugTile(int chunkIndex, DugFieldTile tile)
        {
            if (!target.WriteDugTile(chunkIndex, tile))
            {
                return false;
            }

            if (!_holds[chunkIndex])
            {
                _holds[chunkIndex] = true;
                Add(chunkIndex);
            }

            return true;
        }

        public bool RemoveDugTile(int chunkIndex)
        {
            if (_holds[chunkIndex])
            {
                _holds[chunkIndex] = false;
                Add(chunkIndex);
            }

            return target.RemoveDugTile(chunkIndex);
        }

        public void CommitDugTiles() => target.CommitDugTiles();
    }
}
