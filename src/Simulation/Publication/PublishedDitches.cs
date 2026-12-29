using System.Collections.Generic;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Publication;

/// <summary>One face of the chain of a published ditch.</summary>
/// <param name="LengthMm">Its share of the length of the trace.</param>
/// <param name="BedElevationUnits">The elevation of its bed, in units of <see cref="ModApi.Numerics.Elevation"/>.</param>
public readonly record struct PublishedDitchFace(FaceIndex Face, int LengthMm, int BedElevationUnits);

/// <summary>A ditch as published.</summary>
/// <param name="TypeId">The load integer of its type.</param>
/// <param name="WidthMm">The width it was dug with.</param>
/// <param name="Trace">The polyline its faces were resolved from.</param>
/// <param name="Faces">From the start of the trace.</param>
/// <param name="Cells">The cells the chain joins, from the start of the trace: face k is between cells k and k + 1.</param>
public sealed record PublishedDitch(
    long Id, int TypeId, int WidthMm, IReadOnlyList<Mm2> Trace, IReadOnlyList<PublishedDitchFace> Faces,
    IReadOnlyList<CellIndex> Cells);

/// <summary>The ditches of one step, shared by reference, in ascending id order.</summary>
public sealed class PublishedDitches : SharedSnapshot
{
    public PublishedDitches(IReadOnlyList<PublishedDitch> ditches) => Ditches = ditches;

    public IReadOnlyList<PublishedDitch> Ditches { get; }
}
