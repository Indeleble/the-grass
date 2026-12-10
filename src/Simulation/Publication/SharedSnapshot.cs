using System;
using System.Buffers;

namespace TheGrass.Simulation.Publication;

/// <summary>An immutable object that publications reference without copying it (ADR-0010 D4, shape B).</summary>
public abstract class SharedSnapshot
{
    /// <summary>The owner gives it up: it will not publish it again.</summary>
    public void Retire() => throw new NotImplementedException();

    /// <summary>Called once, when the owner has retired it and no publication references it.</summary>
    protected virtual void ReturnStorage()
    {
    }
}

/// <summary>A large snapshot whose array comes from a reusable pool.</summary>
public sealed class PooledSnapshot<T> : SharedSnapshot
    where T : unmanaged
{
    internal PooledSnapshot()
    {
    }

    public ReadOnlySpan<T> Values => throw new NotImplementedException();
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
        where T : unmanaged => throw new NotImplementedException();
}
