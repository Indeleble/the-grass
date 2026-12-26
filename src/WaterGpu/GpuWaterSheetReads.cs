using System;
using Godot;
using TheGrass.Simulation.Water;

namespace TheGrass.WaterGpu;

/// <summary>
/// The water sheet of the GPU solver: which step was asked for, the copy of its water on the way and its decoding.
/// </summary>
internal sealed class GpuWaterSheetReads : IDisposable
{
    private readonly GpuWaterBuffers _buffers;
    private readonly GpuWaterReadback _reads;
    private readonly int _cellCount;

    // Asked for and still to end; then, copied and still to be handed over.
    private long? _requestedStep;
    private long? _copiedStep;

    // Null until a step begins after a load: then no step is past, nor has any ended.
    private long? _begunStep;

    public GpuWaterSheetReads(RenderingDevice device, GpuWaterBuffers buffers, int cellCount)
    {
        _buffers = buffers;
        _reads = new GpuWaterReadback(device);
        _cellCount = cellCount;
    }

    /// <summary>As <see cref="GpuWaterReadback.Owed"/>.</summary>
    public int Owed => _reads.Owed;

    /// <summary>The last step begun since the last <see cref="Clear"/>, or null.</summary>
    public long? BegunStep => _begunStep;

    public void StepBegun(long step) => _begunStep = step;

    /// <summary>The sheet of a step that has ended is copied now; otherwise when it ends.</summary>
    /// <param name="step">The step asked for.</param>
    /// <param name="finishedStep">The step whose water the buffers hold whole, or null half way through one and
    /// before any step since a load.</param>
    /// <exception cref="InvalidOperationException">A later step has begun since the last <see cref="Clear"/>.
    /// </exception>
    public void Request(long step, long? finishedStep)
    {
        if (step < _begunStep)
        {
            throw new InvalidOperationException(
                $"No sheet of step {step} can be taken any more: step {_begunStep} has begun since.");
        }

        _requestedStep = step;
        if (step == finishedStep)
        {
            Copy(step);
        }
    }

    public void StepFinished(long step)
    {
        if (_requestedStep == step)
        {
            Copy(step);
        }
    }

    /// <summary>The sheet copied last, if it has arrived.</summary>
    public bool TryTake(out WaterSheet sheet)
    {
        sheet = _copiedStep is { } step && _reads.TryTake(step, out var bytes) ? Decode(step, bytes) : null!;

        return sheet is not null;
    }

    /// <summary>Blocking: the sheet of the step, waiting for it if it has not arrived.</summary>
    /// <exception cref="InvalidOperationException">It was not asked for, or its step has not ended.</exception>
    public WaterSheet Wait(long step) =>
        _copiedStep == step
            ? Decode(step, _reads.Wait(step))
            : throw new InvalidOperationException($"No sheet of step {step} was asked for and finished.");

    /// <summary>Forgets what was asked for and copied: a new state.</summary>
    public void Clear()
    {
        _requestedStep = null;
        _copiedStep = null;
        _begunStep = null;
        _reads.Clear();
    }

    public void Dispose() => _reads.Dispose();

    private void Copy(long step)
    {
        _reads.RequestCopy(step, _buffers.Water, _cellCount * sizeof(int));
        _copiedStep = step;
        _requestedStep = null;
    }

    private WaterSheet Decode(long step, byte[] bytes)
    {
        var water = new int[_cellCount];
        Buffer.BlockCopy(bytes, 0, water, 0, Buffer.ByteLength(water));
        _copiedStep = null;

        return new WaterSheet(step, water);
    }
}
