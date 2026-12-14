using System;
using System.Collections.Generic;
using Godot;
using TheGrass.Simulation.Water;

namespace TheGrass.WaterGpu;

/// <summary>
/// The sources of a step on the GPU (hydrology 029d): it uploads the requests and the arrivals grouped by cell as
/// the public functions of the twin give them (CA-HID042-5), without ordering or grouping anything itself, and
/// dispatches water_sources.glsl. What each pass writes is in the shader.
/// </summary>
internal sealed class GpuWaterSources : IDisposable
{
    // The passes of water_sources.glsl, in the order they run.
    private const uint TakePass = 0;
    private const uint ArrivePass = 1;
    private const uint RainPass = 2;

    // The words of a group (cell, first, count) and of a request or an arrival (two each) in their buffers.
    private const int GroupWords = 3;
    private const int EntryWords = 2;
    private const int NotServed = -1;
    private const string ShaderName = "TheGrass.WaterGpu.water_sources.glsl";

    private readonly RenderingDevice _device;
    private readonly int _cellCount;
    private readonly Rid _shader;
    private readonly Rid _pipeline;

    // What the last step uploaded; kept until the next one, so that what it served can still be read.
    private readonly List<Rid> _stepBuffers = [];
    private Rid _stepSet;
    private Rid _served;
    private Rid _overflows;
    private int _withdrawals;
    private int _transfers;

    /// <exception cref="InvalidOperationException">The shader does not compile on this device.</exception>
    public GpuWaterSources(RenderingDevice device, int cellCount)
    {
        _device = device;
        _cellCount = cellCount;
        _shader = GpuCompute.CompileShader(device, ShaderName);
        _pipeline = device.ComputePipelineCreate(_shader);
    }

    /// <summary>Takes, arrives and rains, in that order, with a barrier between the passes.</summary>
    /// <param name="water">The copy of the water that holds the state: the copies swap at every substep.</param>
    /// <exception cref="ArgumentOutOfRangeException">An entry on a cell beyond the map.</exception>
    public void Apply(WaterStepInput input, Rid water)
    {
        var requests = WaterSources.RequestsByCell(input);
        var arrivals = WaterSources.ArrivalsByCell(input);
        var (requestGroups, requestEntries) = Flatten(requests, input.Withdrawals.Count);
        var (arrivalGroups, arrivalEntries) = Flatten(arrivals, input);

        // Checked before anything is freed: a rejected input leaves the last step readable.
        FreeStep();
        _withdrawals = input.Withdrawals.Count;
        _transfers = input.Transfers.Count;
        _served = NewBuffer(new uint[input.Withdrawals.Count + input.Transfers.Count]);
        _overflows = NewBuffer(new uint[1]);
        var rain = new int[input.Rain.Count];
        for (var i = 0; i < rain.Length; i++)
        {
            rain[i] = input.Rain[i].UnitsPerCell;
        }

        Rid[] bindings =
        [
            water, NewBuffer(requestGroups), NewBuffer(requestEntries), _served,
            NewBuffer(arrivalGroups), NewBuffer(arrivalEntries), NewBuffer(rain), _overflows,
        ];
        _stepSet = GpuCompute.UniformSet(_device, _shader, 0, bindings);
        Dispatch(requests.Count, arrivals.Count, rain.Length);
    }

    /// <summary>
    /// The buffers of the last step that the summary copies without reading them: what was served (withdrawals,
    /// then transfers) and the overflow count, one word.
    /// </summary>
    public (Rid Served, int Withdrawals, int Transfers, Rid Overflows) Results =>
        (_served, _withdrawals, _transfers, _overflows);

    /// <summary>Blocking: one read for what was served and one for the overflow count.</summary>
    /// <exception cref="InvalidOperationException">No step has been applied.</exception>
    public GpuServedWater ReadServed()
    {
        if (!_served.IsValid)
        {
            throw new InvalidOperationException("No step has been applied yet.");
        }

        // The buffer has at least one word even when nothing was requested.
        var bytes = _device.BufferGetData(_served);
        var served = new int[bytes.Length / sizeof(int)];
        Buffer.BlockCopy(bytes, 0, served, 0, bytes.Length);
        var overflows = BitConverter.ToUInt32(_device.BufferGetData(_overflows));

        return new GpuServedWater(served[.._withdrawals], served[_withdrawals..], overflows);
    }

