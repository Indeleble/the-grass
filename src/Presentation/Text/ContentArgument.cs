using System;

namespace TheGrass.Presentation.Text;

/// <summary>A parameter that refers to a piece of content: the composer turns it into its name and gender.</summary>
public sealed record ContentArgument
{
    public ContentArgument(string table, string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(table);
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        Table = table;
        Id = id;
    }

    public string Table { get; }

    public string Id { get; }

    // ADR-0027 D2: the key of a content name derives from its table and ID.
    internal string NameKey => $"{Table}.{Id}.name";
}
