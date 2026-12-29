using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.HydraulicWorks;

/// <summary>A bed height the player fixes on one face of the chain.</summary>
public readonly record struct PinnedBed(int Face, Elevation Bed);

/// <summary>The bed of a ditch, face by face from its start.</summary>
/// <param name="BedUnits">Bed below the elevation of each face, in units of elevation; empty when refused.</param>
/// <param name="Excavated">The earth of the whole ditch; zero when refused.</param>
/// <param name="Reason">One of <see cref="DitchReasons"/>; null if the ditch can be dug.</param>
/// <param name="FaultFace">The place in the chain of the first face at fault.</param>
public sealed record DitchBedResult(
    IReadOnlyList<int> BedUnits, Volume Excavated, string? Reason = null, int? FaultFace = null);

/// <summary>Formula F1 of hydraulic works, the same for the tool and for the command handler (ADR-0020 D2).</summary>
public static class DitchBed
{
    /// <summary>The elevation of a face is that of the lower of its two cells.</summary>
    public static Elevation GroundOf(Elevation first, Elevation second) => throw new NotImplementedException();

    public static DitchBedResult Resolve(
        ChannelChain chain,
        IReadOnlyList<Elevation> faceGrounds,
        DitchType type,
        Ratio slope,
        IReadOnlyList<PinnedBed> pins) => throw new NotImplementedException();
}
