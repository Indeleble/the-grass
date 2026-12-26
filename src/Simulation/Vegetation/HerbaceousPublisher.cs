using System;
using System.Linq;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Publication;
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

    // Worked out once: a day close asks it for every cell of the map, and a map of 4 km has 16 million.
    private static readonly byte[] BytesByUnits = StepsOfAWholeCover();

    private readonly HerbaceousLayer _grass;
    private readonly TerrainChangeSet _changes;
    private readonly IPartitionRunner _runner;

    // What the view has of every chunk, one chunk after another, and the step it last changed; not state of the game.
    private readonly byte[] _green;
    private readonly byte[] _dry;
    private readonly long[] _version;

    // Scratch of one publication.
    private readonly bool[] _changed;

    public HerbaceousPublisher(HerbaceousLayer grass, TerrainChangeSet changes, IPartitionRunner runner)
    {
        ArgumentNullException.ThrowIfNull(grass);
        ArgumentNullException.ThrowIfNull(changes);
        ArgumentNullException.ThrowIfNull(runner);

        _grass = grass;
        _changes = changes;
        _runner = runner;
        _green = new byte[grass.Shape.CellCount];
        _dry = new byte[grass.Shape.CellCount];
        _version = new long[grass.Shape.ChunkCount];
        _changed = new bool[grass.Shape.ChunkCount];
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
            foreach (var chunk in _changes.ChangedCells.ToArray().Select(_grass.Shape.ChunkOf).Distinct())
            {
                if (Update(chunk.Value, step))
                {
                    Write(chunk.Value, writer);
                }
            }
        }
    }

    // A whole snapshot is taken between steps, when nothing has changed that was not sent: a game just created or
    // loaded has sent nothing yet, so its chunks keep the version 0.
    private void PublishTheMap(long step, bool whole, PublicationWriter writer)
    {
        // One partition per row of chunks, each writing only its own chunks; they are sent afterwards, in order.
        var across = _grass.Shape.ChunksX;
        _runner.Run(_grass.Shape.ChunksZ, row =>
        {
            for (var chunk = row * across; chunk < (row + 1) * across; chunk++)
            {
                _changed[chunk] = Update(chunk, whole ? _version[chunk] : step);
            }
        });

        for (var chunk = 0; chunk < _version.Length; chunk++)
        {
            if (whole || _changed[chunk])
            {
                Write(chunk, writer);
            }
        }
    }

    /// <summary>Brings what is kept of a chunk up to date.</summary>
    /// <returns>Whether any of its cells is of another step, in which case it takes that version.</returns>
    private bool Update(int chunk, long version)
    {
        Span<byte> green = stackalloc byte[ChunkDeltaSet.ValuesPerChunk];
        Span<byte> dry = stackalloc byte[ChunkDeltaSet.ValuesPerChunk];
        var shape = _grass.Shape;
        var side = shape.ChunkSideCells;
        var first = ChunkCells.FirstOf(shape, new TerrainChunk(chunk));
        for (var row = 0; row < side; row++)
        {
            var start = new CellIndex(first + (row * shape.WidthCells));
            Quantise(_grass.CoversFrom(start, side), green[(row * side)..]);
            Quantise(_grass.DriesFrom(start, side), dry[(row * side)..]);
        }

        var keptGreen = Kept(_green, chunk);
        var keptDry = Kept(_dry, chunk);
        if (keptGreen.SequenceEqual(green) && keptDry.SequenceEqual(dry))
        {
            return false;
        }

        green.CopyTo(keptGreen);
        dry.CopyTo(keptDry);
        _version[chunk] = version;

        return true;
    }

    private void Write(int chunk, PublicationWriter writer)
    {
        writer.AddChunk<byte>(VegetationViewLayers.GrassGreen, chunk, _version[chunk], Kept(_green, chunk));
        writer.AddChunk<byte>(VegetationViewLayers.GrassDry, chunk, _version[chunk], Kept(_dry, chunk));
    }

    private static Span<byte> Kept(byte[] layer, int chunk) =>
        layer.AsSpan(chunk * ChunkDeltaSet.ValuesPerChunk, ChunkDeltaSet.ValuesPerChunk);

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
