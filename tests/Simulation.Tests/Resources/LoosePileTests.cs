using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Simulation.Tests.Resources.ResourceFixtures;

namespace TheGrass.Simulation.Tests.Resources;

/// <summary>Loose piles as sites of one cell (rule 9; recursos-y-materiales 012).</summary>
public class LoosePileTests
{
    private const string Miner = "mining";

    private static readonly StockFlowId Excavated = new("mining.excavated");
    private static readonly CellIndex C = new(40);
    private static readonly CellIndex Other = new(7);

    private readonly ContentTable<ResourceDefinition> _catalogue = Catalogue();
    private readonly ResourceState _state;
    private readonly CommandQueue _queue;
    private readonly StockFlowKey _excavated;

    public LoosePileTests()
    {
        _state = new ResourceState(_catalogue);
        var types = new CommandTypeRegistry();
        var emitters = new EmitterTable([Miner], []);
        var owners = new StockFlowOwners(emitters, _catalogue.IdOf);
        var ownership = new ResourceOwnership(owners);
        ownership.Declare(Excavated, ResourceChangeKind.Extraction, Miner);
        owners.Close();
        _excavated = owners.KeyOf(Excavated);
        var forms = new ContentTable<ReturnForm>(Array.Empty<ContentEntry<ReturnForm>>());
        ResourceCommands.Register(types, new LotVariantCodec(_catalogue), new StockFlowCodec(owners), forms);
        _queue = new CommandQueue(types, emitters);
        ResourceCommands.Handle(_queue, _state, ownership, forms);
    }

    private ResourceSites Sites => _state.Sites;

    // CA-18 and CA-18b: with a storage far away and none on the spot, it is born in its own cell.
    [Fact]
    public void EnterLoose_AtACell_MakesAPileThereAndLeavesStorageAndStockAlone()
    {
        var storage = Sites.Create(SiteKind.Storage);

        Emit(C, Lot.Create(_catalogue, "wood", 3));
        Emit(C, Lot.Create(_catalogue, "stone", 1));
        _queue.ApplyPending(1);

        var pile = Assert.IsType<SiteId>(Sites.PileAt(C));
        Assert.Equal(SiteKind.Pile, Sites.KindOf(pile));
        Assert.Equal(C, Sites.CellOf(pile));
        Assert.Equal([3L, 1L], Sites.LotsOf(pile).Select(lot => lot.Quantity).OrderDescending());
        Assert.Empty(Sites.LotsOf(storage));
        Assert.Equal(0, _state.Stock.Total(StockFilter.Create(_catalogue, "wood")));
    }

    // CA-19: two resources in one cell are one pile.
    [Fact]
    public void EnterLoose_TwoResourcesInOneCell_ShareOnePile()
    {
        Emit(C, Lot.Create(_catalogue, "wood", 2));
        _queue.ApplyPending(1);
        var first = Sites.PileAt(C);

        Emit(C, Lot.Create(_catalogue, "stone", 5));
        _queue.ApplyPending(2);

        Assert.Equal(first, Sites.PileAt(C));
        Assert.Equal(2, Sites.LotsOf(first!.Value).Count);
        Assert.Single(Sites.Ids);
    }

    // CA-09: any amount above zero makes a pile, and a pile at zero ceases to exist.
    [Fact]
    public void Pile_OfTheSmallestAmount_ExistsUntilItIsEmptied()
    {
        Emit(C, Lot.Create(_catalogue, "wood", 1));
        _queue.ApplyPending(1);
        var pile = Sites.PileAt(C)!.Value;

        Assert.True(Sites.TryWithdraw(pile, Variant("wood"), 1, out _));

        Assert.Null(Sites.PileAt(C));
        Assert.False(Sites.Exists(pile));
    }

