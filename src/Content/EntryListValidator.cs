using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace TheGrass.Content;

/// <summary>
/// What every file of a table must hold, whether or not its schema asks for it: a list with the name of the
/// table whose entries have a text id of their own. References, cross checks and typing rely on it.
/// </summary>
internal static class EntryListValidator
{
    public const string Id = "id";

    public static IEnumerable<ContentError> Check(string table, ContentFile data)
    {
        var report = new FileReport(data.File, data.Document);
        if ((data.Document.Root as JsonObject)?[table] is not JsonArray list)
        {
            yield return report.AbsentFromRoot(table, ErrorMessages.EntryListAbsent);
            yield break;
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        var listPointer = SchemaTree.Child(string.Empty, table);
        for (var index = 0; index < list.Count; index++)
        {
            var pointer = $"{listPointer}/{index}";
            if (list[index] is not JsonObject entry)
            {
                yield return report.At(pointer, ErrorMessages.EntryWithoutId);
            }
            else if (SchemaTree.TextOf(entry[Id]) is not { Length: > 0 } id)
            {
                yield return report.AbsentFrom(pointer, Id, ErrorMessages.EntryWithoutId);
            }
            else if (!ids.Add(id))
            {
                yield return report.At(SchemaTree.Child(pointer, Id), ErrorMessages.RepeatedId);
            }
        }
    }
}
