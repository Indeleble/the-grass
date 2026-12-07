using System;
using System.Diagnostics.CodeAnalysis;

namespace TheGrass.Simulation.Entities;

/// <summary>
/// Identity inside one table; every table declares its own id struct, so a reference to one table
/// cannot be used on another. <c>default</c> is 0 and means "none" (ADR-0006, D1).
/// Ids order by <see cref="Value"/>, so that any of them can key a derived index (ADR-0015).
/// </summary>
public interface IEntityId<TSelf> : IEquatable<TSelf>, IComparable<TSelf>
    where TSelf : unmanaged, IEntityId<TSelf>
{
    long Value { get; }

    [SuppressMessage(
        "Design",
        "CA1000:Do not declare static members on generic types",
        Justification = "A static abstract factory is called through the type parameter, so the table can build ids.")]
    static abstract TSelf FromValue(long value);
}

/// <summary>The range check every id struct applies when it is built.</summary>
public static class EntityIdValue
{
    public static long Checked(long value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        return value;
    }
}
