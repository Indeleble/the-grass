using System;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using Game = TheGrass.Simulation.Tests.Resources.ResourceCommandCodecsTests.Game;

namespace TheGrass.Simulation.Tests.Resources;

/// <summary>
/// The shape check of the resource commands looks at the content, so that what names nothing fails where it is sent
/// (montaje 021; ADR-0029 D3, ADR-0003 D2).
/// </summary>
public class ResourceCommandShapeTests
{
    private const string Excavated = "mining.excavated";
    private const string Vented = "needs.vented";

    private readonly Game _game = new();

    public static TheoryData<string> VariantFlaws =>
    [
        "unknown resource",
        "negative resource",
        "one discrete too many",
        "one discrete too few",
        "discrete past its list",
        "negative discrete",
        "continuous unset",
        "continuous out of order",
        "continuous repeated",
        "continuous past the attributes",
        "negative continuous",
        "discrete as continuous",
    ];

    // CA-MON021-1: the nine commands that carry a variant.
    [Theory]
    [MemberData(nameof(VariantFlaws))]
    public void Emit_AVariantThatNamesNothing_ThrowsWithTheCommandIdAndQueuesNothing(string flaw)
    {
        var variant = Spoilt(_game.Earth().Variant, flaw);

        foreach (var (textId, command) in WithVariant(variant))
        {
            AssertRefused(textId, command);
        }
    }

    // CA-MON021-1: the control of the test above.
    [Fact]
    public void Emit_AVariantOfTheContent_IsQueued()
    {
        var sink = _game.Queue.SinkForSystem(Game.System);

        foreach (var (_, command) in WithVariant(_game.Earth().Variant))
        {
            command(sink);
        }

        Assert.NotEqual(new Game().Exported(), _game.Exported());
    }

    // The diagnostic does not blame a resource that is in the content.
    [Theory]
    [InlineData("continuous unset")]
    [InlineData("discrete past its list")]
    public void Emit_ABadVariantOfAKnownResource_NamesTheResource(string flaw)
    {
        var reserve = new ReserveCommand(
            new SiteId(3), Spoilt(_game.Earth().Variant, flaw), 1, ReservationMode.Partial, default);

        var error = Assert.Throws<ArgumentException>(
            () => _game.Queue.SinkForSystem(Game.System).Emit(reserve));

        Assert.Contains("a variant of 'earth'", error.Message, StringComparison.Ordinal);
    }

    // CA-MON021-2
    [Theory]
    [InlineData(99)]
    [InlineData(-1)]
    [InlineData(int.MaxValue)]
    public void Emit_AStockFlowKeyThatNamesNoFlow_ThrowsAndQueuesNothing(int number)
    {
        foreach (var (textId, command) in WithFlow(new StockFlowKey(number)))
        {
            AssertRefused(textId, command);
        }
    }

    // CA-MON021-2: "no type" is a matter of the owner, which rejects it when it applies.
    [Fact]
    public void Emit_NoStockFlow_PassesTheShape()
    {
        var sink = _game.Queue.SinkForSystem(Game.System);

        foreach (var (_, command) in WithFlow(default))
        {
            command(sink);
        }
    }

    // CA-MON021-3
    [Theory]
    [InlineData(2)]
    [InlineData(-1)]
    [InlineData(int.MaxValue)]
    public void Emit_AReturnFormOutsideItsTable_ThrowsAndQueuesNothing(int form) =>
        AssertRefused("resources.leave", Leave(_game.Flow(Vented), _game.Earth().Variant, form));

    // CA-MON021-3
    [Fact]
    public void Emit_AnExitWithoutReturnForm_PassesTheShape() =>
        Leave(_game.Flow(Excavated), _game.Earth().Variant, null)(_game.Queue.SinkForSystem(Game.System));

