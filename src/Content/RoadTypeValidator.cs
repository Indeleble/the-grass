using System;
using System.Collections.Generic;

namespace TheGrass.Content;

/// <summary>The conditions between a road type and the limits of the network that no schema can write (CA-20).</summary>
public sealed class RoadTypeValidator : ICrossValidator
{
    public string Id => "road_types.conditions";

    public IReadOnlyList<string> Reads => [RoadTypeBinding.Name, RoadLimitsBinding.Name];

    public IReadOnlyList<string> RunsAfter => [];

    public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables) =>
        throw new NotImplementedException();
}
