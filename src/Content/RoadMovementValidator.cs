using System;
using System.Collections.Generic;

namespace TheGrass.Content;

/// <summary>The conditions between movement parameters that no schema can write (CA-20).</summary>
public sealed class RoadMovementValidator : ICrossValidator
{
    public string Id => "road_movement.conditions";

    public IReadOnlyList<string> Reads => [RoadMovementBinding.Name, SubstrateBinding.Name];

    public IReadOnlyList<string> RunsAfter => [];

    public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables) =>
        throw new NotImplementedException();
}
