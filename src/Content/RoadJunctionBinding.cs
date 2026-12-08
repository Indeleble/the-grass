using System;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Content;

/// <summary>The parameters of road junctions that the simulation reads.</summary>
public sealed record RoadJunctionParameters(JunctionDistanceCurve MinDistance) : IContentRecord
{
    public void WriteCanonical(ContentHashWriter writer) => throw new NotImplementedException();
}

/// <summary>How the parameters of road junctions are loaded from data/.</summary>
public static class RoadJunctionBinding
{
    /// <summary>The name of the parameters in the content set, and of their only entry.</summary>
    public const string Name = "road_junctions";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "logistics/roads/junctions.jsonc";

    public static ParameterBinding Parameters => throw new NotImplementedException();
}
