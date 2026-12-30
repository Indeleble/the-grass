using System;
using System.Collections.Generic;
using Godot;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.WaterGpu;

/// <summary>
/// The summary of a step on the GPU (hydrology 029c): water_summary.glsl sums every chunk into a work buffer, and
/// one buffer per step gathers it with what the sources served and what left through the outlets, so that a
/// single read brings the whole summary. It also reads what makes the state invalid (D42).
/// </summary>
internal sealed class GpuWaterSummary : IDisposable
{
    private const string ShaderName = "TheGrass.WaterGpu.water_summary.glsl";

    // The header of water_summary.glsl, then six words per chunk.
    private const int NegativeCells = 0;
    private const int FacesNotFinite = 1;
    private const int SourceOverflows = 2;
    private const int SurfacesBeyondInt32 = 3;
    private const int ChannelsNotFinite = 4;
    private const int HeaderWords = 5;
    private const int ChunkWords = 6;

    // A unit conversion, not a design value.
    private const int CellSideCm = GridResolve.CellSizeMm / 10;

    // Two words per outlet (D41).
    private const int OutflowWords = 2;
    private const int WordBytes = sizeof(uint);

    private readonly RenderingDevice _device;
    private readonly GpuWaterBuffers _buffers;
    private readonly GpuWaterChannels _channels;
    private readonly GridShape _shape;
    private readonly Rid _shader;
    private readonly Rid _pipeline;
    private readonly Rid _work;
    private readonly Rid[] _sets;
    private readonly Rid[] _channelSets = new Rid[2];
    private int _channelGeneration;

    // What each step put in its buffer after the chunks, to read it back.
    private readonly Dictionary<long, Tail> _tails = [];

    /// <exception cref="InvalidOperationException">The shader does not compile, or a buffer cannot be created.
    /// </exception>
    public GpuWaterSummary(
        RenderingDevice device, GpuWaterBuffers buffers, GpuWaterChannels channels, GridShape shape)
    {
        _device = device;
        _buffers = buffers;
        _channels = channels;
        _shape = shape;
        _shader = GpuCompute.CompileShader(device, ShaderName);
        _pipeline = device.ComputePipelineCreate(_shader);
        _work = GpuCompute.StorageBuffer(device, new uint[ChunksEnd]);
        _sets = [Set(0), Set(1)];
    }

    private int ChunksEnd => HeaderWords + (_shape.ChunkCount * ChunkWords);

    /// <summary>Sums the state that ends <paramref name="step"/> into a buffer of <paramref name="readback"/> and
    /// asks for its read.</summary>
    public void Record(long step, GpuWaterReadback readback, GpuWaterSources sources, GpuWaterCore core, long river)
    {
        var (served, withdrawals, transfers, overflows) = sources.Results;
        var (outflow, outlets) = core.Outflow;
        var tail = new Tail(withdrawals, transfers, outlets, river);
        var target = readback.Rent(step, tail.EndWord(ChunksEnd) * WordBytes);

        Check(_device.BufferClear(_work, 0, HeaderWords * WordBytes));

        // No sources have been applied before the first step: there is nothing to flag.
        if (overflows.IsValid)
        {
            Copy(overflows, 0, _work, SourceOverflows, 1);
        }

        Dispatch();
        Copy(_work, 0, target, 0, ChunksEnd);
        Copy(served, 0, target, ChunksEnd, withdrawals + transfers);
        Copy(outflow, 0, target, ChunksEnd + withdrawals + transfers, outlets * OutflowWords);
        _tails[step] = tail;
        readback.Request(step);
    }

    /// <summary>What makes the state that ended <paramref name="step"/> invalid, or null if nothing does.</summary>
    public static string? FaultOf(byte[] bytes, long step)
    {
        var words = Words(bytes, 0, HeaderWords);
        var faults = new List<string>();
        AddFault(faults, words[NegativeCells], "cells with negative water");
        AddFault(faults, words[FacesNotFinite], "faces with a flow not finite");
        AddFault(faults, words[SourceOverflows], "cells whose inputs overflow int32");
        AddFault(faults, words[SurfacesBeyondInt32], "cells whose bed plus water overflow int32");
        AddFault(faults, words[ChannelsNotFinite], "faces with a channel flow not finite");

        return faults.Count == 0
            ? null
            : $"The water of step {step} is invalid: {string.Join(", ", faults)}. Load a state to go on.";
    }

