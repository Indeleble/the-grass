using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.HydraulicWorks;

public readonly record struct DitchId : IEntityId<DitchId>
{
    public DitchId(long value) => Value = EntityIdValue.Checked(value);

    public long Value { get; }

    public static DitchId FromValue(long value) => new(value);

    public int CompareTo(DitchId other) => Value.CompareTo(other.Value);

    public static bool operator <(DitchId left, DitchId right) => left.CompareTo(right) < 0;

    public static bool operator >(DitchId left, DitchId right) => left.CompareTo(right) > 0;

    public static bool operator <=(DitchId left, DitchId right) => left.CompareTo(right) <= 0;

    public static bool operator >=(DitchId left, DitchId right) => left.CompareTo(right) >= 0;
}

/// <summary>Where a ditch is in its life; its values are saved, so new ones are added at the end.</summary>
public enum DitchState : byte
{
    Operational,
}

/// <summary>One traced ditch.</summary>
/// <param name="Stroke">The canonical form of what was drawn (ADR-0020 D2).</param>
/// <param name="TypeId">The load integer of its type in the table of ditch types.</param>
/// <param name="Slope">Fall of the bed per metre of ditch.</param>
/// <param name="Pins">Fixed beds; empty until they come after the MVP.</param>
public sealed record Ditch(
    DitchId Id, Stroke Stroke, int TypeId, Ratio Slope, IReadOnlyList<PinnedBed> Pins, DitchState State);

/// <summary>What anyone else may know of the ditches.</summary>
public interface IDitchReader
{
    int Count { get; }

    /// <summary>Every ditch, in ascending id order.</summary>
    ReadOnlySpan<DitchId> Ids { get; }

    /// <exception cref="InvalidOperationException">No such ditch.</exception>
    Ditch DitchOf(DitchId id);

    /// <summary>The faces of the ditch from its start. Derived from its stroke, never saved.</summary>
    /// <exception cref="InvalidOperationException">No such ditch.</exception>
    IReadOnlyList<ResolvedFace> FacesOf(DitchId id);
}
