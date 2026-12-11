using System;
using System.Collections.Generic;
using TheGrass.Simulation.Entities;

namespace TheGrass.Simulation.Resources;

public readonly record struct SiteId(long Value) : IEntityId<SiteId>
{
    public static SiteId FromValue(long value) => new(value);

    public int CompareTo(SiteId other) => Value.CompareTo(other.Value);

    public static bool operator <(SiteId left, SiteId right) => left.CompareTo(right) < 0;

    public static bool operator >(SiteId left, SiteId right) => left.CompareTo(right) > 0;

    public static bool operator <=(SiteId left, SiteId right) => left.CompareTo(right) <= 0;

    public static bool operator >=(SiteId left, SiteId right) => left.CompareTo(right) >= 0;
}

public enum SiteKind : byte
{
    Storage = 1,
    Pile = 2,
    Transit = 3,
    Work = 4,
}

public sealed class ResourceSites
{
    public IReadOnlyList<SiteId> Ids => throw new NotImplementedException();

    public bool Exists(SiteId site) => throw new NotImplementedException();

    public SiteKind KindOf(SiteId site) => throw new NotImplementedException();

    public IReadOnlyList<Lot> LotsOf(SiteId site) => throw new NotImplementedException();

    internal SiteId Create(SiteKind kind) => throw new NotImplementedException();

    internal void Deposit(SiteId site, Lot lot) => throw new NotImplementedException();

    internal bool TryWithdraw(SiteId site, LotVariant variant, long quantity, out Lot? withdrawn) =>
        throw new NotImplementedException();
}
