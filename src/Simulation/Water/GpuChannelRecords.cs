using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>Records that keep their flows when the block of a chunk moves.</summary>
public readonly record struct SlotRange(int From, int To, int Count);

/// <summary>What changed in the records of a chunk.</summary>
/// <param name="Moved">The cells with record changed: the block is another one, zero but for <paramref name="Kept"/>.
/// </param>
public sealed record RecordBlock(
    int Chunk, int Base, int Records, int Capacity, bool Moved, IReadOnlyList<SlotRange> Kept);

/// <summary>What the GPU has to change after a step's edits.</summary>
/// <param name="Headers">The chunks whose header changed, ascending.</param>
/// <param name="StillSlots">Face slots (record × 2 + side) whose flow and remainder go to zero.</param>
/// <param name="SlotsUsed">The records the buffers must hold.</param>
public sealed record ChannelUpload(
    IReadOnlyList<int> Headers, IReadOnlyList<RecordBlock> Blocks, IReadOnlyList<int> StillSlots, int SlotsUsed);

/// <summary>
/// The channel table as the GPU holds it (ADR-0020 D3, TFx): a header of 12 words per chunk (base of its records,
/// mask of 256 cells, counts before each word of the mask, flags) and 4 words per cell with a ditch:
/// <list type="bullet">
/// <item>the ditch: area in cm² from bit 9 up (bits 0–9) and depth below the bed in units of elevation (10–31);</item>
/// <item>the east and the south face: width in cm (bits 0–7) and bed below the face, signed (8–31), negative where it
/// lies above the lower of its cells, as in a mouth; 0 without a row;</item>
/// <item>the length in cm of each face (bits 0–8 and 9–17), the low 9 bits of the area (18–26) and whether each
/// gate is shut (27 and 28); in the last three, among how many faces the water of the ditch is shared
/// (<see cref="DitchCell.Carriers"/>).</item>
/// </list>
/// The third length of ADR-0020 D3 holds the low bits of the area, so that the surface of the ditch is exact.
/// </summary>
/// <param name="shape">With chunks of 16 cells a side at most, the ones the mask holds.</param>
public sealed class GpuChannelRecords
{
    public const int HeaderWords = 12;
    public const int RecordWords = 4;

    /// <summary>A channel is no wider than its cell (CA-25): 200 cm, within the 8 bits of the record.</summary>
    public const int MaxWidthCm = GridResolve.CellSizeMm / 10;

    /// <summary>The longest length in mm that still rounds to the 511 cm of the record.</summary>
    public const int MaxLengthMm = (ChannelRecordFormat.MaxLengthCm * 10) + ChannelQuantisation.MinLengthMm - 1;

    /// <summary>The highest a bed may lie above its face, in units of elevation, as a negative number.</summary>
    public const int MinBedUnits = ChannelRecordFormat.MinBedUnits;

    /// <summary>The deepest ditch below the bed of its cell, in units of elevation.</summary>
    public const int MaxDitchDepthUnits = ChannelRecordFormat.MaxDepthUnits;

    // Bit 1 of the flags, «extended», stays at 0 until there are conduits and gates (obras hidráulicas OH5).
    private const uint NearFlag = 1;

    private const int MaxChunkSideCells = 16;
    private const int PrefixWord = 9;
    private const int FlagsWord = 11;

    private readonly GridShape _shape;
    private readonly long[] _bed;
    private readonly SortedDictionary<int, ChannelFace> _channels = [];
    private readonly DitchCells _ditches;
    private readonly Chunk[] _chunks;

    // Only looked up by cell, never walked: its order does not matter.
    private readonly Dictionary<int, ChannelRecord> _records = [];
    private readonly ChannelBlocks _blocks = new();

    // What the edits of the step under way touch, as the ditches tell it.
    private readonly SortedSet<int> _touchedCells = [];
    private readonly SortedSet<int> _changedMarks = [];
    private bool _everyHeader = true;

    public GpuChannelRecords(GridShape shape, IReadOnlyList<Elevation> bed)
    {
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentNullException.ThrowIfNull(bed);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(shape.ChunkSideCells, MaxChunkSideCells, nameof(shape));

        _shape = shape;
        _bed = bed.Select(elevation => elevation.Units * WaterKernelCoefficients.UnitsPerElevationUnit).ToArray();
        _ditches = new DitchCells(
            shape, _bed, _channels, cell => _touchedCells.Add(cell), chunk => _changedMarks.Add(chunk));
        _chunks = [.. Enumerable.Range(0, shape.ChunkCount).Select(_ => new Chunk())];
    }