    // CA-20: picked up into transit and left in another cell, where it joins the pile already there.
    [Fact]
    public void Pile_CarriedToACellWithAPile_JoinsItAndTheAccountBalances()
    {
        var from = Sites.DropOnPile(C, Lot.Create(_catalogue, "wood", 4));
        Sites.DropOnPile(Other, Lot.Create(_catalogue, "wood", 6));
        var transit = Sites.Create(SiteKind.Transit);

        Assert.True(Sites.TryWithdraw(from, Variant("wood"), 4, out var carried));
        Sites.Deposit(transit, carried!);
        Assert.Null(Sites.PileAt(C));
        Assert.Equal(10, TotalOfEverySite());

        Assert.True(Sites.TryWithdraw(transit, Variant("wood"), 4, out var left));
        var to = Sites.DropOnPile(Other, left!);

        Assert.Equal(10, Assert.Single(Sites.LotsOf(to)).Quantity);
        Assert.Equal(10, TotalOfEverySite());
    }

    [Fact]
    public void Piles_TakeTheirIdsInTheOrderTheirCommandsApply()
    {
        Emit(C, Lot.Create(_catalogue, "wood", 1));
        Emit(Other, Lot.Create(_catalogue, "wood", 1));
        _queue.ApplyPending(1);

        Assert.True(Sites.PileAt(C) < Sites.PileAt(Other));
    }

    [Fact]
    public void PileAt_AmongThousandsOfPiles_FindsEachOne()
    {
        var lot = Lot.Create(_catalogue, "wood", 1);
        var made = Enumerable.Range(0, 5_000)
            .Select(i => new CellIndex(i * 977 % 5_000))
            .Select(cell => (Cell: cell, Pile: Sites.DropOnPile(cell, lot)))
            .ToArray();

        Assert.All(made, entry => Assert.Equal(entry.Pile, Sites.PileAt(entry.Cell)));
        Assert.Null(Sites.PileAt(new CellIndex(5_000)));
    }

    [Fact]
    public void Create_APileWithNoCell_Fails()
    {
        Assert.Throws<ArgumentException>(() => Sites.Create(SiteKind.Pile));
    }

    [Fact]
    public void ExportThenImport_KeepsTheCellOfEachPile()
    {
        var pile = Sites.DropOnPile(C, Lot.Create(_catalogue, "wood", 2));
        var loaded = new ResourceState(_catalogue);
        var context = new CatalogueLoadContext(_catalogue);
        var writer = new CanonicalWriter();
        ((ISavableState)_state).ExportState(writer);

        loaded.ImportState(new CanonicalReader(writer.WrittenBytes.ToArray()), loaded.StateVersion, context);
        loaded.RebuildDerived(context);

        Assert.Equal(pile, loaded.Sites.PileAt(C));
        Assert.Equal(C, loaded.Sites.CellOf(pile));
    }

    [Fact]
    public void ImportState_OfTheVersionWithoutCells_Throws()
    {
        var writer = new CanonicalWriter();
        ((ISavableState)_state).ExportState(writer);

        Assert.Throws<InvalidDataException>(() => _state.ImportState(
            new CanonicalReader(writer.WrittenBytes.ToArray()), 1, new CatalogueLoadContext(_catalogue)));
    }

    // A load has no cell, so emptying it must not touch the pile of cell 0.
    [Fact]
    public void EmptyingALoad_LeavesThePileOfTheFirstCellInItsPlace()
    {
        var sites = new ResourceState(_catalogue).Sites;
        var first = new CellIndex(0);
        var pile = sites.DropOnPile(first, Lot.Create(_catalogue, "stone", 1));
        var load = sites.Create(SiteKind.Transit);
        sites.Deposit(load, Lot.Create(_catalogue, "stone", 1));

        Assert.True(sites.TryWithdraw(load, Variant("stone"), 1, out _));

        Assert.False(sites.Exists(load));
        Assert.Equal(pile, sites.PileAt(first));
    }

    private LotVariant Variant(string id) => Lot.Create(_catalogue, id, 1).Variant;

    private long TotalOfEverySite() => Sites.Ids.Sum(site => Sites.LotsOf(site).Sum(lot => lot.Quantity));

    private void Emit(CellIndex cell, Lot lot) =>
        _queue.SinkForSystem(Miner).Emit(ResourceCommands.LooseEntry(_excavated, cell, lot));
}
