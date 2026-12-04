using System;
using System.Collections.Generic;

namespace TheGrass.Content;

/// <summary>First validation step of ADR-0007: one file against its JSON Schema.</summary>
public sealed class SchemaValidator
{
    public SchemaValidator(string schemaText)
    {
        ArgumentNullException.ThrowIfNull(schemaText);
    }

    /// <returns>Every error of the file, ordered by line and key; empty if the file is valid.</returns>
    public IReadOnlyList<ContentError> Validate(string file, JsoncDocument document) =>
        throw new NotImplementedException();
}
