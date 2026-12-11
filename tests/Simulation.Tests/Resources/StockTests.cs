using System.Linq;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Resources;
using Xunit;
using static TheGrass.Simulation.Tests.Resources.ResourceFixtures;

namespace TheGrass.Simulation.Tests.Resources;

public class StockTests
{
    private static readonly CommitGroupId GroupL = new(1);
    private static readonly CommitGroupId OtherGroup = new(2);

    private readonly ContentTable<ResourceDefinition> _catalogue = Catalogue();
    private readonly ResourceState _state;

    public StockTests() => _state = new ResourceState(_catalogue);

    private ResourceSites Sites => _state.Sites;

    private StockQueries Stock => _state.Stock;

    private StockFilter AnyStone => StockFilter.Create(_catalogue, "stone");

    [Fact]
    public void Queries_WithAReservationAndAnUnavailableStorage_SplitWhatThereIs()
    {
        TwoStonePiles();

        Assert.Equal(CubicMetres("15"), Stock.Total(AnyStone));
        Assert.Equal(CubicMetres("12"), Stock.Free(AnyStone));
        Assert.Equal(CubicMetres("7"), Stock.Reservable(AnyStone));
        Assert.Equal(CubicMetres("3"), Stock.Reserved(AnyStone));
    }

    [Fact]
    public void Queries_WithACommitment_OnlyItsGroupMayReserveIt()
    {
        var first = TwoStonePiles();

        Assert.True(Sites.TryCommit(first, Stone(1).Variant, GroupL, CubicMetres("2")));

        Assert.Equal(CubicMetres("10"), Stock.Free(AnyStone));
        Assert.Equal(CubicMetres("2"), Stock.Committed(AnyStone));
        Assert.Equal(CubicMetres("5"), Stock.Reservable(AnyStone));
        Assert.Equal(CubicMetres("7"), Stock.Reservable(AnyStone, GroupL));
        Assert.Equal(CubicMetres("5"), Stock.Reservable(AnyStone, OtherGroup));
    }

    [Theory]
    [InlineData(null, null, "5")]
    [InlineData("silt", "with", "3")]
    [InlineData("silt", null, "5")]
    [InlineData("clay", null, "0")]
    public void Reservable_OfAVariant_CountsEveryVariantThatMatches(string? substrate, string? soil, string expected)
    {
        var storage = Sites.Create(SiteKind.Storage);
        Sites.Deposit(storage, Earth("silt", "with", "3"));
        Sites.Deposit(storage, Earth("silt", "without", "2"));
        var fixedValues = new[] { (Attribute: "substrate", Value: substrate), (Attribute: "soil", Value: soil) }
            .Where(entry => entry.Value is not null)
            .Select(entry => (entry.Attribute, entry.Value!))
            .ToArray();

        var filter = StockFilter.Create(_catalogue, "earth", fixedValues);

        Assert.Equal(CubicMetres(expected), Stock.Reservable(filter));
    }

    [Theory]
    [InlineData(SiteKind.Transit)]
    [InlineData(SiteKind.Work)]
    [InlineData(SiteKind.Pile)]
    public void Total_OfWhatIsNotInStorage_IsZero(SiteKind kind)
    {
        var site = Sites.CreateOfKind(kind);

        Sites.Deposit(site, Lot.Create(_catalogue, "wood", CubicMetres("4")));

        Assert.Equal(0, Stock.Total(StockFilter.Create(_catalogue, "wood")));
    }

    [Fact]
    public void TryReserve_OnAnUnavailableStorage_IsRefusedAndTheOldReservationStays()
    {
        var closed = Storage("7");
        var open = Storage("2");
        Assert.True(Sites.TryReserve(closed, Stone(1).Variant, CubicMetres("2")));
        Sites.SetAvailable(closed, false);

        Assert.False(Sites.TryReserve(closed, Stone(1).Variant, 1));

        Assert.False(Sites.IsAvailable(closed));
        Assert.True(Sites.IsAvailable(open));
        Assert.Equal(CubicMetres("2"), Stock.Reservable(AnyStone));
        Assert.Equal(CubicMetres("2"), Stock.Reserved(AnyStone));
        Assert.Equal(CubicMetres("9"), Stock.Total(AnyStone));
    }

    [Fact]
    public void Reservable_AfterAStorageIsAvailableAgain_IncludesItOnceMore()
    {
        var storage = Storage("7");
        Sites.SetAvailable(storage, false);

        Sites.SetAvailable(storage, true);

        Assert.Equal(CubicMetres("7"), Stock.Reservable(AnyStone));
    }

