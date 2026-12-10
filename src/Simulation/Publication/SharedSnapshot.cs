using System;
using System.Buffers;
using System.Threading;

namespace TheGrass.Simulation.Publication;

/// <summary>
/// An immutable object that publications reference without copying it (ADR-0010 D4, shape B). It counts who refers to
/// it: its owner until <see cref="Retire"/>, and every publication that shares it until the view gives that one back.
/// </summary>
/// <remarks>
/// <see cref="Retire"/> and sharing belong to the simulation thread; a reference may be dropped from the view thread.
/// </remarks>
public abstract class SharedSnapshot
{
    // The owner's.
    private int _references = 1;

    private bool _retired;

    /// <summary>
    /// The owner gives it up: it will not publish it again. Throws <see cref="InvalidOperationException"/> if it had
    /// already done so.
    /// </summary>
    public void Retire()
    {
        ThrowIfRetired();
        _retired = true;
        DropReference();
    }

    internal void AddReference()
    {
        ThrowIfRetired();
        Interlocked.Increment(ref _references);
    }

    internal void DropReference()
    {
        if (Interlocked.Decrement(ref _references) == 0)
        {
            ReturnStorage();
        }
    }

    /// <summary>Called once, when the owner has retired it and no publication references it.</summary>
    protected virtual void ReturnStorage()
    {
    }

    private void ThrowIfRetired()
    {
        if (_retired)
        {
            throw new InvalidOperationException("The owner has retired this snapshot.");
        }
    }
}

/// <summary>
/// A large snapshot whose array comes from a reusable pool and goes back to it. Unlike a plain snapshot, it cannot be
/// kept once every publication that references it has been released: a reader copies what it needs for longer.
/// </summary>
public sealed class PooledSnapshot<T> : SharedSnapshot
    where T : unmanaged
{
    private readonly ArrayPool<T> _pool;
    private readonly int _length;
    private T[]? _array;

    internal PooledSnapshot(ArrayPool<T> pool, T[] array, int length)
    {
        _pool = pool;
        _array = array;
        _length = length;
    }

    /// <summary>Throws <see cref="InvalidOperationException"/> once the array has gone back to the pool.</summary>
    public ReadOnlySpan<T> Values =>
        _array is { } array
            ? new ReadOnlySpan<T>(array, 0, _length)
            : throw new InvalidOperationException("The array of this snapshot has gone back to its pool.");

    protected override void ReturnStorage()
    {
        _pool.Return(_array!);
        _array = null;
    }
}

/// <summary>Builds <see cref="PooledSnapshot{T}"/> objects.</summary>
public static class PooledSnapshot
{
    /// <summary>
    /// Rents an array of <paramref name="pool"/> and fills its first <paramref name="length"/> values, which are
    /// never written again.
    /// </summary>
    public static PooledSnapshot<T> Build<T, TState>(
        ArrayPool<T> pool, int length, TState state, SpanAction<T, TState> fill)
        where T : unmanaged
    {
        var array = pool.Rent(length);
        fill(array.AsSpan(0, length), state);
        return new PooledSnapshot<T>(pool, array, length);
    }
}

/// <summary>The snapshots of one type that a publication references; clearing it drops the references.</summary>
internal sealed class SharedColumn<TSnapshot> : IPublicationColumn
    where TSnapshot : SharedSnapshot
{
    private TSnapshot[] _snapshots = [];
    private int _count;

    public ReadOnlySpan<TSnapshot> Snapshots => new(_snapshots, 0, _count);

    public void Add(TSnapshot snapshot)
    {
        snapshot.AddReference();
        if (_count == _snapshots.Length)
        {
            Array.Resize(ref _snapshots, Math.Max(1, _snapshots.Length * 2));
        }

        _snapshots[_count] = snapshot;
        _count++;
    }

    public void Clear()
    {
        for (var i = 0; i < _count; i++)
        {
            _snapshots[i].DropReference();
        }

        // Nothing here may keep alive what the owner has replaced.
        Array.Clear(_snapshots, 0, _count);
        _count = 0;
    }
}
