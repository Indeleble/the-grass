using System;
using System.Linq;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Vegetation;

/// <summary>
/// Sends the green and the dry grass of the chunks in which either has changed of step: all of them are looked at when
/// a day closes, and those a work has changed in its own step.
/// </summary>
public sealed class HerbaceousPublisher : IStatePublisher
{
    // Technical, not balance: how finely the grass is sent, which the simulation never reads back. The more steps, the
    // more chunks change on a day; 15 is a divisor of 255, so every step is a whole byte.
    private const int Steps = 15;

    private const int BytesPerChunk = 2 * ChunkDeltaSet.ValuesPerChunk;

    // Worked out once: a day close asks it for every cell of the map, and a map of 4 km has 4 million.
    private static readonly byte[] BytesByUnits = StepsOfAWholeCover();

    private readonly HerbaceousLayer _grass;
    private readonly TerrainChangeSet _changes;
    private readonly IPartitionRunner _runner;

    // What tells whether the view has a chunk as it is now: a print of what it was sent and the step it last changed;
    // not state of the game. A copy of what was sent would take two bytes a cell, more memory than the grass has left
    // of its budget. Two different chunks with one print, one in 2^64, would only leave the picture behind.
    private readonly ulong[] _sent;
    private readonly long[] _version;

    // Scratch of one publication.
    private readonly bool[] _changed;
    private readonly ChunkEdit[] _edits;

    public HerbaceousPublisher(HerbaceousLayer grass, TerrainChangeSet changes, IPartitionRunner runner)
    {
        ArgumentNullException.ThrowIfNull(grass);
        ArgumentNullException.ThrowIfNull(changes);
        ArgumentNullException.ThrowIfNull(runner);

        _grass = grass;
        _changes = changes;
        _runner = runner;
        _sent = new ulong[grass.Shape.ChunkCount];
        _version = new long[grass.Shape.ChunkCount];
        _changed = new bool[grass.Shape.ChunkCount];
        _edits = new ChunkEdit[grass.Shape.ChunkCount];

        // A view starts with every cell bare.
        Span<byte> bare = stackalloc byte[BytesPerChunk];
        bare.Clear();
        Array.Fill(_sent, XxHash64.Hash(bare, seed: 0));
    }

    public string PublisherId => "vegetation.herbaceous";

    public void Publish(in PublishContext context, PublicationWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);

        var step = context.StepContext.Step;
        if (context.WholeLayers || context.StepContext.ClosesDay)
        {
            PublishTheMap(step, context.WholeLayers, writer);
        }
        else if (_changes.Step == step)
        {
            var count = 0;
            foreach (var chunk in _changes.ChangedCells.ToArray().Select(_grass.Shape.ChunkOf).Distinct())
            {
                if (Update(chunk.Value, step))
                {
                    _edits[count++] = new ChunkEdit(chunk.Value, step);
                }
            }

            Write(count, writer);
        }
    }

    // A whole snapshot is taken between steps, when nothing has changed that was not sent, except in a game just created
    // or loaded: it has sent nothing, so its grass takes the step it is at (0 when created, the step of the save when
    // loaded). What was always bare keeps the version 0.
    private void PublishTheMap(long step, bool whole, PublicationWriter writer)
    {
        // One partition per row of chunks, each writing only its own chunks; they are sent afterwards, in order.
        var across = _grass.Shape.ChunksX;
        _runner.Run(_grass.Shape.ChunksZ, row =>
        {
            for (var chunk = row * across; chunk < (row + 1) * across; chunk++)
            {
                _changed[chunk] = Update(chunk, step);
            }
        });

        var count = 0;
        for (var chunk = 0; chunk < _version.Length; chunk++)
        {
            if (whole || _changed[chunk])
            {
                _edits[count++] = new ChunkEdit(chunk, _version[chunk]);
            }
        }

        Write(count, writer);
    }

    /// <summary>Takes note of how a chunk is now.</summary>
    /// <returns>Whether any of its cells is of another step, in which case it takes that version.</returns>
    private bool Update(int chunk, long version)
    {
        Span<byte> bytes = stackalloc byte[BytesPerChunk];
        ReadGreen(chunk, bytes[..ChunkDeltaSet.ValuesPerChunk]);
        ReadDry(chunk, bytes[ChunkDeltaSet.ValuesPerChunk..]);
        var print = XxHash64.Hash(bytes, seed: 0);
        if (print == _sent[chunk])
        {
            return false;
        }

        _sent[chunk] = print;
        _version[chunk] = version;

        return true;
    }

    // Read again, as only the print of a chunk is kept: straight into the publication, it costs less than a copy.
    private void Write(int count, PublicationWriter writer)
    {
        var edits = _edits.AsMemory(0, count);
        writer.AddChunks<byte>(VegetationViewLayers.GrassGreen, edits, _runner, ReadGreen);
        writer.AddChunks<byte>(VegetationViewLayers.GrassDry, edits, _runner, ReadDry);
    }

    private void ReadGreen(int chunk, Span<byte> bytes)
    {
        var side = _grass.Shape.ChunkSideCells;
        for (var row = 0; row < side; row++)
        {
            Quantise(_grass.CoversFrom(RowOf(chunk, row), side), bytes[(row * side)..]);
        }
    }

    private void ReadDry(int chunk, Span<byte> bytes)
    {
        var side = _grass.Shape.ChunkSideCells;
        for (var row = 0; row < side; row++)
        {
            Quantise(_grass.DriesFrom(RowOf(chunk, row), side), bytes[(row * side)..]);
        }
    }

    private CellIndex RowOf(int chunk, int row) =>
        new(ChunkCells.FirstOf(_grass.Shape, new TerrainChunk(chunk)) + (row * _grass.Shape.WidthCells));

    // No more than a whole cover: the dry grass can pile up to many of them.
    private static void Quantise(ReadOnlySpan<ushort> units, Span<byte> bytes)
    {
        for (var at = 0; at < units.Length; at++)
        {
            bytes[at] = BytesByUnits[Math.Min((int)units[at], HerbaceousLayer.FullCover)];
        }
    }

    // To the nearest step.
    private static byte[] StepsOfAWholeCover()
    {
        const int Full = HerbaceousLayer.FullCover;

        return [.. Enumerable.Range(0, Full + 1).Select(
            units => (byte)(((units * Steps) + (Full / 2)) / Full * byte.MaxValue / Steps))];
    }
}
