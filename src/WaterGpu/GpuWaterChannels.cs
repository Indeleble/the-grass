using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.WaterGpu;

/// <summary>
/// The channels of the GPU solver (obras hidráulicas 011): the headers and records of the table
/// (<see cref="GpuChannelRecords"/>) and the flow and remainder of the two faces of each record, two copies that
/// follow those of the water. <see cref="GpuWaterCore"/> binds them as set 2 of water_step.glsl;
/// <see cref="GpuWaterSummary"/>, the headers, the flows and the table as set 1 of water_summary.glsl;
/// <see cref="GpuWaterSurface"/>, the headers and the table in the set of water_surface.glsl.
/// </summary>
internal sealed class GpuWaterChannels : IDisposable
{
    private const int HeaderBytes = GpuChannelRecords.HeaderWords * sizeof(uint);
    private const int RecordBytes = GpuChannelRecords.RecordWords * sizeof(uint);

    // Two faces per record, of one word each.
    private const int FlowBytes = 2 * sizeof(uint);

    private const int Copies = 2;
    private const int FirstSlots = 16;

    private readonly RenderingDevice _device;
    private readonly GridShape _shape;
    private readonly GpuChannelRecords _records;
    private readonly Rid _headers;
    private readonly Rid[] _flows = new Rid[Copies];
    private readonly Rid[] _remainders = new Rid[Copies];
    private Rid _table;
    private int _slots;

    // The flows of the last load, until the first step brings the table whose faces take them.
    private WaterState? _loaded;