    /// <summary>The faces with a row that the headers and records say, in face order.</summary>
    public static IReadOnlyList<(FaceIndex Face, ChannelFace Channel)> Decode(
        GridShape shape, uint[] headers, uint[] records)
    {
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentNullException.ThrowIfNull(headers);
        ArgumentNullException.ThrowIfNull(records);

        return ChannelRecordFormat.Decode(shape, headers, records);
    }

    /// <summary>Refuses what the record cannot say, before anything changes.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A face beyond the map, a width over a cell, a bed that does not
    /// fit 24 signed bits or a length over 511 cm.</exception>
    /// <exception cref="NotSupportedException">A conduit or a gate half open (OH5 and OH7).</exception>
    public void ThrowIfUnsupported(IReadOnlyList<ChannelEdit> edits)
    {
        ArgumentNullException.ThrowIfNull(edits);
        foreach (var edit in edits)
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(edit.Face.Value, _shape.FaceCount, nameof(edits));
            if (edit.Channel is not { } channel)
            {
                continue;
            }

            ThrowIfBeyondTheFaceWord(channel);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(
                channel.LengthCm, ChannelRecordFormat.MaxLengthCm, nameof(edits));
            if (channel.IsConduit || channel.OpeningPermille is not (0 or ChannelRecordFormat.FullyOpenPermille))
            {
                throw new NotSupportedException(
                    "The GPU solver has no conduits or half-open gates yet: use the twin for a map with them.");
            }
        }
    }

    private static void ThrowIfBeyondTheFaceWord(in ChannelFace channel)
    {
        if (channel.WidthCm > MaxWidthCm)
        {
            throw new ArgumentOutOfRangeException(
                nameof(channel), channel.WidthCm, $"The face record holds a width of up to {MaxWidthCm} cm.");
        }

        if (channel.BedUnits is < ChannelRecordFormat.MinBedUnits or > ChannelRecordFormat.MaxBedUnits)
        {
            throw new ArgumentOutOfRangeException(
                nameof(channel), channel.BedUnits, "The face record holds a bed in 24 signed bits of elevation units.");
        }
    }

    /// <summary>Takes the edits of a step, the bed first as the solvers do.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A ditch deeper than <see cref="MaxDitchDepthUnits"/>. The grid
    /// refuses to dig one, but the ground beside it may rise later.</exception>
    public ChannelUpload Apply(
        IReadOnlyList<BedElevationEdit> elevationEdits, IReadOnlyList<ChannelEdit> channelEdits)
    {
        ArgumentNullException.ThrowIfNull(elevationEdits);
        ArgumentNullException.ThrowIfNull(channelEdits);

        _touchedCells.Clear();
        _changedMarks.Clear();
        ApplyBed(elevationEdits);
        var still = ApplyChannels(channelEdits);

        var content = new SortedSet<int>();
        var moved = new SortedSet<int>();
        foreach (var cell in _touchedCells)
        {
            Rewrite(cell, content, moved);
        }

        var headers = new SortedSet<int>(_changedMarks.Union(moved));
        if (_everyHeader)
        {
            headers.UnionWith(Enumerable.Range(0, _shape.ChunkCount));
            _everyHeader = false;
        }

        var blocks = Lay(content, moved);

        return new ChannelUpload([.. headers], blocks, StillSlots(still), _blocks.SlotsUsed);
    }

    /// <summary>Forgets the table, as a load does; the bed stays. The next upload takes every header.</summary>
    public void Clear()
    {
        _channels.Clear();
        _ditches.Clear();
        _records.Clear();
        _blocks.Clear();
        foreach (var chunk in _chunks)
        {
            chunk.Clear();
        }

        _everyHeader = true;
    }

    public uint[] HeaderOf(int chunk)
    {
        var state = _chunks[chunk];
        var header = new uint[HeaderWords];
        header[0] = (uint)state.Base;
        state.Mask.CopyTo(header, 1);
        var before = 0;
        for (var word = 0; word < ChannelMask.Words; word++)
        {
            header[PrefixWord + (word / 4)] |= (uint)before << (8 * (word % 4));
            before += System.Numerics.BitOperations.PopCount(state.Mask[word]);
        }

        header[FlagsWord] = _ditches.IsMarked(chunk) ? NearFlag : 0;

        return header;
    }

    /// <summary>The records of a chunk, in the order of its mask: those from its base on.</summary>
    public uint[] RecordsOf(int chunk)
    {
        var words = new List<uint>();
        foreach (var local in ChannelMask.Locals(_chunks[chunk].Mask))
        {
            var record = _records[ChannelMask.CellAt(_shape, chunk, local)];
            words.AddRange([record.Ditch, record.East, record.South, record.Lengths]);
        }

        return [.. words];
    }

    /// <summary>Every face with a row and its slot (record × 2 + side), in face order.</summary>
    public IEnumerable<(FaceIndex Face, int Slot)> Faces() =>
        _channels.Keys.Select(face => (new FaceIndex(face), SlotOf(face)));

    private (int Chunk, int Local) PlaceOf(int cell)
    {
        var side = _shape.ChunkSideCells;
        var x = cell % _shape.WidthCells;
        var z = cell / _shape.WidthCells;

        return (((z / side) * _shape.ChunksX) + (x / side), ((z % side) * side) + (x % side));
    }

    private int SlotOf(int face)
    {
        var (chunk, local) = PlaceOf(face / 2);
        var state = _chunks[chunk];

        return ((state.Base + ChannelMask.Rank(state.Mask, local)) * 2) + (face % 2);
    }

    private void ApplyBed(IReadOnlyList<BedElevationEdit> edits)
    {
        foreach (var edit in edits)
        {
            _bed[edit.Cell.Value] = edit.Bed.Units * WaterKernelCoefficients.UnitsPerElevationUnit;
            _ditches.UpdateBed(edit.Cell);
        }
    }

    // Returns the faces whose flow goes: the removed and the shut ones. A slot without a row is always at rest, so a
    // new face needs nothing.
    private List<int> ApplyChannels(IReadOnlyList<ChannelEdit> edits)
    {
        var still = new List<int>();
        foreach (var edit in edits)
        {
            var face = edit.Face.Value;
            if (edit.Channel is { } channel)
            {
                if (channel.OpeningPermille == 0)
                {
                    still.Add(face);
                }

                _channels[face] = channel;
            }
            else if (_channels.Remove(face))
            {
                still.Add(face);
            }

            _ditches.UpdateFace(edit.Face);
        }

        return still;
    }

    // The record of a cell from its ditch and faces; a change of the cells with record moves its block.
    private void Rewrite(int cell, SortedSet<int> content, SortedSet<int> moved)
    {
        var (chunk, local) = PlaceOf(cell);
        var had = _records.TryGetValue(cell, out var old);
        if (_ditches.TryGet(new CellIndex(cell), out var ditch))
        {
            var record = Pack(cell, ditch);
            if (had && record == old)
            {
                return;
            }

            _records[cell] = record;
            content.Add(chunk);
        }
        else if (had)
        {
            _records.Remove(cell);
        }
        else
        {
            return;
        }

        if (had != _records.ContainsKey(cell))
        {
            moved.Add(chunk);
        }
    }

    private ChannelRecord Pack(int cell, in DitchCell ditch)
    {
        var depth = (_bed[cell] - ditch.Floor) / WaterKernelCoefficients.UnitsPerElevationUnit;

        return ChannelRecordFormat.Pack(depth, ditch, FaceRow(cell * 2), FaceRow((cell * 2) + 1));
    }

    private ChannelFace? FaceRow(int face) => _channels.TryGetValue(face, out var channel) ? channel : null;

    // The blocks left are freed at the end, so that no new block of this upload lies on one still to be copied.
    private List<RecordBlock> Lay(SortedSet<int> content, SortedSet<int> moved)
    {
        var blocks = new List<RecordBlock>();
        var left = new List<(int Base, int Capacity)>();
        foreach (var chunk in content.Union(moved).Order())
        {
            var state = _chunks[chunk];
            if (!moved.Contains(chunk))
            {
                blocks.Add(new RecordBlock(chunk, state.Base, state.Count, state.Capacity, false, []));
                continue;
            }

            var mask = MaskOf(chunk);
            var count = mask.Sum(System.Numerics.BitOperations.PopCount);
            var (first, capacity) = _blocks.Take(count);
            var kept = ChannelMask.Kept(state.Mask, state.Base, mask, first);
            if (state.Capacity > 0)
            {
                left.Add((state.Base, state.Capacity));
            }

            (state.Base, state.Capacity, state.Count) = (first, capacity, count);
            mask.CopyTo(state.Mask, 0);
            blocks.Add(new RecordBlock(chunk, first, count, capacity, true, kept));
        }

        left.ForEach(block => _blocks.Release(block.Base, block.Capacity));

        return blocks;
    }

    private uint[] MaskOf(int chunk)
    {
        var mask = new uint[ChannelMask.Words];
        var side = _shape.ChunkSideCells;
        for (var local = 0; local < side * side; local++)
        {
            var cell = ChannelMask.CellAt(_shape, chunk, local);
            var inside = (chunk % _shape.ChunksX * side) + (local % side) < _shape.WidthCells
                && (chunk / _shape.ChunksX * side) + (local / side) < _shape.HeightCells;
            if (inside && _records.ContainsKey(cell))
            {
                mask[local / 32] |= 1u << (local % 32);
            }
        }

        return mask;
    }

    private List<int> StillSlots(List<int> faces) =>
        [.. faces.Where(face => _records.ContainsKey(face / 2)).Select(SlotOf)];

    private sealed class Chunk
    {
        public uint[] Mask { get; } = new uint[ChannelMask.Words];

        public int Base { get; set; }

        public int Count { get; set; }

        public int Capacity { get; set; }

        public void Clear()
        {
            Array.Clear(Mask);
            (Base, Count, Capacity) = (0, 0, 0);
        }
    }
}

