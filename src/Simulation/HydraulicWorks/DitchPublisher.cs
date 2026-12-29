using System.Collections.Generic;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.HydraulicWorks;

/// <summary>One face of the chain of a published ditch.</summary>
/// <param name="LengthMm">Its share of the length of the trace.</param>
/// <param name="BedElevationUnits">The elevation of its bed, in units of <see cref="ModApi.Numerics.Elevation"/>.</param>
public readonly record struct PublishedDitchFace(FaceIndex Face, int LengthMm, int BedElevationUnits);

/// <summary>A ditch as published.</summary>
/// <param name="TypeId">The load integer of its type.</param>
/// <param name="WidthMm">The width it was dug with.</param>
/// <param name="Trace">The polyline its faces were resolved from.</param>
/// <param name="Faces">From the start of the trace.</param>
public sealed record PublishedDitch(
    long Id, int TypeId, int WidthMm, IReadOnlyList<Mm2> Trace, IReadOnlyList<PublishedDitchFace> Faces);

/// <summary>The ditches of one step, shared by reference, in ascending id order.</summary>
public sealed class PublishedDitches : SharedSnapshot
{
    public PublishedDitches(IReadOnlyList<PublishedDitch> ditches) => Ditches = ditches;

    public IReadOnlyList<PublishedDitch> Ditches { get; }
}

/// <summary>Publishes the ditches as an immutable object, rebuilt only when there are others.</summary>
public sealed class DitchPublisher : IStatePublisher
{
    public DitchPublisher(IDitchReader ditches, ITerrainReader terrain)
    {
    }

    public string PublisherId => "ditches.traces";

    public void Publish(in PublishContext context, PublicationWriter writer)
    {
    }
}
