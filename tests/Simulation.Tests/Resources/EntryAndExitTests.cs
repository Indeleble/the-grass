using System;
using System.Linq;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Tests.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Resources;

/// <summary>Entries and exits by command, with a type and an owner (rules 6 and 13; recursos-y-materiales 006).</summary>
public class EntryAndExitTests
{
    private const string Miner = "mining";
    private const string Needs = "needs";
    private const string Scenario = "scenario";
    private const int Atmosphere = 0;

    private static readonly StockFlowId Excavated = new("mining.excavated");
    private static readonly StockFlowId Burnt = new("needs.burnt");
    private static readonly StockFlowId Vented = new("needs.vented");
    private static readonly StockFlowId Initial = new("scenario.initial");

    private static readonly string[] BaseForms = ["atmosphere", "terrain"];

    private readonly ContentTable<ResourceDefinition> _catalogue = ResourceFixtures.Catalogue();
    private readonly ResourceState _state;
    private readonly CommandQueue _queue;
    private readonly SiteId _storage;
    private readonly StockFlowOwners _owners;

    public EntryAndExitTests()
    {
        _state = new ResourceState(_catalogue);
        _storage = _state.Sites.Create(SiteKind.Storage);

        var types = new CommandTypeRegistry();
        var emitters = new EmitterTable([Miner, Needs, Scenario], ["mod_a"]);

        _owners = new StockFlowOwners(emitters, _catalogue.IdOf);
        var ownership = new ResourceOwnership(_owners);
        ownership.Declare(Excavated, ResourceChangeKind.Extraction, Miner);
        ownership.Declare(Burnt, ResourceChangeKind.Consumption, Needs, "wood");
        ownership.Declare(Vented, ResourceChangeKind.Return, Needs);
        ownership.Declare(Initial, ResourceChangeKind.Initial, Scenario);
        _owners.Close();

        var forms = new ContentTable<ReturnForm>(
            BaseForms.Select(id => new ContentEntry<ReturnForm>(id, new ReturnForm(), "base")));
        ResourceCommands.Register(types, new LotVariantCodec(_catalogue), new StockFlowCodec(_owners), forms);
        _queue = new CommandQueue(types, emitters);
        ResourceCommands.Handle(_queue, _state, ownership, forms);
    }

    [Fact]
    public void Apply_EntryOfItsOwner_AddsTheLotToTheSite()
    {
        var outcome = Apply(Enter(Miner, Excavated, Stone("5")));

        Assert.True(outcome.Applied);
        Assert.Equal(Metres("5"), Stored("stone"));
    }

    // CA-11 (i), (ii) and (iii).
    [Theory]
    [InlineData(null, Miner, 4)]
    [InlineData("mining.excavated", Needs, 6)]
    public void Apply_EntryWithoutTypeOfAnUnknownTypeOrByAnotherSystem_ChangesNothing(
        string? flow, string system, int reason)
    {
        var outcome = Apply(Enter(system, Flow(flow), Stone("5")));

        AssertRejected(new ReasonCode(reason), outcome);
        Assert.Equal(0, Stored("stone"));
        var rejection = Assert.Single(_queue.Rejections.Entries());
        Assert.Equal(("resources.enter", 1), (rejection.CommandTextId, rejection.Count));
    }

    [Fact]
    public void Apply_ExitUsedAsAnEntry_IsRejected()
    {
        AssertRejected(ResourceFlowRejections.WrongDirection, Apply(Enter(Needs, Vented, Stone("5"))));
        Assert.Equal(0, Stored("stone"));
    }

    // CA-11: exits too, and a type declared for one resource says nothing of the others.
    [Theory]
    [InlineData(null, Needs, "wood", 4)]
    [InlineData("needs.burnt", Miner, "wood", 6)]
    [InlineData("needs.burnt", Needs, "stone", 5)]
    [InlineData("mining.excavated", Miner, "wood", 7)]
    public void Apply_ExitWithoutTypeOrOwner_ChangesNothing(string? flow, string system, string id, int reason)
    {
        Seed(id, "1");

        AssertRejected(new ReasonCode(reason), Apply(Leave(system, Flow(flow), id, "1")));
        Assert.Equal(Metres("1"), Stored(id));
    }

    // CA-11: only a return takes a form.
    [Theory]
    [InlineData(null, false)]
    [InlineData(Atmosphere, true)]
    public void Apply_Return_NeedsAFormOfTheList(int? form, bool accepted)
    {
        Seed("stone", "1");

        var outcome = Apply(Leave(Needs, Vented, "stone", "1", form));

        Assert.Equal(accepted, outcome.Applied);
        Assert.Equal(accepted ? ReasonCode.None : ResourceFlowRejections.WrongReturnForm, outcome.Reason);
        Assert.Equal(accepted ? 0 : Metres("1"), Stored("stone"));
    }

