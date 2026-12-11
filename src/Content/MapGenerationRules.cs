using System;
using System.Collections.Generic;
using TheGrass.Simulation.Content;

namespace TheGrass.Content;

/// <summary>The limits of the road network that the map and the routes are checked against.</summary>
public sealed record RoadLimitParameters(
    double DirtRoadMaxSlopeDeg, double MaxWalkableSlopeDeg, double MinNodeSpacingM) : IContentRecord
{
    public void WriteCanonical(ContentHashWriter writer) => throw new NotImplementedException();
}

/// <summary>How the limits of the road network are loaded from data/.</summary>
public static class RoadLimitsBinding
{
    /// <summary>The name of the parameters in the content set, and of their only entry.</summary>
    public const string Name = "road_limits";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "logistics/roads/limits.jsonc";

    public static ParameterBinding Parameters => throw new NotImplementedException();
}

/// <summary>The restrictions between generation parameters and what they lean on (generation F4).</summary>
public sealed class MapGenerationRules : ICrossValidator
{
    public string Id => "map_generation.restrictions";

    public IReadOnlyList<string> Reads => [];

    public IReadOnlyList<string> RunsAfter => [];

    public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables) =>
        throw new NotImplementedException();
}
