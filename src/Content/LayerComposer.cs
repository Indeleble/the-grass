using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Text.Json;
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

        var (value, notAList) = Result(change, current?.Value);
        if (notAList is not null)
        {
            var reason = NotAListOfScalars(OperationName(change.Operation), origin);
            return Rejection(origin, $"{id}.{notAList}", reason);
        }

        composed[id] = new ContentEntry<JsonObject>(id, value, origin);
        return null;
    }

    /// <returns>
    /// What the change makes of the entry; and, if it asks for a list where there is none, the field at fault.
    /// </returns>
    private static (JsonObject Value, string? NotAList) Result(ContentChange change, JsonObject? current)
    {
        switch (change.Operation)
        {
            case LayerOperation.Patch:
                return (MergePatch(current, change.Entry), null);
            case LayerOperation.AddTo:
            case LayerOperation.RemoveFrom:
                var value = (JsonObject)current!.DeepClone();
                var lists = change.Entry.Where(member => member.Key != EntryListValidator.Id);
                return (value, ChangeLists(value, lists, change.Operation));
            default:
                return ((JsonObject)change.Entry.DeepClone(), null);
        }
    }

    // Errors of the composition name the origin and have no line (ADR-0007, question 1).
    private static ContentError Rejection(string origin, string key, string reason) => new(origin, null, key, reason);

    // The names the modder writes.
    private static string OperationName(LayerOperation operation) => operation switch
    {
        LayerOperation.Add => "add",
        LayerOperation.Replace => "replace",
        LayerOperation.Patch => "patch",
        LayerOperation.AddTo => "add_to",
        LayerOperation.RemoveFrom => "remove_from",
        _ => throw new ArgumentOutOfRangeException(nameof(operation), operation, null),
    };

    private static string NotAListOfScalars(string operation, string layer) =>
        $"'{operation}' in layer '{layer}': it needs a list of scalar values, both in the entry and in the change";

    /// <summary>Objects are gone through name by name, as in a patch, down to the lists to change.</summary>
    /// <returns>The first field that cannot be changed as a list; null if all of them have been.</returns>
    private static string? ChangeLists(
        JsonObject target, IEnumerable<KeyValuePair<string, JsonNode?>> changes, LayerOperation operation)
    {
        foreach (var (name, given) in changes)
        {
            if (ChangeField(target, name, given, operation) is { } path)
            {
                return path;
            }
        }

        return null;
    }

    private static string? ChangeField(JsonObject target, string name, JsonNode? given, LayerOperation operation)
    {
        // 'add_to' may be the first to write an optional list; there is nothing to remove from an absent one.
        if (operation == LayerOperation.AddTo && target[name] is null)
        {
            target[name] = given is JsonObject ? new JsonObject() : new JsonArray();
        }

        if (given is JsonObject nested)
        {
            if (target[name] is not JsonObject inner)
            {
                return name;
            }

            return ChangeLists(inner, nested, operation) is { } path ? $"{name}.{path}" : null;
        }

        if (!IsListOfScalars(given, out var values) || !IsListOfScalars(target[name], out var list))
        {
            return name;
        }

        if (operation == LayerOperation.AddTo)
        {
            AppendAbsent(list, values);
        }
        else
        {
            RemovePresent(list, values);
        }

        return null;
    }

    // A scalar is a text, a number or a boolean: a null inside a list is none of them.
    private static bool IsListOfScalars(JsonNode? node, [NotNullWhen(true)] out JsonArray? list)
    {
        list = node as JsonArray;
        return list is not null && list.All(item => item is JsonValue);
    }

    private static void AppendAbsent(JsonArray list, JsonArray values)
    {
        var present = KeysOf(list);
        foreach (var value in values)
        {
            if (present.Add(KeyOf(value!)))
            {
                list.Add(value!.DeepClone());
            }
        }
    }

    private static void RemovePresent(JsonArray list, JsonArray values)
    {
        var removed = KeysOf(values);
        for (var index = list.Count - 1; index >= 0; index--)
        {
            if (removed.Contains(KeyOf(list[index]!)))
            {
                list.RemoveAt(index);
            }
        }
    }

    // Looked up in a set: comparing each value with each one grows with the product of the two lengths.
    private static HashSet<string> KeysOf(JsonArray values) =>
        values.Select(value => KeyOf(value!)).ToHashSet(StringComparer.Ordinal);

    // Numbers are the same by value, however they are written: "G29" gives 1 and 1.0 the same text.
    // A text keeps its quotes, so it is never taken for a number or a boolean.
    private static string KeyOf(JsonNode scalar)
    {
        var written = scalar.ToJsonString();
        return scalar.GetValueKind() == JsonValueKind.Number
            && decimal.TryParse(written, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
                ? number.ToString("G29", CultureInfo.InvariantCulture)
                : written;
    }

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