    [Fact]
    public void Apply_ConsumptionNamingAReturnForm_IsRejected()
    {
        Seed("wood", "1");

        AssertRejected(ResourceFlowRejections.WrongReturnForm, Apply(Leave(Needs, Burnt, "wood", "1", Atmosphere)));
    }

    // CA-11 and CA-MON021-5: a type nobody declared, or a form outside the list, is refused when sent.
    [Fact]
    public void Emit_AnUnknownFlowOrReturnForm_Throws()
    {
        Seed("stone", "1");

        Assert.Throws<ArgumentException>(() => Enter(Miner, Flow("mining.dreamt"), Stone("5")));
        Assert.Throws<ArgumentException>(() => Leave(Needs, Vented, "stone", "1", 2));
        Assert.Throws<ArgumentException>(() => Leave(Needs, Vented, "stone", "1", -1));
        Assert.Equal(Metres("1"), Stored("stone"));
    }

    // CA-06b
    [Theory]
    [InlineData("0.3", true)]
    [InlineData("0.300001", false)]
    [InlineData("0.5", false)]
    public void Apply_ExitOfMoreThanThereIs_IsRejectedWhole(string amount, bool accepted)
    {
        Seed("wood", "0.3");

        var outcome = Apply(Leave(Needs, Burnt, "wood", amount));

        Assert.Equal(accepted, outcome.Applied);
        Assert.Equal(accepted ? ReasonCode.None : ReservationRejections.NotThatMuch, outcome.Reason);
        Assert.Equal(accepted ? 0 : Metres("0.3"), Stored("wood"));
    }

    // What is set aside for someone leaves with them, not by a plain exit.
    [Fact]
    public void Apply_ExitOfAReservedAmount_IsRejected()
    {
        Seed("wood", "1");
        Assert.True(_state.Sites.TryReserve(_storage, Variant("wood"), 1));

        AssertRejected(ReservationRejections.NotThatMuch, Apply(Leave(Needs, Burnt, "wood", "1")));
        Assert.Equal(Metres("1"), Stored("wood"));
    }

    [Fact]
    public void Apply_EntryThatDoesNotFitInTheLot_IsRejected()
    {
        Apply(Enter(Miner, Excavated, Lot.Create(_catalogue, "stone", long.MaxValue)));

        var outcome = Apply(Enter(Miner, Excavated, Lot.Create(_catalogue, "stone", 1)), step: 2);

        AssertRejected(ResourceFlowRejections.DoesNotFit, outcome);
        Assert.Equal(long.MaxValue, Stored("stone"));
    }

    [Fact]
    public void Apply_ToASiteThatDoesNotExist_IsRejected()
    {
        var ticket = _queue.SinkForSystem(Miner).Emit(
            ResourceCommands.Entry(Key(Excavated), new SiteId(99), Stone("1")));

        AssertRejected(ResourceFlowRejections.NoSuchSite, Apply(ticket));
    }

    // CA-C019-3: what travels in the command is the whole lot.
    [Fact]
    public void Apply_EntryOfALotWithContinuousAttributes_KeepsItsAmountAndSums()
    {
        var lot = Lot.Create(_catalogue, "grain", 7, continuous: [("quality", 3_333)]);

        Assert.True(Apply(Enter(Miner, Excavated, lot)).Applied);

        var stored = Assert.Single(_state.Sites.LotsOf(_storage));
        Assert.Equal((7L, (Int128)23_331), (stored.Quantity, stored.SumOf("quality")));
        Assert.Equal(lot.Variant, stored.Variant);
    }

    // A command carries the lot in parts, so sums that do not match its attributes are rejected, not applied.
    [Theory]
    [InlineData(0)] // a sum short
    [InlineData(2)] // a sum too many
    public void Apply_EntryOfALotThatCannotBe_IsRejected(int sums)
    {
        var variant = Lot.Create(
            _catalogue, "earth", 1, [("substrate", "clay"), ("soil", "with")], [("ph", 7_000)]).Variant;

        var ticket = _queue.SinkForSystem(Miner).Emit(new EnterResourceCommand(
            Key(Excavated), _storage, variant, 1, [.. Enumerable.Repeat((Int128)7_000, sums)]));

        AssertRejected(ResourceFlowRejections.MalformedLot, Apply(ticket));
        Assert.Empty(_state.Sites.LotsOf(_storage));
    }

