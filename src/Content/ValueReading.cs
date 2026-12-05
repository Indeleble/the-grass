using System;
using System.Collections.Generic;
using System.Linq;

namespace TheGrass.Content;

/// <summary>
/// What describes one value of a data file: a subschema, what applies together with it, and the groups
/// of alternatives that hold for the value.
/// </summary>
/// <param name="Schema">The subschema; null where only what is below describes the value.</param>
/// <param name="Together">The readings that apply along with the subschema.</param>
/// <param name="Alternatives">For each "anyOf" or "oneOf", the readings of the branches that hold.</param>
/// <param name="Passed">The "if" that holds: it asks nothing of the value, but it does evaluate what is in it.</param>
internal sealed record ValueReading(
    Subschema? Schema,
    IReadOnlyList<ValueReading> Together,
    IReadOnlyList<IReadOnlyList<ValueReading>> Alternatives,
    ValueReading? Passed = null)
{
    public static ValueReading Nothing { get; } = new(null, [], []);

    public bool IsEmpty => Schema is null && Together.Count == 0 && Alternatives.Count == 0;

    /// <returns>Every reading that applies to the same value as this one, without this one.</returns>
    public IEnumerable<ValueReading> Applied =>
        Together.Concat(Alternatives.SelectMany(branches => branches))
            .Concat(Passed is null ? [] : [Passed]);

    /// <param name="markOf">The value of the mark on a subschema; null if it does not carry it.</param>
    /// <returns>
    /// The marks the value has to answer to. An alternative that holds and carries no mark accepts the
    /// value as it is, so nothing is asked of it by the other branches of its group.
    /// </returns>
    public IEnumerable<string> Marks(Func<Subschema, string?> markOf)
    {
        var own = Schema is not null && markOf(Schema) is { } mark ? new[] { mark } : [];
        return own
            .Concat(Together.SelectMany(part => part.Marks(markOf)))
            .Concat(Alternatives
                .Where(branches => !branches.Any(branch => !branch.CarriesMarks()))
                .SelectMany(branches => branches.SelectMany(branch => branch.Marks(markOf))));
    }

    // Any mark of the project: a branch that only carries another one is no free pass.
    private bool CarriesMarks() => Marks(AnyMark).Any();

    private static string? AnyMark(Subschema schema) => ReferenceValidator.TargetOf(schema) ?? ParameterOwnership.CitationOf(schema);
}
