using System;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Resources;
using Xunit;
using static TheGrass.Simulation.Tests.Resources.ResourceFixtures;

namespace TheGrass.Simulation.Tests.Resources;

public class LotMixingTests
{
    private readonly ContentTable<ResourceDefinition> _catalogue = Catalogue();
    private readonly ResourceSites _sites;

    public LotMixingTests() => _sites = new ResourceState(_catalogue).Sites;

    [Fact]
    public void Deposit_ThousandsOfTenths_ThenWithdrawn_LeavesExactlyNothing()
    {
        var storage = _sites.Create(SiteKind.Storage);
        var tenth = Stone(CubicMetres("0.1"));

        for (var i = 0; i < 10_000; i++)
        {
            _sites.Deposit(storage, tenth);
        }

        for (var i = 0; i < 10_000; i++)
        {
            Assert.True(_sites.TryWithdraw(storage, tenth.Variant, tenth.Quantity, out _));
        }

        Assert.Empty(_sites.LotsOf(storage));
    }

    [Fact]
    public void Deposit_OneTenthAndTwoTenths_MakeExactlyThreeTenths()
    {
        var storage = _sites.Create(SiteKind.Storage);

        _sites.Deposit(storage, Stone(CubicMetres("0.1")));
        _sites.Deposit(storage, Stone(CubicMetres("0.2")));

        Assert.Equal(CubicMetres("0.3"), Assert.Single(_sites.LotsOf(storage)).Quantity);
    }

    [Theory]
    [InlineData(SiteKind.Storage)]
    [InlineData(SiteKind.Pile)]
    public void Deposit_SameVariantInAStorageOrAPile_JoinsTheLot(SiteKind kind)
    {
        var site = _sites.CreateOfKind(kind);
        _sites.Deposit(site, Silt("with", CubicMetres("3"), 4_000, 6_000));

        _sites.Deposit(site, Silt("with", CubicMetres("2"), 4_000, 6_000));
        _sites.Deposit(site, Silt("without", CubicMetres("1")));

        Assert.Equal(
            new[] { CubicMetres("5"), CubicMetres("1") },
            _sites.LotsOf(site).Select(lot => lot.Quantity));
    }

    [Fact]
    public void Deposit_SameVariantInDifferentSites_KeepsOneLotInEach()
    {
        var sites = new[]
        {
            _sites.Create(SiteKind.Storage),
            _sites.Create(SiteKind.Storage),
            _sites.Create(SiteKind.Transit),
            _sites.Create(SiteKind.Work),
            _sites.Create(SiteKind.Work),
        };
        var amounts = new[] { "2", "2", "1", "1", "1" };

        for (var i = 0; i < sites.Length; i++)
        {
            _sites.Deposit(sites[i], Silt("with", CubicMetres(amounts[i]), 4_000, 6_000));
        }

        for (var i = 0; i < sites.Length; i++)
        {
            Assert.Equal(CubicMetres(amounts[i]), Assert.Single(_sites.LotsOf(sites[i])).Quantity);
        }
    }

    [Fact]
    public void Deposit_ContinuousAttribute_IsAveragedByQuantity()
    {
        var storage = _sites.Create(SiteKind.Storage);

        _sites.Deposit(storage, Grain(3, 4_000));
        _sites.Deposit(storage, Grain(1, 8_000));

        var lot = Assert.Single(_sites.LotsOf(storage));
        Assert.Equal(new Ratio(5, 1), lot.ValueOf("quality"));
        Assert.Equal((Int128)(20 * Lot.ValueScale), lot.SumOf("quality"));
    }

    [Fact]
    public void Deposit_AverageThatIsNotATerminatingDecimal_IsKeptExactly()
    {
        var storage = _sites.Create(SiteKind.Storage);

        _sites.Deposit(storage, Grain(1, 1_000));
        _sites.Deposit(storage, Grain(2, 0));

        var lot = Assert.Single(_sites.LotsOf(storage));
        Assert.Equal(3, lot.Quantity);
        Assert.Equal((Int128)Lot.ValueScale, lot.SumOf("quality"));
        Assert.Equal(new Ratio(1, 3), lot.ValueOf("quality"));
    }

    [Fact]
    public void Deposit_EarthWithSoil_AveragesBothAttributes_AndEarthWithoutCarriesNone()
    {
        var storage = _sites.Create(SiteKind.Storage);

        _sites.Deposit(storage, Silt("with", CubicMetres("3"), 4_000, 6_000));
        _sites.Deposit(storage, Silt("with", CubicMetres("1"), 8_000, 7_600));
        _sites.Deposit(storage, Silt("without", CubicMetres("1")));

        var withSoil = _sites.LotsOf(storage)[0];
        var withoutSoil = _sites.LotsOf(storage)[1];
        Assert.Equal(CubicMetres("4"), withSoil.Quantity);
        Assert.Equal(new Ratio(5, 1), withSoil.ValueOf("organic_pct"));
        Assert.Equal(new Ratio(32, 5), withSoil.ValueOf("ph"));
        Assert.Equal((Int128)20 * CubicMetres("1") * Lot.ValueScale, withSoil.SumOf("organic_pct"));
        Assert.False(withoutSoil.Carries("organic_pct"));
        Assert.False(withoutSoil.Carries("ph"));
    }

