using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Godot;

namespace TheGrass.WaterGpu;

/// <summary>
/// Reads of the GPU keyed by world step (hydrology 029c, ADR-0001 D5): a read is asked for when its step ends and
/// arrives frames later, without stalling the GPU. Waiting for one that has not arrived reads its buffer at once,
/// which is still the one the step wrote: a buffer is not given to another read until its own has arrived or been
/// taken. The buffers only grow in number and in size.
/// </summary>
internal sealed class GpuWaterReadback : IDisposable
{
    private readonly RenderingDevice _device;
    private readonly List<Slot> _slots = [];

    // What has arrived and not been taken. The callbacks of the device may come on the render thread.
    private readonly Dictionary<long, byte[]> _arrived = [];
    private readonly object _gate = new();
    private bool _disposed;

    // Asked for and not yet called back, also once dropped or released: the engine owes each one a call into .NET
    // (TD-514).
    private int _owed;

    public GpuWaterReadback(RenderingDevice device)
    {
        _device = device;
    }

    /// <summary>The asynchronous reads whose callback has not come yet, whether or not they are still wanted.</summary>
    public int Owed => Volatile.Read(ref _owed);

    /// <summary>A buffer of at least <paramref name="bytes"/> for the read of <paramref name="step"/>, to be filled
    /// and then asked for with <see cref="Request"/>. A read of the same step not yet taken is dropped.</summary>
    /// <exception cref="InvalidOperationException">The device could not create a buffer.</exception>
    public Rid Rent(long step, int bytes)
    {
        lock (_gate)
        {
            Drop(step);
            var slot = _slots.Find(free => !free.InUse && free.Capacity >= bytes) ?? NewSlot(bytes);
            slot.Hold(step, bytes);

            return slot.Buffer;
        }
    }

    /// <summary>Asks for the read of the buffer rented for <paramref name="step"/>.</summary>
    /// <exception cref="InvalidOperationException">The device refused it.</exception>
    public void Request(long step)
    {
        Slot slot;
        int ticket;
        lock (_gate)
        {
            slot = SlotOf(step) ?? throw new InvalidOperationException($"No buffer was rented for step {step}.");
            ticket = slot.Ticket;
        }

        Interlocked.Increment(ref _owed);
        var error = _device.BufferGetDataAsync(
            slot.Buffer, Callable.From<byte[]>(bytes => CallBack(slot, ticket, bytes)), 0, (uint)slot.Size);
        if (error != Error.Ok)
        {
            Interlocked.Decrement(ref _owed);
            throw new InvalidOperationException($"The read of step {step} could not be asked for: {error}.");
        }
    }

    /// <summary>Copies the first <paramref name="bytes"/> of <paramref name="source"/> as they are now and asks for
    /// their read under <paramref name="step"/>.</summary>
    /// <exception cref="InvalidOperationException">The device refused the copy or the read.</exception>
    public void RequestCopy(long step, Rid source, int bytes)
    {
        var target = Rent(step, bytes);
        var error = _device.BufferCopy(source, target, 0, 0, (uint)bytes);
        if (error != Error.Ok)
        {
            throw new InvalidOperationException($"The water of step {step} could not be copied: {error}.");
        }

        Request(step);
    }

    /// <summary>True if the read of the step was asked for and not yet taken.</summary>
    public bool Holds(long step)
    {
        lock (_gate)
        {
            return _arrived.ContainsKey(step) || SlotOf(step) is not null;
        }
    }

    /// <summary>The read of the step if it has arrived; it is then no longer held.</summary>
    public bool TryTake(long step, out byte[] bytes)
    {
        lock (_gate)
        {
            return _arrived.Remove(step, out bytes!);
        }
    }

    /// <summary>Blocking fallback: the read of the step, waiting for its buffer if it has not arrived.</summary>
    /// <exception cref="InvalidOperationException">No read of that step is held.</exception>
    public byte[] Wait(long step)
    {
        Settle(step);

        return TryTake(step, out var bytes)
            ? bytes
            : throw new InvalidOperationException($"No read of step {step} was asked for.");
    }

    /// <summary>Blocking: every read in flight arrives now, without being taken.</summary>
    public void SettleAll()
    {
        long[] steps;
        lock (_gate)
        {
            steps = _slots.Where(slot => slot.InUse).Select(slot => slot.Step).ToArray();
        }

        foreach (var step in steps)
        {
            Settle(step);
        }
    }

    /// <summary>What has arrived and not been taken, by step.</summary>
    public IReadOnlyList<(long Step, byte[] Bytes)> Arrived()
    {
        lock (_gate)
        {
            return _arrived.OrderBy(pair => pair.Key).Select(pair => (pair.Key, pair.Value)).ToArray();
        }
    }

    /// <summary>Forgets every read: those in flight are dropped when they arrive.</summary>
    public void Clear()
    {
        lock (_gate)
        {
            _arrived.Clear();
            foreach (var slot in _slots)
            {
                slot.Release();
            }
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            _arrived.Clear();
            foreach (var slot in _slots)
            {
                _device.FreeRid(slot.Buffer);
            }

            _slots.Clear();
        }
    }

    // The blocking read goes outside the lock: a callback waiting for it on the render thread would never let the
    // device finish. If the read arrives meanwhile, the callback keeps it and this read is dropped.
    private void Settle(long step)
    {
        Slot? slot;
        int ticket;
        lock (_gate)
        {
            slot = SlotOf(step);
            ticket = slot?.Ticket ?? 0;
        }

        if (slot is not null)
        {
            Arrive(slot, ticket, _device.BufferGetData(slot.Buffer, 0, (uint)slot.Size));
        }
    }

    private void CallBack(Slot slot, int ticket, byte[] bytes)
    {
        Interlocked.Decrement(ref _owed);
        Arrive(slot, ticket, bytes);
    }

    // A read that comes after its buffer was waited for, dropped or given to another step is not that step's.
    private void Arrive(Slot slot, int ticket, byte[] bytes)
    {
        lock (_gate)
        {
            if (!_disposed && slot.InUse && slot.Ticket == ticket)
            {
                Keep(slot, bytes);
            }
        }
    }

    private void Keep(Slot slot, byte[] bytes)
    {
        _arrived[slot.Step] = bytes;
        slot.Release();
    }

    private void Drop(long step)
    {
        _arrived.Remove(step);
        SlotOf(step)?.Release();
    }

    private Slot? SlotOf(long step) => _slots.Find(slot => slot.InUse && slot.Step == step);

    private Slot NewSlot(int bytes)
    {
        var slot = new Slot(GpuCompute.StorageBuffer(_device, new byte[bytes]), bytes);
        _slots.Add(slot);

        return slot;
    }

    // One buffer and the read it holds; the ticket tells a late callback from the read now in it.
    private sealed class Slot(Rid buffer, int capacity)
    {
        public Rid Buffer { get; } = buffer;

        public int Capacity { get; } = capacity;

        public bool InUse { get; private set; }

        public long Step { get; private set; }

        public int Size { get; private set; }

        public int Ticket { get; private set; }

        public void Hold(long step, int size)
        {
            InUse = true;
            Step = step;
            Size = size;
            Ticket++;
        }

        public void Release() => InUse = false;
    }
}
