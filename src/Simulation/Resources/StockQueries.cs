using System;
using System.Collections.Generic;
using TheGrass.Simulation.Content;

namespace TheGrass.Simulation.Resources;

public sealed record StockFilter
{
    public static StockFilter Create(
        IContentTable<ResourceDefinition> resources,
        string resourceId,
        IReadOnlyList<(string Attribute, string Value)>? discrete = null) =>
        throw new NotImplementedException();
}

public sealed class StockQueries
{
    public long Total(StockFilter filter) => throw new NotImplementedException();

    public long Reserved(StockFilter filter) => throw new NotImplementedException();

    public long Committed(StockFilter filter) => throw new NotImplementedException();

    public long Free(StockFilter filter) => throw new NotImplementedException();

    public long Reservable(StockFilter filter) => throw new NotImplementedException();

    public long Reservable(StockFilter filter, CommitGroupId group) => throw new NotImplementedException();
}
