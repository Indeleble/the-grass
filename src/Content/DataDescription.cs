using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;

namespace TheGrass.Content;

/// <summary>A text of a data file, a value or the name of a member, and what describes it.</summary>
/// <param name="Pointer">Where it is; a name is reported where its value is.</param>
/// <param name="Text">The text.</param>
/// <param name="Reading">What describes it.</param>
internal sealed record DescribedText(string Pointer, string Text, ValueReading Reading);

/// <summary>
/// Walks a data file along its schema, taking of the alternative and conditional branches only those
/// that hold for the data.
/// </summary>
internal sealed class DataDescription(SchemaTree schema)
{
    private const string Items = "items";
    private const string Contains = "contains";
    private const string UnevaluatedItems = "unevaluatedItems";
    private const string AdditionalProperties = "additionalProperties";
    private const string UnevaluatedProperties = "unevaluatedProperties";

    private static readonly string[] AlternativeKeywords = ["anyOf", "oneOf"];

    private readonly BranchJudge _judge = new(schema.File);

    /// <returns>Every text of a data file of this schema, each holder before its own members.</returns>
    public IEnumerable<DescribedText> Texts(JsonNode? data) =>
        schema.Root is { } root ? Texts(data, string.Empty, Read(root, data, [])) : [];

    private IEnumerable<DescribedText> Texts(JsonNode? node, string pointer, ValueReading reading) => node switch
    {
        JsonObject members => Names(members, pointer, reading).Concat(members.SelectMany(member => Texts(
            member.Value,
            JsonPointerText.Child(pointer, member.Key),
            Below(reading, member.Value, holder => ForMember(holder, member.Key))))),
        JsonArray list => list.SelectMany((element, index) => Texts(
            element,
            JsonPointerText.Child(pointer, index.ToString(CultureInfo.InvariantCulture)),
            Below(reading, element, holder => ForElement(holder, index, element)))),
        _ => SchemaTree.TextOf(node) is { } text ? [new DescribedText(pointer, text, reading)] : [],
    };

    private IEnumerable<DescribedText> Names(JsonObject members, string pointer, ValueReading reading) =>
        members.Select(member => new DescribedText(
            JsonPointerText.Child(pointer, member.Key),
            member.Key,
            Below(reading, JsonValue.Create(member.Key), holder => SchemaTree.Single(holder.Schema!, "propertyNames"))));

    // The alternatives that say nothing about the inner value are dropped: they do not accept it as it is.
    private ValueReading Below(
        ValueReading holder, JsonNode? inner, System.Func<ValueReading, IEnumerable<Subschema>> describing)
    {
        var own = holder.Schema is null
            ? []
            : describing(holder).Select(subschema => Read(subschema, inner, []));
        var together = own.Concat(holder.Together.Select(part => Below(part, inner, describing)));
        var alternatives = holder.Alternatives
            .Select(branches => branches.Select(branch => Below(branch, inner, describing)));
        return Gathered(null, together, alternatives, null);
    }

    private static ValueReading Gathered(
        Subschema? subschema,
        IEnumerable<ValueReading> together,
        IEnumerable<IEnumerable<ValueReading>> alternatives,
        ValueReading? passed)
    {
        var reading = new ValueReading(
            subschema,
            [.. together.Where(part => !part.IsEmpty)],
            [.. alternatives
                .Select(branches => branches.Where(branch => !branch.IsEmpty).ToList())
                .Where(branches => branches.Count > 0)],
            passed);
        return reading.IsEmpty ? ValueReading.Nothing : reading;
    }

