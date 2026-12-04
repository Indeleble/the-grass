using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Content;

/// <summary>One typed entry as it is handed to a table.</summary>
public sealed record ContentEntry<T>(string TextId, T Value, string Origin);

public sealed class ContentTable<T> : IContentTable<T>
{
    public ContentTable(IEnumerable<ContentEntry<T>> entries)
    {
        throw new NotImplementedException();
    }

    public int IdOf(string textId) => throw new NotImplementedException();

    public T Get(int id) => throw new NotImplementedException();

    public string TextIdOf(int id) => throw new NotImplementedException();

    public string OriginOf(int id) => throw new NotImplementedException();
}