    /// <summary>The summary a read of <paramref name="step"/> brings; it is no longer kept.</summary>
    public WaterChunkSummary Decode(long step, byte[] bytes)
    {
        _tails.Remove(step, out var tail);
        var words = Words(bytes, 0, tail!.EndWord(ChunksEnd));
        var chunks = new ChunkWater[_shape.ChunkCount];
        for (var chunk = 0; chunk < chunks.Length; chunk++)
        {
            chunks[chunk] = ChunkAt(words, HeaderWords + (chunk * ChunkWords));
        }

        var served = ChunksEnd;
        var outflow = served + tail.Withdrawals + tail.Transfers;

        return new WaterChunkSummary(step, chunks)
        {
            ServedWithdrawals = Array.AsReadOnly(Ints(words, served, tail.Withdrawals)),
            ServedTransfers = Array.AsReadOnly(Ints(words, served + tail.Withdrawals, tail.Transfers)),
            RiverInflowUnits = tail.River,
            OutflowUnits = Outflow(words, outflow, tail.Outlets),
        };
    }

    /// <summary>Forgets the steps whose reads were dropped.</summary>
    public void Clear() => _tails.Clear();

    // Freeing the work buffer frees its sets; freeing the shader frees its pipeline.
    public void Dispose()
    {
        _device.FreeRid(_work);
        _device.FreeRid(_shader);
    }

    private Rid Set(int copy)
    {
        var state = _buffers.StateBindings(copy);

        // The water, the flows and the bed of copy now in StateBindings.
        return GpuCompute.UniformSet(_device, _shader, 0, state[0], state[2], state[6], _work);
    }

    // The buffers of the channels grow, and the sets that held them go with them.
    private void BindChannels()
    {
        if (_channelGeneration == _channels.Generation)
        {
            return;
        }

        for (var copy = 0; copy < _channelSets.Length; copy++)
        {
            // The headers, the table and the flows of copy now in Bindings.
            var channels = _channels.Bindings(copy);
            _channelSets[copy] = GpuCompute.UniformSet(_device, _shader, 1, channels[0], channels[2], channels[1]);
        }

        _channelGeneration = _channels.Generation;
    }

    private void Dispatch()
    {
        BindChannels();
        var list = _device.ComputeListBegin();
        _device.ComputeListBindComputePipeline(list, _pipeline);
        _device.ComputeListBindUniformSet(list, _sets[_buffers.Current], 0);
        _device.ComputeListBindUniformSet(list, _channelSets[_buffers.Current], 1);
        uint[] grid =
        [
            (uint)_shape.ChunkCount, (uint)_shape.WidthCells, (uint)_shape.ChunkSideCells, (uint)_shape.ChunksX,
            (uint)WaterKernelCoefficients.UnitsPerElevationUnit, CellSideCm, 0u, 0u,
        ];
        GpuCompute.Dispatch(_device, list, (uint)_shape.ChunkCount, grid);
        _device.ComputeListEnd();
    }

    private void Copy(Rid source, int sourceWord, Rid target, int targetWord, int words)
    {
        if (words > 0)
        {
            Check(_device.BufferCopy(
                source, target, (uint)(sourceWord * WordBytes), (uint)(targetWord * WordBytes),
                (uint)(words * WordBytes)));
        }
    }

    private static void Check(Error error)
    {
        if (error != Error.Ok)
        {
            throw new InvalidOperationException($"The summary of the water could not be gathered: {error}.");
        }
    }

    private static void AddFault(List<string> faults, uint count, string what)
    {
        if (count > 0)
        {
            faults.Add($"{count} {what}");
        }
    }

    private static ChunkWater ChunkAt(uint[] words, int at) => new(
        (int)words[at + 3],
        (long)(words[at] | ((ulong)words[at + 1] << 32)),
        (int)words[at + 2],
        new Elevation((int)words[at + 4]),
        (int)words[at + 5]);

    private static long Outflow(uint[] words, int at, int outlets)
    {
        var left = 0L;
        for (var outlet = 0; outlet < outlets; outlet++)
        {
            var word = at + (outlet * OutflowWords);
            left += (long)(words[word] | ((ulong)words[word + 1] << 32));
        }

        return left;
    }

    private static int[] Ints(uint[] words, int at, int count)
    {
        var ints = new int[count];
        Buffer.BlockCopy(words, at * WordBytes, ints, 0, count * WordBytes);

        return ints;
    }

    private static uint[] Words(byte[] bytes, int first, int count)
    {
        var words = new uint[count];
        Buffer.BlockCopy(bytes, first * WordBytes, words, 0, count * WordBytes);

        return words;
    }

    // What a step adds after the chunks: its served amounts, its outlets and the river that entered.
    private sealed record Tail(int Withdrawals, int Transfers, int Outlets, long River)
    {
        public int EndWord(int chunksEnd) => chunksEnd + Withdrawals + Transfers + (Outlets * OutflowWords);
    }
}
