using System;
using System.Linq;
using Godot;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.WaterGpu;

/// <summary>
/// The substeps of a step on the GPU (hydrology 029b): it uploads what the step needs (its coefficients, the
/// chunks of its inputs, channel edits and outlets) and runs water_step.glsl, all the substeps of one call in one compute list.
/// The GPU chooses the active chunks itself, without reading back and without indirect dispatch. What each pass
/// does is in the shader.
/// </summary>
internal sealed class GpuWaterCore : IDisposable
{
    private const string ShaderName = "TheGrass.WaterGpu.water_step.glsl";

    // The passes of water_step.glsl.
    private const uint ResetPass = 0;
    private const uint HoldsPass = 1;
    private const uint ActivatePass = 2;
    private const uint StillPass = 3;
    private const uint MovePass = 4;
    private const uint ApplyPass = 5;
    private const uint DrainPass = 6;
    private const uint CarryProbePass = 7;

    // The bits of the chunk inputs of water_step.glsl.
    private const uint InputsBit = 1;
    private const uint OutletsBit = 2;

    // A unit conversion of the side of a cell, not a design value.
    private const int CellSideCm = GridResolve.CellSizeMm / 10;

    // Two words per outlet: what left, as a 64-bit unsigned integer (D41).
    private const int OutflowWords = 2;

    private readonly RenderingDevice _device;
    private readonly GpuWaterBuffers _buffers;
    private readonly GridShape _shape;
    private readonly WaterSolverParameters _parameters;
    private readonly Rid _shader;
    private readonly Rid _pipeline;
    private readonly Rid[] _stateSets;
    private readonly GpuWaterChannels _channels;
    private readonly Rid[] _channelSets = new Rid[2];
    private int _channelGeneration;
    private readonly Rid _coefficients;
    private readonly Rid _chunkInputs;

    // They only grow, so that a step allocates nothing unless it has more outlets than any before.
    private Rid _outlets;
    private Rid _outflow;
    private int _outletCapacity;
    private int _outletCount;
    private Rid _stepSet;

    /// <exception cref="InvalidOperationException">The shader does not compile on this device, or a buffer
    /// cannot be created.</exception>
    public GpuWaterCore(
        RenderingDevice device, GpuWaterBuffers buffers, GpuWaterChannels channels, GridShape shape,
        WaterSolverParameters parameters)
    {
        _device = device;
        _channels = channels;
        _buffers = buffers;
        _shape = shape;
        _parameters = parameters;
        _shader = GpuCompute.CompileShader(device, ShaderName);
        _pipeline = device.ComputePipelineCreate(_shader);
        _stateSets = [StateSet(0), StateSet(1)];
        _coefficients = GpuCompute.StorageBuffer(device, Coefficients(1));
        _chunkInputs = GpuCompute.StorageBuffer(device, new uint[shape.ChunkCount]);
        GrowOutlets(1);
        BindChannels();
    }

    /// <summary>Uploads what the step needs and clears its outflow.</summary>
    public void BeginStep(WaterStepInput input, int substeps)
    {
        BindChannels();
        var outlets = input.Outlets.Select(cell => cell.Value).Distinct().ToArray();
        GrowOutlets(outlets.Length);
        _outletCount = outlets.Length;
        Update(_coefficients, Coefficients(substeps));
        Update(_chunkInputs, ChunkInputs(input));
        Update(_outlets, outlets.Length == 0 ? new uint[1] : outlets);
        Update(_outflow, new uint[_outletCapacity * OutflowWords]);
    }

