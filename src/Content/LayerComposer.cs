using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using TheGrass.Simulation.Content;

namespace TheGrass.Content;

/// <summary>Combines the layers of a table into its entries (ADR-0007, Decision 5).</summary>
public static class LayerComposer
{
    /// <summary>Applies the layers in the order received, the base game first; none of them is altered.</summary>
    /// <returns>
    /// False if any change does not fit, with every such change in <paramref name="errors"/> and no entries.
    /// </returns>
    public static bool TryCompose(
        IReadOnlyList<ContentLayer> layers,
        out IReadOnlyList<ContentEntry<JsonObject>> entries,
        out IReadOnlyList<ContentError> errors)
    {
        ArgumentNullException.ThrowIfNull(layers);

        // Sorted, so that what comes out never depends on how a container orders its keys.
        var composed = new SortedDictionary<string, ContentEntry<JsonObject>>(StringComparer.Ordinal);
        var rejected = new List<ContentError>();
        foreach (var layer in layers)
        {
            for (var index = 0; index < layer.Changes.Count; index++)
            {
                // Counted from 1, as a person would.
                if (Apply(layer.Changes[index], index + 1, layer.Origin, composed) is { } error)
                {
                    rejected.Add(error);
                }
            }
        }

        errors = rejected;
        entries = rejected.Count == 0 ? composed.Values.ToArray() : [];
        return rejected.Count == 0;
    }

    private static ContentError? Apply(
        ContentChange change, int position, string origin, SortedDictionary<string, ContentEntry<JsonObject>> composed)
    {
        if (change.Operation is LayerOperation.AddTo or LayerOperation.RemoveFrom)
        {
            throw new NotImplementedException();
        }

        if (EntryListValidator.IdOf(change.Entry) is not { } id)
        {
            var reason = ErrorMessages.ChangeWithoutId(OperationName(change.Operation), origin, position);
            return Rejection(origin, FileReport.RootKey, reason);
        }

        var exists = composed.TryGetValue(id, out var current);
        if (exists == (change.Operation == LayerOperation.Add))
        {
            var operation = OperationName(change.Operation);
            return Rejection(origin, id, exists
                ? ErrorMessages.IdAlreadyExists(operation, origin)
                : ErrorMessages.IdAbsent(operation, origin));
        }

        var value = change.Operation == LayerOperation.Patch
            ? MergePatch(current!.Value, change.Entry)
            : (JsonObject)change.Entry.DeepClone();
        composed[id] = new ContentEntry<JsonObject>(id, value, origin);
        return null;
    }

    // Errors of the composition name the origin and have no line (ADR-0007, question 1).
    private static ContentError Rejection(string origin, string key, string reason) => new(origin, null, key, reason);

    // The names the modder writes.
    private static string OperationName(LayerOperation operation) => operation switch
    {
        LayerOperation.Add => "add",
        LayerOperation.Replace => "replace",
        LayerOperation.Patch => "patch",
        _ => throw new ArgumentOutOfRangeException(nameof(operation), operation, null),
    };

    // RFC 7396: null removes a name, an object merges name by name and anything else, lists included, replaces.
    private static JsonObject MergePatch(JsonNode? target, JsonObject patch)
    {
        var merged = target is JsonObject entry ? (JsonObject)entry.DeepClone() : [];
        foreach (var (name, value) in patch)
        {
            if (value is null)
            {
                merged.Remove(name);
            }
            else
            {
                merged[name] = value is JsonObject nested ? MergePatch(merged[name], nested) : value.DeepClone();
            }
        }

        return merged;
    }
}
