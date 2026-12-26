using System;
using Godot;
using TheGrass.Simulation.Water;

namespace TheGrass.WaterGpu;

/// <summary>
/// The water sheet of the GPU solver: which step was asked for, the copy of its water on the way and its decoding.
/// </summary>
internal sealed class GpuWaterSheetReads : IDisposable
{
    private readonly GpuWaterReadback _reads;

    public GpuWaterSheetReads(RenderingDevice device, GpuWaterBuffers buffers, int cellCount)
    {
        _reads = new GpuWaterReadback(device);
    }

    public int Owed => _reads.Owed;

    public void Request(long step, long? finishedStep) => throw new NotImplementedException($"{_reads} {step}");

    public void StepFinished(long step) => throw new NotImplementedException($"{_reads} {step}");

    public bool TryTake(out WaterSheet sheet) => throw new NotImplementedException($"{_reads}");

    public WaterSheet Wait(long step) => throw new NotImplementedException($"{_reads} {step}");

    public void Clear() => throw new NotImplementedException($"{_reads}");

    public void Dispose() => _reads.Dispose();
}
