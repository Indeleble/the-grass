using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Nodes;

namespace TheGrass.Content;

/// <summary>The steps that bring the files of one schema up to its current version (ADR-0007).</summary>
public sealed class SchemaMigrations(int currentVersion)
{
    private readonly Dictionary<long, Action<JsonObject>> _steps = [];

    /// <summary>Adds the step that turns a tree of version <paramref name="fromVersion"/> into the next one.</summary>
    /// <remarks>It runs before validation, and the version of the header is raised for it afterwards.</remarks>
    public void Register(int fromVersion, Action<JsonObject> step) => _steps.Add(fromVersion, step);

    /// <summary>Migrates a copy of the tree: neither the document nor its file changes.</summary>
    /// <returns>
    /// False if the version cannot be brought to the current one. A file without a readable version is
    /// returned as it is, so that validation reports it along with its other errors.
    /// </returns>
    public bool TryMigrate(
        string file,
        JsoncDocument document,
        [NotNullWhen(true)] out JsoncDocument? migrated,
        [NotNullWhen(false)] out ContentError? error)
    {
        ArgumentNullException.ThrowIfNull(document);
        migrated = document;
        error = null;
        if (document.Root is not JsonObject root || !SchemaValidator.TryReadVersion(root, out var version))
        {
            return true;
        }

        if (WhyUnreachable(version) is { } reason)
        {
            migrated = null;
            error = new FileReport(file, document).At("/" + SchemaValidator.SchemaVersion, reason);
            return false;
        }

        if (version < currentVersion)
        {
            migrated = document.Rewrite(tree => Apply(tree, version));
        }

        return true;
    }

    // Checked before any step runs, so a chain with a gap does not change anything.
    private string? WhyUnreachable(long version)
    {
        if (version > currentVersion)
        {
            return ErrorMessages.NewerSchemaVersion(version, currentVersion);
        }

        for (var from = version; from < currentVersion; from++)
        {
            if (!_steps.ContainsKey(from))
            {
                return ErrorMessages.NoMigration(version, currentVersion);
            }
        }

        return null;
    }

    private void Apply(JsonObject tree, long version)
    {
        for (var from = version; from < currentVersion; from++)
        {
            _steps[from](tree);
            tree[SchemaValidator.SchemaVersion] = from + 1;
        }
    }
}
