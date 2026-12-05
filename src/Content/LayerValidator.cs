using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Nodes;
using TheGrass.Simulation.Content;

namespace TheGrass.Content;

/// <summary>One kind of content that layers can change.</summary>
/// <param name="Name">The name of the table and of the list that holds its entries in the schema.</param>
/// <param name="SchemaText">The JSON Schema of the files of the table.</param>
/// <param name="Build">Turns the composed entries, already valid, into the typed table of the content set.</param>
public sealed record LayeredTable(
    string Name, string SchemaText, Func<IReadOnlyList<ContentEntry<JsonObject>>, object> Build);

/// <summary>One change of a layer and where its entry was written.</summary>
public sealed record SourcedChange(string Table, LayerOperation Operation, ContentFile Source, string EntryPointer);

/// <summary>The changes one origin, the base game or a mod, makes to the tables, in the order they apply.</summary>
public sealed record SourcedLayer(string Origin, IReadOnlyList<SourcedChange> Changes);

/// <summary>A layer in the state «Con error»: none of its changes is applied.</summary>
public sealed record LayerWithError(string Origin, IReadOnlyList<ContentError> Errors);

/// <summary>Validates each layer before and after composing it (ADR-0007, Decision 5 and question 1).</summary>
public static class LayerValidator
{
    /// <summary>Applies the layers in load order, the base game first, leaving out those with errors.</summary>
    /// <returns>False, with no content, if the base game has errors.</returns>
    public static bool TryBuild(
        IReadOnlyList<LayeredTable> tables,
        IReadOnlyList<SourcedLayer> layers,
        [NotNullWhen(true)] out ContentSet? content,
        out IReadOnlyList<LayerWithError> withError) => throw new NotImplementedException();
}
