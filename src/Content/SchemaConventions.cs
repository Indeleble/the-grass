using System;
using System.Collections.Generic;

namespace TheGrass.Content;

/// <summary>A file already read, with the name that errors will show.</summary>
public sealed record ContentFile(string File, JsoncDocument Document);

/// <summary>Outcome of a convention check over a set of schemas.</summary>
public sealed record ConventionReport(int SchemasChecked, IReadOnlyList<ContentError> Errors)
{
    public bool Passed => Errors.Count == 0;
}

/// <summary>Unit convention of ADR-0007: the class of every numeric field and the world suffix.</summary>
public static class SchemaConventions
{
    public static ConventionReport Check(IReadOnlyList<ContentFile> schemas) => throw new NotImplementedException();
}
