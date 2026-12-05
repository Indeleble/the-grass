using System.Collections.Generic;

namespace TheGrass.Content;

/// <summary>A check across tables, written by the system that owns it (ADR-0007, Decision 6).</summary>
public interface ICrossValidator
{
    /// <summary>Stable text id; it breaks the ties of the running order.</summary>
    string Id { get; }

    /// <summary>The tables it reads. It receives these and no other.</summary>
    IReadOnlyList<string> Reads { get; }

    /// <summary>The ids of the validators that must run before this one.</summary>
    IReadOnlyList<string> RunsAfter { get; }

    /// <param name="tables">The data file of each table of <see cref="Reads"/>, by table name.</param>
    IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables);
}
