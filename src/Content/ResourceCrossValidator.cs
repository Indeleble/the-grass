using System;
using System.Collections.Generic;

namespace TheGrass.Content;

/// <summary>What the schema of the catalogue of resources cannot write (rules 2 and 4 of resources).</summary>
public sealed class ResourceCrossValidator : ICrossValidator
{
    public string Id => throw new NotImplementedException();

    public IReadOnlyList<string> Reads => throw new NotImplementedException();

    public IReadOnlyList<string> RunsAfter => [];

    public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables) =>
        throw new NotImplementedException();
}