/// <summary>The four words of the record of a cell (<see cref="GpuChannelRecords"/>).</summary>
internal readonly record struct ChannelRecord(uint Ditch, uint East, uint South, uint Lengths);

/// <summary>The bits of a record, both ways.</summary>
internal static class ChannelRecordFormat
{
    // The fields of a record.
    private const int LengthBits = 9;
    public const int MaxLengthCm = (1 << LengthBits) - 1;
    private const int DepthShift = 10;
    public const int MaxDepthUnits = (int)(uint.MaxValue >> DepthShift);
    private const uint AreaHighMask = (1 << DepthShift) - 1;
    private const int AreaLowShift = 2 * LengthBits;
    private const int ShutShift = 27;
    private const int CarriersShift = 29;

    // The face word: the width in its low bits, the signed bed in the rest.
    private const int BedShift = 8;
    private const uint WidthMask = (1 << BedShift) - 1;
    public const int MaxBedUnits = int.MaxValue >> BedShift;
    public const int MinBedUnits = int.MinValue >> BedShift;

    // The opening in thousandths, a technical coding (ADR-0020 D10).
    public const ushort FullyOpenPermille = 1_000;

    /// <param name="depth">Of the ditch below the bed of the cell, in units of elevation.</param>
    public static ChannelRecord Pack(long depth, in DitchCell ditch, ChannelFace? east, ChannelFace? south)
    {
        if (depth is < 0 or > MaxDepthUnits)
        {
            throw new ArgumentOutOfRangeException(
                nameof(depth), depth, $"The ditch record holds a depth of up to {MaxDepthUnits} elevation units.");
        }

        var area = (uint)ditch.AreaCm2;
        var areaLow = (area & MaxLengthCm) << AreaLowShift;

        return new ChannelRecord(
            ((uint)depth << DepthShift) | ((area >> LengthBits) & AreaHighMask), FaceWord(east), FaceWord(south),
            LengthWord(east, 0) | LengthWord(south, 1) | areaLow | ((uint)ditch.Carriers << CarriersShift));
    }

