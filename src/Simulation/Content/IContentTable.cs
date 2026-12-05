using System.Diagnostics.CodeAnalysis;

namespace TheGrass.Simulation.Content;

/// <summary>Read-only table of one kind of content (ADR-0007, Decision 9).</summary>
/// <remarks>
/// The integer id is the index of the entry in the table of this load: it is never saved and never
/// used across runs. Loops resolve text ids once and then work with integers.
/// </remarks>
public interface IContentTable<T>
{
    /// <summary>Number of entries; the ids of the table are 0 to <c>Count - 1</c>.</summary>
    int Count { get; }

    /// <summary>Whether the id names an entry, for ids that arrive from outside, as in a command.</summary>
    bool Contains(int id);

    int IdOf(string textId);

    // CA1716 only protects implementers written in other languages; the name is the ADR-0007 contract.
    [SuppressMessage("Naming", "CA1716:Identifiers should not match keywords", Justification = "ADR-0007 contract.")]
    T Get(int id);

    string TextIdOf(int id);

    /// <summary>Name of the layer (base game or mod) the entry comes from.</summary>
    string OriginOf(int id);
}
