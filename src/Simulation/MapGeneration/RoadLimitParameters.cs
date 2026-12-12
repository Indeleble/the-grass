using System;
using TheGrass.Simulation.Content;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>The limits of the road network that the map and the routes are checked against.</summary>
public sealed record RoadLimitParameters(double MaxWalkableSlopeDeg, double MinNodeSpacingM) : IContentRecord
{
    public void WriteCanonical(ContentHashWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteDouble(MaxWalkableSlopeDeg);
        writer.WriteDouble(MinNodeSpacingM);
    }
}