    public void Dispose()
    {
        FreeStep();

        // Freeing the shader frees its pipeline too.
        _device.FreeRid(_shader);
    }

    private (uint[] Groups, uint[] Entries) Flatten(IReadOnlyList<CellWaterRequests> requests, int withdrawals)
    {
        var groups = new List<uint>();
        var entries = new List<uint>();
        foreach (var ofCell in requests)
        {
            AddGroup(groups, ofCell.Cell.Value, entries.Count / EntryWords, ofCell.Requests.Count);
            foreach (var request in ofCell.Requests)
            {
                entries.Add((uint)request.Units);
                entries.Add((uint)(request.IsTransfer ? withdrawals + request.Position : request.Position));
            }
        }

        return (groups.ToArray(), entries.ToArray());
    }

    private (uint[] Groups, int[] Entries) Flatten(IReadOnlyList<CellWaterArrivals> arrivals, WaterStepInput input)
    {
        var groups = new List<uint>();
        var entries = new List<int>();
        foreach (var toCell in arrivals)
        {
            AddGroup(groups, toCell.Cell.Value, entries.Count / EntryWords, toCell.Arrivals.Count);
            foreach (var arrival in toCell.Arrivals)
            {
                // A transfer brings what its source served in the take pass; anything else, its own units.
                entries.Add(
                    arrival.Kind == WaterArrivalKind.Transfer ? input.Withdrawals.Count + arrival.Position : NotServed);
                entries.Add(arrival.Kind switch
                {
                    WaterArrivalKind.Deposit => input.Deposits[arrival.Position].Units,
                    WaterArrivalKind.RiverInflow => input.RiverInflows[arrival.Position].Units,
                    _ => 0,
                });
            }
        }

        return (groups.ToArray(), entries.ToArray());
    }

    // A thread writes the cell of its group: one beyond the map would write outside the buffer.
    private void AddGroup(List<uint> groups, int cell, int first, int count)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(cell, _cellCount, "input");
        groups.Add((uint)cell);
        groups.Add((uint)first);
        groups.Add((uint)count);
    }

    private void Dispatch(int requestGroups, int arrivalGroups, int falls)
    {
        var list = _device.ComputeListBegin();
        _device.ComputeListBindComputePipeline(list, _pipeline);
        _device.ComputeListBindUniformSet(list, _stepSet, 0);
        DispatchPass(list, TakePass, requestGroups, falls);
        _device.ComputeListAddBarrier(list);
        DispatchPass(list, ArrivePass, arrivalGroups, falls);
        _device.ComputeListAddBarrier(list);
        DispatchPass(list, RainPass, falls == 0 ? 0 : _cellCount, falls);
        _device.ComputeListEnd();
    }

    // The push constant of the shader: pass, threads, falls and a word of padding to 16 bytes.
    private void DispatchPass(long list, uint pass, int threads, int falls) =>
        GpuCompute.Dispatch(_device, list, (uint)threads, [pass, (uint)threads, (uint)falls, 0u]);

    // An empty list still gets one word, which no thread reads.
    private Rid NewBuffer(Array words)
    {
        var buffer = GpuCompute.StorageBuffer(_device, words);
        _stepBuffers.Add(buffer);

        return buffer;
    }

    // The set goes first: freeing a buffer would free it on its own.
    private void FreeStep()
    {
        if (_stepSet.IsValid && _device.UniformSetIsValid(_stepSet))
        {
            _device.FreeRid(_stepSet);
        }

        foreach (var buffer in _stepBuffers)
        {
            _device.FreeRid(buffer);
        }

        _stepBuffers.Clear();
        _stepSet = default;
        _served = default;
        _overflows = default;
    }
}