    /// <exception cref="InvalidOperationException">The device could not create a buffer.</exception>
    public GpuWaterChannels(RenderingDevice device, GridShape shape, IReadOnlyList<Elevation> bed)
    {
        _device = device;
        _shape = shape;
        _records = new GpuChannelRecords(shape, bed);
        try
        {
            _headers = Create(shape.ChunkCount * HeaderBytes);
            Grow(FirstSlots);
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    /// <summary>The bytes of headers and records the last step uploaded.</summary>
    public long BytesUploaded { get; private set; }

    /// <summary>Changes each time the buffers are others: the sets that held them are gone with them.</summary>
    public int Generation { get; private set; }

    /// <summary>The bindings of set 2 of water_step.glsl while copy <paramref name="now"/> is the one read.</summary>
    public Rid[] Bindings(int now) =>
        [_headers, _table, _flows[now], _flows[1 - now], _remainders[now], _remainders[1 - now]];

    public long BytesAllocated => (_shape.ChunkCount * (long)HeaderBytes)
        + (_slots * (long)(RecordBytes + (Copies * 2 * FlowBytes)));

    public void ThrowIfUnsupported(IReadOnlyList<ChannelEdit> edits) => _records.ThrowIfUnsupported(edits);

    /// <summary>A new state: no table, on the GPU either, and the flows of its channels wait for the first step.
    /// </summary>
    public void Load(WaterState state)
    {
        _records.Clear();
        Clear(_headers, 0, _shape.ChunkCount * HeaderBytes);
        var (faces, bits, remainders) = FlowsOf(state);
        _loaded = new WaterState(_shape);
        _loaded.LoadChannelsFrom(faces, bits, remainders);
    }

    /// <summary>Uploads what the edits of the step change. The first step after a load also gives the loaded flows
    /// to the faces that have a row; the others lose theirs, as in the twin.</summary>
    public void Apply(WaterStepInput input, int current)
    {
        BytesUploaded = 0;
        var upload = _records.Apply(input.ElevationEdits, input.ChannelEdits);
        Grow(upload.SlotsUsed);
        foreach (var block in upload.Blocks)
        {
            Write(block, current);
        }

        UploadHeaders(upload.Headers);
        UploadLoadedFlows();

        // After the loaded flows: a gate may be shut in the very input that brings the table back.
        foreach (var slot in upload.StillSlots)
        {
            foreach (var buffer in _flows.Concat(_remainders))
            {
                Clear(buffer, slot * sizeof(uint), sizeof(uint));
            }
        }
    }

    /// <summary>Blocking: puts the flow and the remainder of every channel in an exported state.</summary>
    public void ExportInto(WaterState state, int current)
    {
        if (_loaded is not null)
        {
            var (loadedFaces, loadedBits, loadedRemainders) = FlowsOf(_loaded);
            state.LoadChannelsFrom(loadedFaces, loadedBits, loadedRemainders);

            return;
        }

        var faces = _records.Faces().ToArray();
        var flows = Words(_flows[current]);
        var remainders = Words(_remainders[current]);
        state.LoadChannelsFrom(
            [.. faces.Select(face => face.Face.Value)],
            [.. faces.Select(face => flows[face.Slot])],
            [.. faces.Select(face => (int)remainders[face.Slot])]);
    }

    /// <summary>For the harness only: writes a flow that no <see cref="WaterState"/> would take on a face with a row.
    /// </summary>
    public void SpoilFlow(FaceIndex face, float flow, int current)
    {
        var slot = _records.Faces().Single(entry => entry.Face == face).Slot;
        Update(_flows[current], slot * sizeof(uint), [BitConverter.SingleToUInt32Bits(flow)]);
    }

    /// <summary>Blocking: the table as the buffers hold it.</summary>
    public IReadOnlyList<(FaceIndex Face, ChannelFace Channel)> ReadTable() =>
        GpuChannelRecords.Decode(_shape, Words(_headers), Words(_table));

    public void Dispose()
    {
        foreach (var buffer in _flows.Concat(_remainders).Append(_headers).Append(_table))
        {
            if (buffer.IsValid)
            {
                _device.FreeRid(buffer);
            }
        }
    }

    private static (int[] Faces, uint[] Bits, int[] Remainders) FlowsOf(WaterState state)
    {
        var faces = new int[state.ChannelCount];
        var bits = new uint[state.ChannelCount];
        var remainders = new int[state.ChannelCount];
        state.CopyChannelsTo(faces, bits, remainders);

        return (faces, bits, remainders);
    }

    // A moved block starts at rest, but for the records that come from the old one.
    private void Write(RecordBlock block, int current)
    {
        if (block.Moved && block.Capacity > 0)
        {
            for (var copy = 0; copy < Copies; copy++)
            {
                Move(_flows[current], _flows[copy], block, copy == current);
                Move(_remainders[current], _remainders[copy], block, copy == current);
            }
        }

        if (block.Records > 0)
        {
            Update(_table, block.Base * RecordBytes, _records.RecordsOf(block.Chunk));
            BytesUploaded += block.Records * RecordBytes;
        }
    }

    // The new block never lies on the old one (GpuChannelRecords), so both copies are written from the current one
    // before either of them changes there.
    private void Move(Rid from, Rid to, RecordBlock block, bool same)
    {
        Clear(to, block.Base * FlowBytes, block.Capacity * FlowBytes);
        foreach (var run in block.Kept)
        {
            if (same)
            {
                // A buffer cannot be copied onto itself: through a buffer of its own.
                var scratch = Create(run.Count * FlowBytes);
                try
                {
                    Copy(from, scratch, run.From * FlowBytes, 0, run.Count * FlowBytes);
                    Copy(scratch, to, 0, run.To * FlowBytes, run.Count * FlowBytes);
                }
                finally
                {
                    _device.FreeRid(scratch);
                }
            }
            else
            {
                Copy(from, to, run.From * FlowBytes, run.To * FlowBytes, run.Count * FlowBytes);
            }
        }
    }

    // Neighbouring chunks in one update: after a load they are all of them.
    private void UploadHeaders(IReadOnlyList<int> chunks)
    {
        var words = new List<uint>();
        for (var i = 0; i < chunks.Count; i++)
        {
            words.AddRange(_records.HeaderOf(chunks[i]));
            if (i + 1 == chunks.Count || chunks[i + 1] != chunks[i] + 1)
            {
                var first = chunks[i] + 1 - (words.Count / GpuChannelRecords.HeaderWords);
                Update(_headers, first * HeaderBytes, [.. words]);
                BytesUploaded += words.Count * sizeof(uint);
                words.Clear();
            }
        }
    }

    // Every block is new and at rest after a load, so each buffer goes up whole, once.
    private void UploadLoadedFlows()
    {
        if (_loaded is null)
        {
            return;
        }

        var (faces, bits, remainders) = FlowsOf(_loaded);
        _loaded = null;
        if (faces.Length == 0)
        {
            return;
        }

        var slots = _records.Faces().ToDictionary(face => face.Face.Value, face => face.Slot);
        var flows = new uint[_slots * 2];
        var owed = new uint[_slots * 2];
        for (var i = 0; i < faces.Length; i++)
        {
            if (slots.TryGetValue(faces[i], out var slot))
            {
                (flows[slot], owed[slot]) = (bits[i], (uint)remainders[i]);
            }
        }

        for (var copy = 0; copy < Copies; copy++)
        {
            Update(_flows[copy], 0, flows);
            Update(_remainders[copy], 0, owed);
        }
    }

    // Twice the size, with what it held. Freeing a buffer frees the sets of the core, the summary and the surface that
    // hold it: the generation tells them to build theirs again.
    private void Grow(int slots)
    {
        if (slots <= _slots)
        {
            return;
        }

        var grown = Math.Max(slots, _slots * 2);

        // Before the first buffer goes, so that a growth that fails half way is seen too.
        Generation++;
        _table = Resize(_table, RecordBytes, grown);
        for (var copy = 0; copy < Copies; copy++)
        {
            _flows[copy] = Resize(_flows[copy], FlowBytes, grown);
            _remainders[copy] = Resize(_remainders[copy], FlowBytes, grown);
        }

        _slots = grown;
    }

    private Rid Resize(Rid buffer, int bytesPerSlot, int slots)
    {
        var next = Create(slots * bytesPerSlot);
        if (buffer.IsValid)
        {
            Copy(buffer, next, 0, 0, _slots * bytesPerSlot);
            _device.FreeRid(buffer);
        }

        return next;
    }

    // Zeroed: a chunk without a header has no channels.
    private Rid Create(int bytes)
    {
        var buffer = _device.StorageBufferCreate((uint)bytes, new byte[bytes]);

        return buffer.IsValid
            ? buffer
            : throw new InvalidOperationException("The rendering device could not create a buffer of the channels.");
    }

    private void Update(Rid buffer, int offset, uint[] words)
    {
        var bytes = new byte[words.Length * sizeof(uint)];
        Buffer.BlockCopy(words, 0, bytes, 0, bytes.Length);
        Check(_device.BufferUpdate(buffer, (uint)offset, (uint)bytes.Length, bytes));
    }

    private void Clear(Rid buffer, int offset, int bytes) =>
        Check(_device.BufferClear(buffer, (uint)offset, (uint)bytes));

    private void Copy(Rid from, Rid to, int fromOffset, int toOffset, int bytes) =>
        Check(_device.BufferCopy(from, to, (uint)fromOffset, (uint)toOffset, (uint)bytes));

    private uint[] Words(Rid buffer)
    {
        var bytes = _device.BufferGetData(buffer);
        var words = new uint[bytes.Length / sizeof(uint)];
        Buffer.BlockCopy(bytes, 0, words, 0, bytes.Length);

        return words;
    }

    private static void Check(Error error)
    {
        if (error != Error.Ok)
        {
            throw new InvalidOperationException($"A buffer of the channels could not be changed: {error}.");
        }
    }
}