    private static uint FaceWord(ChannelFace? face) =>
        face is { } channel ? channel.WidthCm | ((uint)channel.BedUnits << BedShift) : 0;

    private static uint LengthWord(ChannelFace? face, int side) =>
        face is { } channel
            ? ((uint)channel.LengthCm << (LengthBits * side))
                | (channel.OpeningPermille == 0 ? 1u << (ShutShift + side) : 0)
            : 0;

    public static IReadOnlyList<(FaceIndex Face, ChannelFace Channel)> Decode(
        GridShape shape, uint[] headers, uint[] records)
    {
        var faces = new List<(FaceIndex Face, ChannelFace Channel)>();
        for (var chunk = 0; chunk < shape.ChunkCount; chunk++)
        {
            var header = headers.AsSpan(chunk * GpuChannelRecords.HeaderWords, GpuChannelRecords.HeaderWords);
            var at = (int)header[0] * GpuChannelRecords.RecordWords;
            foreach (var local in ChannelMask.Locals(header.Slice(1, ChannelMask.Words).ToArray()))
            {
                var cell = ChannelMask.CellAt(shape, chunk, local);
                for (var side = 0; side < 2; side++)
                {
                    if (records[at + 1 + side] != 0)
                    {
                        var face = new FaceIndex((cell * 2) + side);
                        faces.Add((face, FaceOf(records[at + 1 + side], records[at + 3], side)));
                    }
                }

                at += GpuChannelRecords.RecordWords;
            }
        }

        faces.Sort((left, right) => left.Face.Value.CompareTo(right.Face.Value));

        return faces;
    }

