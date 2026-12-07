using System;

namespace TheGrass.Presentation.Text;

/// <summary>A parameter that refers to a piece of content: the composer turns it into its name and gender.</summary>
public sealed record ContentArgument
{
    public ContentArgument(string table, string id) => throw new NotImplementedException();

    public string Table { get; }

    public string Id { get; }
}
