using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Resources;

/// <summary>A storage that ceases to exist leaves what it kept in piles (recursos-y-materiales 015).</summary>
public class RemovedStorageTests
{
    private const string Owner = "terraforming";

    private static readonly CommitGroupId GroupL = new(1);
    private static readonly CellIndex Near = new(3);
    private static readonly CellIndex Far = new(9);

    private readonly ContentTable<ResourceDefinition> _catalogue = ResourceFixtures.Catalogue();
    private readonly ResourceState _state;
    private readonly ConservationAudit _audit;
    private readonly CommandQueue _queue;

    public RemovedStorageTests()
    {
        _audit = new ConservationAudit(_catalogue);
        _state = new ResourceState(_catalogue, _audit);
        var types = new CommandTypeRegistry();
        var emitters = new EmitterTable([Owner], []);
        var owners = new StockFlowOwners(emitters, _catalogue.IdOf);
        var ownership = new ResourceOwnership(owners);
        owners.Close();
        TransferCommands.Register(types, new LotVariantCodec(_catalogue), new StockFlowCodec(owners));
        _queue = new CommandQueue(types, emitters);
        TransferCommands.Handle(_queue, _state, ownership);
    }

    private ResourceSites Sites => _state.Sites;

    private LotVariant Stone => Lot.Create(_catalogue, "stone", 1).Variant;

    // CA-22b
    [Fact]
    public void Remove_AStorageWithReservedAndCommitted_LeavesPilesWithNothingSetAside()
    {
        var storage = Storage(3);
        Assert.True(Sites.TryReserve(storage, Stone, 1));
        Assert.True(Sites.TryCommit(storage, Stone, GroupL, 1));

        var outcome = Remove(storage, Near, Far);

        Assert.True(outcome.Applied);
        Assert.False(Sites.Exists(storage));
        Assert.Equal(1, AmountInPile(Near));
        Assert.Equal(2, AmountInPile(Far));
        Assert.Equal(0, SetAsideInPile(Near) + SetAsideInPile(Far));
        Assert.Empty(_audit.Check(Sites));
        Assert.Empty(Sites.Stock.Variants);
    }

    // Cells are taken in the order of their index, whatever the order the owner names them in.
    [Fact]
    public void Remove_WithTheCellsInAnotherOrder_SharesTheSameWay()
    {
        var storage = Storage(3);

        Remove(storage, Far, Near);

        Assert.Equal(1, AmountInPile(Near));
        Assert.Equal(2, AmountInPile(Far));
    }

    [Fact]
    public void Remove_WithLessThanOneUnitPerCell_MakesNoEmptyPile()
    {
        var storage = Storage(1);

        Remove(storage, Near, Far);

        Assert.Null(Sites.PileAt(Near));
        Assert.Equal(1, AmountInPile(Far));
    }

    [Fact]
    public void Remove_OntoAPileThatIsThere_JoinsIt()
    {
        var storage = Storage(2);
        Sites.DropOnPile(Near, Lot.Create(_catalogue, "stone", 5));

        Remove(storage, Near);

        Assert.Equal(7, AmountInPile(Near));
    }

    // CA-REC015-2
    [Fact]
    public void Remove_AnEmptyStorage_LeavesNoPile()
    {
        var storage = Sites.Create(SiteKind.Storage);

        var outcome = Remove(storage, Near);

        Assert.True(outcome.Applied);
        Assert.Empty(Sites.Ids);
    }

    // CA-REC015-2
    [Fact]
    public void Remove_ASiteThatDoesNotExist_IsRejected()
    {
        Storage(1);

        AssertRejected(ResourceFlowRejections.NoSuchSite, new SiteId(99), Near);
    }

    [Fact]
    public void Remove_ASiteThatIsNotAStorage_IsRejected()
    {
        var work = Sites.Create(SiteKind.Work);

        AssertRejected(TransferRejections.WrongKindOfSite, work, Near);
    }

    [Fact]
    public void Remove_WhenAPileCannotHoldItsShare_ChangesNothing()
    {
        var storage = Storage(2);
        Sites.DropOnPile(Far, Lot.Create(_catalogue, "stone", long.MaxValue));

        AssertRejected(ResourceFlowRejections.DoesNotFit, storage, Near, Far);
    }

    [Theory]
    [InlineData]
    [InlineData(3, 3)]
    public void CheckShape_WithoutAListOfDistinctCells_Rejects(params int[] cells)
    {
        var command = new RemoveStorageCommand(new SiteId(1), [.. cells.Select(cell => new CellIndex(cell))]);

        Assert.NotNull(RemoveStorageCommand.CheckShape(command));
    }

    private SiteId Storage(long stone)
    {
        var storage = Sites.Create(SiteKind.Storage);
        Sites.Deposit(storage, Lot.Create(_catalogue, "stone", stone));
        _audit.Entered(Stone, stone);
        return storage;
    }

    private long AmountInPile(CellIndex cell) => Sites.AmountAt(Sites.PileAt(cell)!.Value, Stone);

    private long SetAsideInPile(CellIndex cell) => Sites.HoldAt(Sites.PileAt(cell)!.Value, Stone).Total;

    private CommandOutcome Remove(SiteId storage, params CellIndex[] cells)
    {
        var ticket = _queue.SinkForSystem(Owner).Emit(new RemoveStorageCommand(storage, [.. cells]));
        _queue.ApplyPending(1);
        Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));
        return outcome;
    }

    private void AssertRejected(ReasonCode reason, SiteId storage, params CellIndex[] cells)
    {
        var before = Bytes();

        var outcome = Remove(storage, cells);

        Assert.False(outcome.Applied);
        Assert.Equal(reason, outcome.Reason);
        Assert.Equal(before, Bytes());
    }

    private byte[] Bytes()
    {
        var writer = new CanonicalWriter();
        _state.WriteState(writer);
        return writer.WrittenBytes.ToArray();
    }
}