    private static ChannelFace FaceOf(uint face, uint lengths, int side) => new(
        (ushort)(face & WidthMask), (int)face >> BedShift, (ushort)((lengths >> (LengthBits * side)) & MaxLengthCm),
        (lengths & (1u << (ShutShift + side))) != 0 ? (ushort)0 : FullyOpenPermille, false);
}

/// <summary>The mask of a chunk: a bit per cell, row by row, and the records in the order of its bits.</summary>
internal static class ChannelMask
{
    public const int Words = 8;

    public static IEnumerable<int> Locals(uint[] mask) =>
        Enumerable.Range(0, Words * 32).Where(local => (mask[local / 32] & (1u << (local % 32))) != 0);

    public static int CellAt(GridShape shape, int chunk, int local)
    {
        var side = shape.ChunkSideCells;
        var x = ((chunk % shape.ChunksX) * side) + (local % side);
        var z = ((chunk / shape.ChunksX) * side) + (local / side);

        return (z * shape.WidthCells) + x;
    }

    // How many cells of the mask come before this one.
    public static int Rank(uint[] mask, int local)
    {
        var rank = System.Numerics.BitOperations.PopCount(mask[local / 32] & ((1u << (local % 32)) - 1));
        for (var word = 0; word < local / 32; word++)
        {
            rank += System.Numerics.BitOperations.PopCount(mask[word]);
        }

        return rank;
    }

    // The runs of records of the old block that are still there, and where they go.
    public static List<SlotRange> Kept(uint[] old, int oldBase, uint[] mask, int first)
    {
        var kept = new List<SlotRange>();
        foreach (var local in Locals(mask).Where(local => (old[local / 32] & (1u << (local % 32))) != 0))
        {
            var from = oldBase + Rank(old, local);
            var to = first + Rank(mask, local);
            if (kept.Count > 0 && kept[^1] is var run && run.From + run.Count == from && run.To + run.Count == to)
            {
                kept[^1] = run with { Count = run.Count + 1 };
            }
            else
            {
                kept.Add(new SlotRange(from, to, 1));
            }
        }

        return kept;
    }
}

/// <summary>Where the blocks of records lie in the buffer of the GPU.</summary>
internal sealed class ChannelBlocks
{
    // Blocks grow by this many records, so that a free one fits another chunk.
    private const int Step = 16;

    private readonly Dictionary<int, Stack<int>> _free = [];

    /// <summary>The records the buffer must hold.</summary>
    public int SlotsUsed { get; private set; }

    /// <summary>A block for this many records, a freed one if it fits; none for none.</summary>
    public (int Base, int Capacity) Take(int records)
    {
        var capacity = (records + Step - 1) / Step * Step;
        if (capacity == 0)
        {
            return (0, 0);
        }

        if (_free.TryGetValue(capacity, out var free) && free.TryPop(out var first))
        {
            return (first, capacity);
        }

        SlotsUsed += capacity;

        return (SlotsUsed - capacity, capacity);
    }

    public void Release(int first, int capacity)
    {
        if (!_free.TryGetValue(capacity, out var free))
        {
            _free[capacity] = free = new Stack<int>();
        }

        free.Push(first);
    }

    public void Clear()
    {
        _free.Clear();
        SlotsUsed = 0;
    }
}
