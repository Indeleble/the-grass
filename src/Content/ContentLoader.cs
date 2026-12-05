using System;
using System.Collections.Generic;
using TheGrass.Simulation.Content;

namespace TheGrass.Content;

/// <summary>The content cannot be loaded: every error that was found.</summary>
public sealed class ContentLoadException(IReadOnlyList<ContentError> errors) : Exception
{
    public IReadOnlyList<ContentError> Errors { get; } = errors;
}

/// <summary>Reads, migrates, validates and types the content of a folder (ADR-0007).</summary>
public sealed class ContentLoader(
    string folder, IReadOnlyList<TableBinding> tables, IReadOnlyList<ICrossValidator> validators) : IContentSource
{
    /// <summary>The origin of the base game: a technical id, part of the content hash.</summary>
    public const string BaseOrigin = "base";

    /// <exception cref="ContentLoadException">Any file has errors: there is no content then.</exception>
    public ContentSet Load() =>
        throw new NotImplementedException($"{folder} {tables.Count} {validators.Count}");
}
