using System;
using System.IO;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>
/// What an owner of entities that close cells to walking may do to the grid while a load rebuilds what is derived:
/// close them again, without noting a change. Narrower than the grid, which can also be dug and filled; outside a
/// load, cells are closed by commands, through the editor.
/// </summary>
public interface ILoadedWalkingClosures
{
    void CloseToWalkingOnLoad(ReadOnlySpan<CellIndex> cells);
}

// A save holds the edited chunks, the sparse layers and the versions of the chunks; the rest comes back with the
// regenerated valley, which is the grid they are loaded onto (ADR-0008 D10, ADR-0012 D5).
public sealed partial class TerrainGrid : ISavableState, ILoadedWalkingClosures
{
    // The content table the substrate IDs belong to.
    private const string SubstrateTable = "substrates";
    private const int CurrentVersion = 3;

    // Version 1 has no versions of chunks: they stay at 0. Before version 3 no face is an intake.
    private const int OldestReadable = 1;
    private const int FirstWithChunkVersions = 2;
    private const int FirstWithIntakeMark = 3;

    public int StateVersion => CurrentVersion;

    public void ExportState(ICanonicalWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);

        TerrainStateWriter.Exported(writer, LiveStateToSave());
    }

    public ISaveSnapshot CaptureForSave(ISnapshotArena arena)
    {
        ArgumentNullException.ThrowIfNull(arena);

        return new TerrainGridSnapshot(LiveStateToSave(), arena);
    }

    /// <summary>Only on a grid just built from the initial terrain.</summary>
    /// <exception cref="InvalidOperationException">The grid has been edited.</exception>
    public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(context);
        this.ThrowIfUnreadable(savedStateVersion, OldestReadable);
        if (_edited.Any || _obstacleRises.All.Length > 0 || _channels.All.Length > 0)
        {
            throw new InvalidOperationException("The terrain can only be loaded over the initial one.");
        }

        ImportChunks(reader);
        ImportFills(reader, LoadIdsOf(reader, context));
        ImportRises(reader);
        ImportChannels(reader, hasIntakeMark: savedStateVersion >= FirstWithIntakeMark);
        if (savedStateVersion >= FirstWithChunkVersions)
        {
            ImportVersions(reader);
        }
    }

    // The bits of the channel cells; no change is noted, since a load changes nothing.
    public void RebuildDerived(ILoadContext context)
    {
        foreach (var channel in _channels.All)
        {
            var (owner, neighbour) = _channels.CellsOf(channel.Face);
            SetChannelBit(owner);
            SetChannelBit(neighbour);
        }
    }

    // The bit is derived from what its owner saved (ADR-0008 D10), and a load changes nothing: no change is noted.
    void ILoadedWalkingClosures.CloseToWalkingOnLoad(ReadOnlySpan<CellIndex> cells)
    {
        foreach (var cell in cells)
        {
            NextKey(cell.Value, 0, Shape.CellCount, "cell closed to walking");
            _occupancy[cell.Value] = (byte)(Occupancy(cell) | CellOccupancy.NoWalking);
        }
    }

    private TerrainStateView LiveStateToSave() => LiveState() with
    {
        EditedChunks = _edited.ToArray(),
        Versions = ChangeRecorder.VersionsToSave(),
    };

    private void ImportChunks(ICanonicalReader reader)
    {
        var side = Shape.ChunkSideCells;
        var count = reader.ReadCount();
        var previous = -1;
        for (var i = 0; i < count; i++)
        {
            previous = NextKey(reader.ReadInt32(), previous + 1, Shape.ChunkCount, "chunk");
            var chunk = new TerrainChunk(previous);
            var firstCell = ChunkCells.FirstOf(Shape, chunk);
            for (var row = 0; row < side; row++)
            {
                for (var column = 0; column < side; column++)
                {
                    _surface[firstCell + (row * Shape.WidthCells) + column] = reader.ReadInt32();
                }
            }

            _edited.Mark(chunk);
        }
    }

    private int[] LoadIdsOf(ICanonicalReader reader, ILoadContext context)
    {
        var saved = ContentIdList.Read(reader);
        var loadIds = context.ResolveContentIds(SubstrateTable, saved);
        for (var i = 0; i < loadIds.Length; i++)
        {
            if ((uint)loadIds[i] >= (uint)SubstrateCount)
            {
                throw new InvalidDataException($"The saved substrate '{saved[i]}' is not in this game.");
            }
        }

        return loadIds;
    }

    // The saved pile is the whole one, so it replaces that of the initial terrain.
    private void ImportFills(ICanonicalReader reader, int[] loadIds)
    {
        _fillStrata.Clear();
        var count = reader.ReadCount();
        var cell = 0;
        for (var i = 0; i < count; i++)
        {
            // The strata of one cell follow each other, so a key may repeat.
            cell = NextKey(reader.ReadInt32(), cell, Shape.CellCount, "cell");
            var ordinal = reader.ReadByte();
            var thickness = reader.ReadInt32();
            var hasSoil = reader.ReadBoolean();
            if (ordinal >= loadIds.Length || thickness <= 0)
            {
                throw new InvalidDataException($"A stratum of cell {cell} has no such substrate or no thickness.");
            }

            _fillStrata.Push(new FillStratumRow(new CellIndex(cell), (byte)loadIds[ordinal], thickness, hasSoil));
        }
    }

    private void ImportRises(ICanonicalReader reader)
    {
        var count = reader.ReadCount();
        var previous = -1;
        for (var i = 0; i < count; i++)
        {
            previous = NextKey(reader.ReadInt32(), previous + 1, Shape.CellCount, "cell");
            var rise = reader.ReadInt32();
            if (rise <= 0)
            {
                throw new InvalidDataException($"Cell {previous} has a rise of {rise}.");
            }

            _obstacleRises.Set(new CellIndex(previous), rise);
        }
    }

    private void ImportChannels(ICanonicalReader reader, bool hasIntakeMark)
    {
        var channels = new FaceChannelRow[reader.ReadCount()];
        var previous = -1;
        for (var i = 0; i < channels.Length; i++)
        {
            previous = NextKey(reader.ReadInt32(), previous + 1, Shape.FaceCount, "face");
            var width = ReadUInt16(reader);
            var bed = reader.ReadInt32();
            var length = ReadUInt16(reader);
            var opening = ReadUInt16(reader);
            var marks = ReadMarks(reader, hasIntakeMark);
            channels[i] = new FaceChannelRow(
                new FaceIndex(previous), width, bed, length, opening,
                marks.HasFlag(FaceChannelMarks.Conduit), marks.HasFlag(FaceChannelMarks.Intake));
        }

        // The same rules as for a channel a command puts; the cells they take up are rebuilt later.
        if (!new TerrainEditor(this).CanApply(TerrainEdit.ChannelPlacement(channels), out var reason))
        {
            throw new InvalidDataException($"A saved channel cannot be on this map ({reason}).");
        }

        foreach (var channel in channels)
        {
            _channels.Set(channel);
        }
    }

    private void ImportVersions(ICanonicalReader reader)
    {
        var count = reader.ReadCount();
        var previous = -1;
        for (var i = 0; i < count; i++)
        {
            var group = reader.ReadByte();
            var chunk = reader.ReadInt32();
            var version = reader.ReadInt64();
            if (group >= ChangeRecorder.GroupCount || (uint)chunk >= (uint)Shape.ChunkCount || version <= 0)
            {
                throw new InvalidDataException($"The saved version {version} of chunk {chunk} cannot be.");
            }

            previous = NextKey(
                (group * Shape.ChunkCount) + chunk, previous + 1, ChangeRecorder.GroupCount * Shape.ChunkCount,
                "version of chunk");
            ChangeRecorder.Restore(
                new ChunkVersionRow((TerrainLayerGroup)group, new TerrainChunk(chunk), version));
        }
    }

    private static FaceChannelMarks ReadMarks(ICanonicalReader reader, bool hasIntakeMark)
    {
        var known = hasIntakeMark ? FaceChannelMarks.Conduit | FaceChannelMarks.Intake : FaceChannelMarks.Conduit;
        var marks = (FaceChannelMarks)reader.ReadByte();

        return (marks & ~known) == FaceChannelMarks.None
            ? marks
            : throw new InvalidDataException($"{(byte)marks} is not the marks of a channel.");
    }

    private static ushort ReadUInt16(ICanonicalReader reader)
    {
        var value = reader.ReadInt32();

        return value is >= 0 and <= ushort.MaxValue
            ? (ushort)value
            : throw new InvalidDataException($"{value} is not a measure of a channel.");
    }

    // The keys of a saved table ascend and stay on the map.
    private static int NextKey(int key, int lowest, int end, string what) => key >= lowest && key < end
        ? key
        : throw new InvalidDataException($"The saved {what} {key} is off the map or out of order.");
}