    // CA-05: an amount of a command is a whole number of minimum units, and half a piece is none.
    [Fact]
    public void Amount_TwoAndAHalfPieces_CannotBeSentInACommand()
    {
        Assert.Throws<ArgumentException>(() => ResourceUnit.Piece.ToMinimumUnits(new Ratio(5, 2)));
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    public void Emit_ExitOfNothingOrLess_ThrowsAndQueuesNothing(long quantity)
    {
        var command = new LeaveResourceCommand(Key(Burnt), _storage, Variant("wood"), quantity, null);

        Assert.Throws<ArgumentException>(() => _queue.SinkForSystem(Needs).Emit(command));
    }

    // CA-11b
    [Theory]
    [InlineData(0L, true)]
    [InlineData(1L, false)]
    public void Apply_InitialEntry_OnlyEntersBeforeTheFirstStepOfTheGame(long step, bool accepted)
    {
        var outcome = Apply(Enter(Scenario, Initial, Stone("10")), step);

        Assert.Equal(accepted, outcome.Applied);
        Assert.Equal(accepted ? ReasonCode.None : ResourceFlowRejections.GameAlreadyStarted, outcome.Reason);
        Assert.Equal(accepted ? Metres("10") : 0, Stored("stone"));
    }

    // CA-11d: neither the player nor a mod owns a change.
    [Fact]
    public void Submit_EntryByThePlayer_IsRefused()
    {
        var command = ResourceCommands.Entry(Key(Excavated), _storage, Stone("1"));

        Assert.Throws<ArgumentException>(() => { _queue.PlayerInbox.Submit(command); });
    }

    [Fact]
    public void Apply_EntryByAMod_IsRejected()
    {
        var ticket = _queue.SinkForMod("mod_a")
            .Emit(ResourceCommands.Entry(Key(Excavated), _storage, Stone("1")));

        AssertRejected(ResourceFlowRejections.NotOwner, Apply(ticket));
        Assert.Equal(0, Stored("stone"));
    }

    // The queue orders by emitter, not by who sent first: the exit of "needs" finds the entry of "mining" done.
    [Fact]
    public void Apply_CommandsOfOneStep_FollowTheOrderOfTheQueue()
    {
        var leave = Leave(Needs, Burnt, "wood", "1");
        var enter = Enter(Miner, Excavated, Lot.Create(_catalogue, "wood", Metres("1")));

        _queue.ApplyPending(1);

        Assert.True(OutcomeOf(enter).Applied);
        Assert.True(OutcomeOf(leave).Applied);
        Assert.Equal(0, Stored("wood"));
    }

    [Fact]
    public void Declare_OneFlowWithTwoKinds_Fails()
    {
        var ownership = new ResourceOwnership(new StockFlowOwners(new EmitterTable([Miner], []), _catalogue.IdOf));
        ownership.Declare(Excavated, ResourceChangeKind.Extraction, Miner, "stone");

        Assert.Throws<InvalidOperationException>(
            () => ownership.Declare(Excavated, ResourceChangeKind.Consumption, Miner, "wood"));
    }

    [Fact]
    public void BaseData_ReturnForms_AreTheTwoOfTheMvp()
    {
        var forms = Assert.IsAssignableFrom<IContentTable<ReturnForm>>(
            DataFolderTests.LoadBaseGame().Tables[ResourceCatalogBinding.ReturnFormsName]);

        Assert.Equal(BaseForms, Enumerable.Range(0, forms.Count).Select(forms.TextIdOf));
    }

    private static StockFlowId Flow(string? textId) => textId is null ? default : new StockFlowId(textId);

    // A type nobody declared has no number of its own: any number past the declared ones stands for it.
    private StockFlowKey Key(StockFlowId flow)
    {
        var declared = new[] { Excavated, Burnt, Vented, Initial };
        return flow == default || declared.Contains(flow) ? _owners.KeyOf(flow) : new StockFlowKey(99);
    }

    private static long Metres(string amount) => ResourceFixtures.CubicMetres(amount);

    private static void AssertRejected(ReasonCode reason, CommandOutcome outcome) =>
        Assert.Equal((false, reason), (outcome.Applied, outcome.Reason));

    private long Stored(string id) => _state.Stock.Total(StockFilter.Create(_catalogue, id));

    private Lot Stone(string amount) => Lot.Create(_catalogue, "stone", Metres(amount));

    private void Seed(string id, string amount) =>
        _state.Sites.Deposit(_storage, Lot.Create(_catalogue, id, Metres(amount)));

    private LotVariant Variant(string id) => Lot.Create(_catalogue, id, 1).Variant;

    private CommandTicket Enter(string system, StockFlowId flow, Lot lot) =>
        _queue.SinkForSystem(system).Emit(ResourceCommands.Entry(Key(flow), _storage, lot));

    private CommandTicket Leave(string system, StockFlowId flow, string id, string amount, int? form = null) =>
        _queue.SinkForSystem(system).Emit(
            new LeaveResourceCommand(Key(flow), _storage, Variant(id), Metres(amount), form));

    private CommandOutcome Apply(CommandTicket ticket, long step = 1)
    {
        _queue.ApplyPending(step);
        return OutcomeOf(ticket);
    }

    private CommandOutcome OutcomeOf(CommandTicket ticket)
    {
        Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));
        return outcome;
    }
}