    /// <summary>Runs <paramref name="count"/> substeps from <paramref name="first"/>, the index within the step,
    /// which sets the pace of the activation.</summary>
    public void Run(int first, int count, bool everyChunk)
    {
        var list = _device.ComputeListBegin();
        _device.ComputeListBindComputePipeline(list, _pipeline);
        _device.ComputeListBindUniformSet(list, _stepSet, 1);
        for (var substep = first; substep < first + count; substep++)
        {
            _device.ComputeListBindUniformSet(list, _stateSets[_buffers.Current], 0);
            _device.ComputeListBindUniformSet(list, _channelSets[_buffers.Current], 2);
            if (substep % _parameters.ActivationPeriodSubsteps == 0)
            {
                Refresh(list, substep, everyChunk);
            }

            Pass(list, MovePass, _shape.CellCount, substep);
            Pass(list, ApplyPass, _shape.CellCount, substep);
            Pass(list, DrainPass, _outletCount, substep);
            _buffers.Swap();
        }

        _device.ComputeListEnd();
    }

    /// <summary>What left through each outlet in the step, two words each (D41), for the summary to copy.</summary>
    public (Rid Buffer, int Outlets) Outflow => (_outflow, _outletCount);

    /// <summary>Blocking: the units that left through the outlets in the step.</summary>
    public long ReadOutflow()
    {
        var bytes = _device.BufferGetData(_outflow);
        var words = new uint[bytes.Length / sizeof(uint)];
        Buffer.BlockCopy(bytes, 0, words, 0, bytes.Length);
        var left = 0L;
        for (var outlet = 0; outlet < _outletCount; outlet++)
        {
            left += (long)(words[outlet * OutflowWords] | ((ulong)words[(outlet * OutflowWords) + 1] << 32));
        }

        return left;
    }

    /// <summary>Blocking, for the harness only: runs the carry of the core alone. It overwrites the state.
    /// </summary>
    public (int[] Units, int[] Remainders) ProbeCarry(float[] movements, int[] remainders, int[] caps)
    {
        _buffers.UploadCarryProbe(movements, remainders, caps);
        var list = _device.ComputeListBegin();
        _device.ComputeListBindComputePipeline(list, _pipeline);
        _device.ComputeListBindUniformSet(list, _stepSet, 1);
        _device.ComputeListBindUniformSet(list, _stateSets[_buffers.Current], 0);
        _device.ComputeListBindUniformSet(list, _channelSets[_buffers.Current], 2);
        Pass(list, CarryProbePass, movements.Length, 0);
        _device.ComputeListEnd();

        return _buffers.ReadCarryProbe(movements.Length);
    }

    public void Dispose()
    {
        foreach (var buffer in (ReadOnlySpan<Rid>)[_coefficients, _chunkInputs, _outlets, _outflow])
        {
            if (buffer.IsValid)
            {
                _device.FreeRid(buffer);
            }
        }

        // Freeing a buffer frees the sets that hold it; freeing the shader frees its pipeline.
        _device.FreeRid(_shader);
    }

    // ActiveChunks.Refresh and the stilling of the chunks it turns off.
    private void Refresh(long list, int substep, bool everyChunk)
    {
        Pass(list, ResetPass, _shape.ChunkCount, substep);
        Pass(list, HoldsPass, _shape.CellCount, substep, everyChunk);
        Pass(list, ActivatePass, _shape.ChunkCount, substep);
        Pass(list, StillPass, _shape.CellCount, substep);
    }

    // The push constant: pass, threads, substep within the step and whether every chunk is computed.
    private void Pass(long list, uint pass, int threads, int substep, bool everyChunk = false)
    {
        GpuCompute.Dispatch(_device, list, (uint)threads, [pass, (uint)threads, (uint)substep, everyChunk ? 1u : 0u]);
        _device.ComputeListAddBarrier(list);
    }

    private Rid StateSet(int now) => GpuCompute.UniformSet(_device, _shader, 0, _buffers.StateBindings(now));

    // The sets of buffers that have been freed went with them: there is nothing to free here.
    private void BindChannels()
    {
        if (_channelGeneration == _channels.Generation)
        {
            return;
        }

        for (var now = 0; now < _channelSets.Length; now++)
        {
            _channelSets[now] = GpuCompute.UniformSet(_device, _shader, 2, _channels.Bindings(now));
        }

        _channelGeneration = _channels.Generation;
    }

