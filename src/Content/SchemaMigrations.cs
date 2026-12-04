using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json.Nodes;

namespace TheGrass.Content;

/// <summary>The steps that bring the files of one schema up to its current version (ADR-0007).</summary>
public sealed class SchemaMigrations(int currentVersion)
{
    // Schema versions are counted from 1: no file has an earlier one to migrate from.
    private const int FirstVersion = 1;

    private readonly Dictionary<long, Action<JsonObject>> _steps = [];

    /// <summary>Adds the step that turns a tree of version <paramref name="fromVersion"/> into the next one.</summary>
    /// <remarks>
    /// It runs before validation, and the version of the header is raised for it afterwards. The migrated
    /// tree is read again without repeating the check for numbers too large for a decimal, which is only
    /// made on the text of the file: a step must not write one, because validation throws on it.
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">The step could never run.</exception>
    public void Register(int fromVersion, Action<JsonObject> step)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(fromVersion, FirstVersion);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(fromVersion, currentVersion);
        _steps.Add(fromVersion, step);
    }

    /// <summary>Migrates a copy of the tree: neither the document nor its file changes.</summary>
    /// <returns>
    /// False if the version cannot be brought to the current one or a step fails. A file without a readable
    /// version is returned as it is, so that validation reports it along with its other errors.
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

        var reason = WhyUnreachable(version);
        if (reason is null && version < currentVersion)
        {
            try
            {
                migrated = document.Rewrite(tree => Apply(tree, version));
            }
            // A step is arbitrary code over a tree not yet validated: whatever it throws, while it runs
            // or when what it wrote is read back, is reported against the file.
            catch (Exception exception)
            {
                reason = StepFailed(version, exception);
            }
        }

        if (reason is null)
        {
            return true;
        }

        migrated = null;
        error = new FileReport(file, document).At("/" + SchemaValidator.SchemaVersion, reason);
        return false;
    }

    private static string StepFailed(long version, Exception exception) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"la migración desde «version_esquema» {version} ha fallado ({exception.GetType().Name}: {exception.Message.ReplaceLineEndings(" ")})");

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