    [Fact]
    public void TryWithdraw_PartOfAMixedLot_ConservesTheSumOfItsAttributes()
    {
        var storage = _sites.Create(SiteKind.Storage);
        _sites.Deposit(storage, Grain(1, 1_000));
        _sites.Deposit(storage, Grain(2, 0));
        var variant = _sites.LotsOf(storage)[0].Variant;

        Assert.True(_sites.TryWithdraw(storage, variant, 1, out var withdrawn));

        var left = Assert.Single(_sites.LotsOf(storage));
        Assert.Equal(1, withdrawn!.Quantity);
        Assert.Equal(2, left.Quantity);
        Assert.Equal((Int128)Lot.ValueScale, withdrawn.SumOf("quality") + left.SumOf("quality"));
    }

    [Fact]
    public void TryWithdraw_TheWholeLot_RemovesItAndKeepsTheStorage()
    {
        var storage = _sites.Create(SiteKind.Storage);
        _sites.Deposit(storage, Grain(2, 5_000));

        Assert.True(_sites.TryWithdraw(storage, Grain(1, 0).Variant, 2, out _));

        Assert.Empty(_sites.LotsOf(storage));
        Assert.True(_sites.Exists(storage));
    }

    [Fact]
    public void TryWithdraw_TheWholeOfAPile_RemovesThePile()
    {
        var pile = _sites.CreateOfKind(SiteKind.Pile);
        _sites.Deposit(pile, Stone(2));

        Assert.True(_sites.TryWithdraw(pile, Stone(1).Variant, 2, out _));

        Assert.False(_sites.Exists(pile));
        Assert.DoesNotContain(pile, _sites.Ids);
    }

    [Fact]
    public void TryWithdraw_MoreThanThereIs_IsRefusedAndNothingChanges()
    {
        var storage = _sites.Create(SiteKind.Storage);
        _sites.Deposit(storage, Stone(2));

        Assert.False(_sites.TryWithdraw(storage, Stone(1).Variant, 3, out var withdrawn));

        Assert.Null(withdrawn);
        Assert.Equal(2, Assert.Single(_sites.LotsOf(storage)).Quantity);
    }

    [Fact]
    public void Deposit_QuantityThatWouldOverflow_ThrowsAndChangesNothing()
    {
        var storage = _sites.Create(SiteKind.Storage);
        _sites.Deposit(storage, Grain(long.MaxValue, 1_000));

        Assert.Throws<OverflowException>(() => _sites.Deposit(storage, Grain(1, 1_000)));

        var lot = Assert.Single(_sites.LotsOf(storage));
        Assert.Equal(long.MaxValue, lot.Quantity);
        Assert.Equal((Int128)long.MaxValue * 1_000, lot.SumOf("quality"));
    }

    [Fact]
    public void LotsOf_IsTheSameWhateverTheOrderOfTheDeposits()
    {
        var lots = new[] { Stone(1), Silt("without", 2), Silt("with", 3, 1_000, 2_000), Grain(4, 5_000) };
        var forward = _sites.Create(SiteKind.Storage);
        var backward = _sites.Create(SiteKind.Storage);

        foreach (var lot in lots)
        {
            _sites.Deposit(forward, lot);
        }

        foreach (var lot in lots.Reverse())
        {
            _sites.Deposit(backward, lot);
        }

        Assert.Equal(
            _sites.LotsOf(forward).Select(lot => lot.Variant),
            _sites.LotsOf(backward).Select(lot => lot.Variant));
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    public void Create_LotWithoutAPositiveQuantity_IsRejected(long quantity) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Stone(quantity));

    [Fact]
    public void Create_LotWithAnUnknownValueOrAMissingDiscreteAttribute_IsRejected()
    {
        Assert.Throws<ArgumentException>(
            () => Lot.Create(_catalogue, "earth", 1, [("substrate", "chalk"), ("soil", "with")]));
        Assert.Throws<ArgumentException>(() => Lot.Create(_catalogue, "earth", 1, [("substrate", "silt")]));
        Assert.Throws<ArgumentException>(
            () => Lot.Create(_catalogue, "grain", 1, continuous: [("quality", 10_001)]));
        Assert.Throws<ArgumentException>(
            () => Lot.Create(_catalogue, "stone", 1, continuous: [("quality", 1)]));
    }

    private Lot Stone(long quantity) => Lot.Create(_catalogue, "stone", quantity);

    private Lot Grain(long quantity, long quality) =>
        Lot.Create(_catalogue, "grain", quantity, continuous: [("quality", quality)]);

    private Lot Silt(string soil, long quantity) =>
        Lot.Create(_catalogue, "earth", quantity, [("substrate", "silt"), ("soil", soil)]);

    private Lot Silt(string soil, long quantity, long organic, long ph) =>
        Lot.Create(
            _catalogue,
            "earth",
            quantity,
            [("substrate", "silt"), ("soil", soil)],
            [("organic_pct", organic), ("ph", ph)]);
}
