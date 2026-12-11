using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;

namespace TheGrass.Simulation.Resources;

public sealed record LotVariant : IComparable<LotVariant>
{
    public int ResourceId => throw new NotImplementedException();

    public int CompareTo(LotVariant? other) => throw new NotImplementedException();

    public static bool operator <(LotVariant left, LotVariant right) => throw new NotImplementedException();

    public static bool operator >(LotVariant left, LotVariant right) => throw new NotImplementedException();

    public static bool operator <=(LotVariant left, LotVariant right) => throw new NotImplementedException();

    public static bool operator >=(LotVariant left, LotVariant right) => throw new NotImplementedException();
}

public sealed class Lot
{
    public const long ValueScale = 1_000;

    public LotVariant Variant => throw new NotImplementedException();

    public long Quantity => throw new NotImplementedException();

    public static Lot Create(
        IContentTable<ResourceDefinition> resources,
        string resourceId,
        long quantity,
        IReadOnlyList<(string Attribute, string Value)>? discrete = null,
        IReadOnlyList<(string Attribute, long Thousandths)>? continuous = null) =>
        throw new NotImplementedException();

    public bool Carries(string attributeId) => throw new NotImplementedException();

    public Int128 SumOf(string attributeId) => throw new NotImplementedException();

    public Ratio ValueOf(string attributeId) => throw new NotImplementedException();
}