    private void GrowOutlets(int outlets)
    {
        if (outlets <= _outletCapacity)
        {
            return;
        }

        // Freeing the buffers frees the set that holds them.
        foreach (var buffer in (ReadOnlySpan<Rid>)[_outlets, _outflow])
        {
            if (buffer.IsValid)
            {
                _device.FreeRid(buffer);
            }
        }

        _outletCapacity = outlets;
        _outlets = GpuCompute.StorageBuffer(_device, new uint[outlets]);
        _outflow = GpuCompute.StorageBuffer(_device, new uint[outlets * OutflowWords]);
        _stepSet = GpuCompute.UniformSet(_device, _shader, 1, _coefficients, _chunkInputs, _outlets, _outflow);
    }

    // The block Coefficients of water_step.glsl, in its order: the grid and the integers, then the floats. Every
    // number of the core comes from WaterKernelCoefficients (CA-HID029b-11).
    private byte[] Coefficients(int substeps)
    {
        var kernel = new WaterKernelCoefficients(_parameters, substeps);
        int[] integers =
        [
            _shape.WidthCells, _shape.HeightCells, _shape.ChunkSideCells, _shape.ChunksX, _shape.ChunksZ,
            kernel.FilmUnits, WaterKernelCoefficients.DonorShare, WaterKernelCoefficients.RemainderScale,
            kernel.ActivationReachCells, (int)WaterKernelCoefficients.UnitsPerElevationUnit, CellSideCm,
        ];
        float[] floats =
        [
            (float)kernel.SubstepSeconds, (float)kernel.Theta, (float)kernel.FrictionFactor,
            (float)WaterKernelCoefficients.Gravity, (float)WaterKernelCoefficients.UnitDepthMetres,
            (float)WaterKernelCoefficients.CellSideMetres, (float)WaterKernelCoefficients.UnitsPerCubicMetre,
            (float)WaterKernelCoefficients.CubeRootLimit,
        ];
        var bytes = new byte[Buffer.ByteLength(integers) + Buffer.ByteLength(floats)];
        Buffer.BlockCopy(integers, 0, bytes, 0, Buffer.ByteLength(integers));
        Buffer.BlockCopy(floats, 0, bytes, Buffer.ByteLength(integers), Buffer.ByteLength(floats));

        return bytes;
    }

    // WaterSources.Chunks (computed at substep 0, every chunk if it rains) and OutletChunks (at every refresh). The
    // chunks of the channel edits too (CpuWaterSolver.FirstChunks): a new channel may let out water that was too
    // shallow to keep its chunk active.
    private uint[] ChunkInputs(WaterStepInput input)
    {
        var chunks = new uint[_shape.ChunkCount];
        if (input.Rain.Any(fall => fall.UnitsPerCell > 0))
        {
            Array.Fill(chunks, InputsBit);
        }

        foreach (var cell in WaterSources.Cells(input))
        {
            chunks[_shape.ChunkOf(cell).Value] |= InputsBit;
        }

        foreach (var edit in input.ChannelEdits)
        {
            chunks[_shape.ChunkOf(new CellIndex(edit.Face.Value / 2)).Value] |= InputsBit;
        }

        foreach (var cell in input.Outlets)
        {
            chunks[_shape.ChunkOf(cell).Value] |= InputsBit | OutletsBit;
        }

        return chunks;
    }

    private void Update(Rid buffer, Array words)
    {
        var bytes = words as byte[] ?? new byte[Buffer.ByteLength(words)];
        if (words is not byte[])
        {
            Buffer.BlockCopy(words, 0, bytes, 0, bytes.Length);
        }

        var error = _device.BufferUpdate(buffer, 0, (uint)bytes.Length, bytes);
        if (error != Error.Ok)
        {
            throw new InvalidOperationException($"A buffer of the step could not be updated: {error}.");
        }
    }
}