    // "open" holds the subschemas being read for this value, so that a recursive one ends.
    private ValueReading Read(Subschema subschema, JsonNode? value, HashSet<JsonObject> open)
    {
        if (!open.Add(subschema.Node))
        {
            return ValueReading.Nothing;
        }

        var together = new List<Subschema>(SchemaTree.Listed(subschema, "allOf"));
        if (schema.Target(subschema) is { } target)
        {
            together.Add(target);
        }

        var passed = AddConditionals(subschema, value, together);
        AddDependents(subschema, value, together);
        var alternatives = AlternativeKeywords
            .Select(keyword => Holding(SchemaTree.Listed(subschema, keyword), value, together))
            .ToList();

        var reading = Gathered(
            subschema,
            together.Select(part => Read(part, value, open)).ToList(),
            alternatives.Select(branches => branches.Select(branch => Read(branch, value, open)).ToList()).ToList(),
            passed is null ? null : Read(passed, value, open));
        open.Remove(subschema.Node);
        return reading;
    }

    /// <returns>The "if" that holds; null if there is none or it cannot be told.</returns>
    private Subschema? AddConditionals(Subschema subschema, JsonNode? value, List<Subschema> together)
    {
        if (SchemaTree.Single(subschema, "if").FirstOrDefault() is not { } condition)
        {
            return null;
        }

        var holds = _judge.Holds(condition, value);
        if (holds != false)
        {
            together.AddRange(SchemaTree.Single(subschema, "then"));
        }

        if (holds != true)
        {
            together.AddRange(SchemaTree.Single(subschema, "else"));
        }

        return holds == true ? condition : null;
    }

    private static void AddDependents(Subschema subschema, JsonNode? value, List<Subschema> together)
    {
        if (value is JsonObject members)
        {
            together.AddRange(SchemaTree.Named(subschema, "dependentSchemas")
                .Where(dependent => members.ContainsKey(dependent.Name))
                .Select(dependent => dependent.Schema));
        }
    }

    // A branch that cannot be judged goes with what always applies, so that its marks are still verified.
    private List<Subschema> Holding(IEnumerable<Subschema> branches, JsonNode? value, List<Subschema> together)
    {
        var holding = new List<Subschema>();
        foreach (var branch in branches)
        {
            var holds = _judge.Holds(branch, value);
            if (holds != false)
            {
                (holds == true ? holding : together).Add(branch);
            }
        }

        return holding;
    }

    private static IEnumerable<Subschema> ForMember(ValueReading holder, string name)
    {
        var own = holder.Schema!;
        var evaluated = Declares(own, name) || holder.Applied.Any(part => Evaluates(part, name));
        return SchemaTree.ForMember(own, name)
            .Concat(evaluated ? [] : SchemaTree.Single(own, UnevaluatedProperties));
    }

    // "unevaluatedProperties" leaves out what the keywords beside it, or those applied with it, already cover.
    private static bool Evaluates(ValueReading reading, string name) =>
        (reading.Schema is { } own && (Declares(own, name) || own.Node.ContainsKey(UnevaluatedProperties)))
        || reading.Applied.Any(part => Evaluates(part, name));

    private static bool Declares(Subschema subschema, string name) =>
        subschema.Node.ContainsKey(AdditionalProperties)
        || (subschema.Node["properties"] is JsonObject declared && declared.ContainsKey(name))
        || SchemaTree.ForPattern(subschema, name);

    private IEnumerable<Subschema> ForElement(ValueReading holder, int index, JsonNode? element)
    {
        var own = holder.Schema!;
        var evaluated = Covers(own, index, element) || holder.Applied.Any(part => Evaluates(part, index, element));
        return SchemaTree.ForElement(own, index)
            .Concat(SchemaTree.Single(own, Contains).Where(subschema => _judge.Holds(subschema, element) != false))
            .Concat(evaluated ? [] : SchemaTree.Single(own, UnevaluatedItems));
    }

    private bool Evaluates(ValueReading reading, int index, JsonNode? element) =>
        (reading.Schema is { } own && (Covers(own, index, element) || own.Node.ContainsKey(UnevaluatedItems)))
        || reading.Applied.Any(part => Evaluates(part, index, element));

    private bool Covers(Subschema subschema, int index, JsonNode? element) =>
        subschema.Node.ContainsKey(Items)
        || (subschema.Node["prefixItems"] is JsonArray prefix && index < prefix.Count)
        || SchemaTree.Single(subschema, Contains).Any(contained => _judge.Holds(contained, element) != false);
}
