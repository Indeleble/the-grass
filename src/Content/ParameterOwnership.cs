using System;
using System.Collections.Generic;

namespace TheGrass.Content;

/// <summary>A data file and the schema that describes it.</summary>
public sealed record DataFile(ContentFile Content, ContentFile Schema);

/// <summary>One owner per parameter (ADR-0007): no repeated keys, and citations by key that exist.</summary>
public static class ParameterOwnership
{
    public static ConventionReport Check(IReadOnlyList<ContentFile> schemas, IReadOnlyList<DataFile> data) =>
        throw new NotImplementedException();
}