    // CA-MON021-4
    [Fact]
    public void QueueState_AfterRefusedCommandsOfAMod_HashesAndSavesAsWithoutThem()
    {
        var clean = new Game();
        clean.EmitOneOfEach();
        _game.EmitOneOfEach();
        var spoilt = Spoilt(_game.Earth().Variant, "unknown resource");
        var refused = WithVariant(spoilt)
            .Concat(WithFlow(new StockFlowKey(99)))
            .Append(("resources.leave", Leave(_game.Flow(Vented), _game.Earth().Variant, 99)));

        using (var call = ModCommandScope.Open(_game.Queue, _game.Types, Game.Mod))
        {
            var sink = _game.Queue.SinkForMod(Game.Mod);
            foreach (var (_, command) in refused)
            {
                Assert.Throws<ArgumentException>(() => command(sink));
            }

            call.Commit();
        }

        Assert.Equal(clean.Hash(), _game.Hash());
        Assert.Equal(clean.Exported(), _game.Exported());
    }

    private static LotVariant Spoilt(LotVariant earth, string flaw)
    {
        // Earth, by ordinal id: organic_pct (0), ph (1), soil (2), substrate (3).
        return flaw switch
        {
            "unknown resource" => earth with { ResourceId = 99 },
            "negative resource" => earth with { ResourceId = -1 },
            "one discrete too many" => earth with { Discrete = [0, 0, 0] },
            "one discrete too few" => earth with { Discrete = [0] },
            "discrete past its list" => earth with { Discrete = [0, 2] },
            "negative discrete" => earth with { Discrete = [-1, 0] },
            "continuous unset" => earth with { Continuous = default },
            "continuous out of order" => earth with { Continuous = [1, 0] },
            "continuous repeated" => earth with { Continuous = [1, 1] },
            "continuous past the attributes" => earth with { Continuous = [4] },
            "negative continuous" => earth with { Continuous = [-1] },
            "discrete as continuous" => earth with { Continuous = [2] },
            _ => throw new ArgumentOutOfRangeException(nameof(flaw), flaw, "Not a flaw of these tests."),
        };
    }

    private static Action<ICommandSink> Sending<TCommand>(TCommand command)
        where TCommand : struct => sink => sink.Emit(command);

    private static Action<ICommandSink> Leave(StockFlowKey flow, LotVariant variant, int? form) =>
        Sending(new LeaveResourceCommand(flow, new SiteId(12), variant, 30, form));

    private (string TextId, Action<ICommandSink> Command)[] WithVariant(LotVariant variant)
    {
        var flow = _game.Flow(Excavated);
        var site = new SiteId(3);
        var group = new CommitGroupId(2);
        return
        [
            ("resources.enter", Sending(new EnterResourceCommand(flow, site, variant, 1, []))),
            ("resources.enter_loose", Sending(new EnterLooseResourceCommand(flow, new CellIndex(3), variant, 1, []))),
            ("resources.leave", Leave(flow, variant, null)),
            ("resources.reserve", Sending(new ReserveCommand(site, variant, 1, ReservationMode.Partial, group))),
            ("resources.cancel_reservation", Sending(new CancelReservationCommand(site, variant, 1, group))),
            ("resources.release_commitment", Sending(new ReleaseCommitmentCommand(site, variant, 1, group))),
            ("resources.pick_up", Sending(new PickUpResourceCommand(
                site, variant, 1, TransferSource.Free, default, false))),
            ("resources.deliver", Sending(new DeliverResourceCommand(
                site, variant, 1, TransferDestination.ToNewWork()))),
            ("resources.enter_transit", Sending(new EnterTransitResourceCommand(
                flow, variant, 1, ImmutableArray<Int128>.Empty, group))),
        ];
    }

    private (string TextId, Action<ICommandSink> Command)[] WithFlow(StockFlowKey flow)
    {
        var variant = _game.Stone().Variant;
        return
        [
            ("resources.enter", Sending(new EnterResourceCommand(flow, new SiteId(3), variant, 1, []))),
            ("resources.enter_loose", Sending(new EnterLooseResourceCommand(flow, new CellIndex(3), variant, 1, []))),
            ("resources.leave", Leave(flow, variant, null)),
            ("resources.enter_transit", Sending(new EnterTransitResourceCommand(flow, variant, 1, [], default))),
        ];
    }

    private void AssertRefused(string textId, Action<ICommandSink> command)
    {
        var before = _game.Exported();

        var error = Assert.Throws<ArgumentException>(() => command(_game.Queue.SinkForSystem(Game.System)));

        Assert.Contains($"'{textId}'", error.Message, StringComparison.Ordinal);
        Assert.Equal(before, _game.Exported());
    }
}