    [Fact]
    public void TryReserveAndTryCommit_BeyondWhatIsFree_AreRefused()
    {
        var storage = Storage("5");
        Assert.True(Sites.TryReserve(storage, Stone(1).Variant, CubicMetres("3")));

        Assert.False(Sites.TryReserve(storage, Stone(1).Variant, CubicMetres("3")));
        Assert.False(Sites.TryCommit(storage, Stone(1).Variant, GroupL, CubicMetres("3")));
        Assert.True(Sites.TryCommit(storage, Stone(1).Variant, GroupL, CubicMetres("2")));
    }

    [Theory]
    [InlineData(SiteKind.Transit)]
    [InlineData(SiteKind.Pile)]
    public void TryReserve_OutsideAStorage_IsRefused(SiteKind kind)
    {
        var site = Sites.CreateOfKind(kind);
        Sites.Deposit(site, Stone(5));

        Assert.False(Sites.TryReserve(site, Stone(1).Variant, 1));
        Assert.False(Sites.TryCommit(site, Stone(1).Variant, GroupL, 1));
    }

    [Fact]
    public void TryWithdraw_WhatIsReservedOrCommitted_IsRefused()
    {
        var storage = Storage("5");
        Sites.TryReserve(storage, Stone(1).Variant, CubicMetres("2"));
        Sites.TryCommit(storage, Stone(1).Variant, GroupL, CubicMetres("2"));

        Assert.False(Sites.TryWithdraw(storage, Stone(1).Variant, CubicMetres("2"), out _));
        Assert.True(Sites.TryWithdraw(storage, Stone(1).Variant, CubicMetres("1"), out _));

        Assert.Equal(0, Stock.Free(AnyStone));
        Assert.Equal(CubicMetres("4"), Stock.Total(AnyStone));
    }

    [Fact]
    public void Queries_AreTheSameWhateverTheOrderOfTheStorages()
    {
        var amounts = new[] { "1", "2", "3" };
        var reversed = new ResourceState(_catalogue);

        foreach (var amount in amounts)
        {
            Storage(amount);
        }

        foreach (var amount in amounts.Reverse())
        {
            reversed.Sites.Deposit(reversed.Sites.Create(SiteKind.Storage), Stone(CubicMetres(amount)));
        }

        Assert.Equal(Stock.Total(AnyStone), reversed.Stock.Total(AnyStone));
        Assert.Equal(Stock.Reservable(AnyStone), reversed.Stock.Reservable(AnyStone));
    }

    [Fact]
    public void Queries_RebuiltFromASave_EqualTheIncrementalOnes_AndSoDoesTheState()
    {
        var first = TwoStonePiles();
        Sites.TryCommit(first, Stone(1).Variant, GroupL, CubicMetres("2"));
        Sites.TryCommit(first, Stone(1).Variant, OtherGroup, CubicMetres("1"));
        Sites.TryWithdraw(first, Stone(1).Variant, CubicMetres("1"), out _);
        var loaded = new ResourceState(_catalogue);

        var context = new CatalogueLoadContext(_catalogue);
        loaded.ImportState(new CanonicalReader(Written(_state)), loaded.StateVersion, context);
        loaded.RebuildDerived(context);

        Assert.Equal(Written(_state), Written(loaded));
        Assert.Equal(Snapshot(Stock), Snapshot(loaded.Stock));
    }

    private (long, long, long, long, long, long, long) Snapshot(StockQueries stock) => (
        stock.Total(AnyStone),
        stock.Reserved(AnyStone),
        stock.Committed(AnyStone),
        stock.Free(AnyStone),
        stock.Reservable(AnyStone),
        stock.Reservable(AnyStone, GroupL),
        stock.Reservable(AnyStone, OtherGroup));

    private static byte[] Written(ResourceState state)
    {
        var writer = new CanonicalWriter();
        state.WriteState(writer);
        return writer.WrittenBytes.ToArray();
    }

    // CA-13: A with 10 m³ of stone, 3 of them reserved, and B, unavailable, with 5 m³. Returns A.
    private SiteId TwoStonePiles()
    {
        var a = Storage("10");
        var b = Storage("5");
        Assert.True(Sites.TryReserve(a, Stone(1).Variant, CubicMetres("3")));
        Sites.SetAvailable(b, false);
        return a;
    }

    private SiteId Storage(string cubicMetres)
    {
        var storage = Sites.Create(SiteKind.Storage);
        Sites.Deposit(storage, Stone(CubicMetres(cubicMetres)));
        return storage;
    }

    private Lot Stone(long quantity) => Lot.Create(_catalogue, "stone", quantity);

    private Lot Earth(string substrate, string soil, string cubicMetres) =>
        Lot.Create(_catalogue, "earth", CubicMetres(cubicMetres), [("substrate", substrate), ("soil", soil)]);
}
