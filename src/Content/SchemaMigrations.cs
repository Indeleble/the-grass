using System;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Nodes;

namespace TheGrass.Content;

/// <summary>The steps that bring the files of one schema up to its current version (ADR-0007).</summary>
public sealed class SchemaMigrations
{
    public SchemaMigrations(int currentVersion) => throw new NotImplementedException();

    /// <summary>Adds the step that turns a tree of version <paramref name="fromVersion"/> into the next one.</summary>
    public void Register(int fromVersion, Action<JsonObject> step) => throw new NotImplementedException();

    public bool TryMigrate(
        string file,
        JsoncDocument document,
        [NotNullWhen(true)] out JsoncDocument? migrated,
        [NotNullWhen(false)] out ContentError? error) => throw new NotImplementedException();
}
