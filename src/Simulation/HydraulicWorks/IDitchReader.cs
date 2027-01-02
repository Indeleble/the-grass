using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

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

/// <summary>The section of a ditch and the ends at which it opens into a hole.</summary>
/// <param name="WidthCm">Width between its walls.</param>
/// <param name="DepthUnits">Chosen depth below the ground, in units of elevation.</param>
/// <param name="OpensAtStart">Whether its first face is a mouth.</param>
/// <param name="OpensAtEnd">Whether its last face is a mouth.</param>
public readonly record struct DitchProfile(int WidthCm, int DepthUnits, bool OpensAtStart, bool OpensAtEnd)
{
    /// <summary>Whether the face at a place of the chain is a mouth: the mark its canal has on the grid.</summary>
    public bool IsMouth(int place, int faceCount) =>
        (place == 0 && OpensAtStart) || (place == faceCount - 1 && OpensAtEnd);
}

/// <summary>One traced ditch.</summary>
/// <param name="Stroke">The canonical form of what was drawn (ADR-0020 D2).</param>
/// <param name="TypeId">The load integer of its type in the table of ditch types.</param>
/// <param name="Slope">Fall of the bed per metre of ditch.</param>
/// <param name="Pins">Fixed beds: none, or that of the first face, the intake.</param>
/// <param name="Profile">Its own width, depth and mouths: the type only says between which values.</param>
public sealed record Ditch(
    DitchId Id, Stroke Stroke, int TypeId, Ratio Slope, IReadOnlyList<PinnedBed> Pins, DitchState State,
    DitchProfile Profile);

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
