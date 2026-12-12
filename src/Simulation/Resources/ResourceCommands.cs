using System;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Resources;

/// <summary>A form in which an amount goes back to the world (rule 6). Its text id is all it has.</summary>
public sealed record ReturnForm : IContentRecord
{
    public void WriteCanonical(ContentHashWriter writer)
    {
    }
}

/// <summary>
/// <c>resources.enter</c>: a lot enters the game at a site, under a type of entry. The lot travels as its variant,
/// its amount and the sums of its continuous attributes; <see cref="ResourceCommands.Entry"/> takes them from one.
/// </summary>
public readonly record struct EnterResourceCommand(
    StockFlowKey Flow, SiteId Site, LotVariant Variant, long Quantity, ImmutableArray<Int128> Sums)
    : ICommand<ResourceState>
{
    public static CommandDeclaration Declaration { get; } = ReservationCommands.Declare("resources.enter");

    public static string? CheckShape(in EnterResourceCommand command) =>
        ReservationCommands.CheckAmount(command.Variant, command.Quantity, default);
}

/// <summary>
/// <c>resources.enter_loose</c>: a lot enters the game as a loose pile in a cell, which its emitter gives as free
/// (rule 9). If the cell already has a pile, the lot joins it.
/// </summary>
public readonly record struct EnterLooseResourceCommand(
    StockFlowKey Flow, CellIndex Cell, LotVariant Variant, long Quantity, ImmutableArray<Int128> Sums)
    : ICommand<ResourceState>
{
    public static CommandDeclaration Declaration { get; } = ReservationCommands.Declare("resources.enter_loose");

    public static string? CheckShape(in EnterLooseResourceCommand command) =>
        ReservationCommands.CheckAmount(command.Variant, command.Quantity, default);
}

/// <summary>
/// <c>resources.leave</c>: an amount of a variant of a site leaves the game, under a type of exit. Only a return to
/// the world names a form, the load integer of it. What is reserved leaves only when the command says it takes it
/// from a reservation, of a group or of none; what is committed never leaves this way.
/// </summary>
public readonly record struct LeaveResourceCommand(
    StockFlowKey Flow,
    SiteId Site,
    LotVariant Variant,
    long Quantity,
    int? ReturnForm,
    CommitGroupId? Reservation = null)
    : ICommand<ResourceState>
{
    public static CommandDeclaration Declaration { get; } = ReservationCommands.Declare("resources.leave");

    public static string? CheckShape(in LeaveResourceCommand command) =>
        ReservationCommands.CheckAmount(command.Variant, command.Quantity, default);
}

/// <summary>
/// Why an entry or an exit is rejected. An exit of more than there is says
/// <see cref="ReservationRejections.NotThatMuch"/>; these ids follow those of the reservations.
/// </summary>
public static class ResourceFlowRejections
{
    public static ReasonCode MissingType => new(4);

    public static ReasonCode UnknownType => new(5);

    public static ReasonCode NotOwner => new(6);

    public static ReasonCode WrongDirection => new(7);

    public static ReasonCode WrongReturnForm => new(8);

    public static ReasonCode GameAlreadyStarted => new(9);

    public static ReasonCode NoSuchSite => new(10);

    public static ReasonCode DoesNotFit => new(11);

    public static ReasonCode MalformedLot => new(12);
}

/// <summary>The registration of the commands of entries and exits.</summary>
public static class ResourceCommands
{
    public static void Register(
        CommandTypeRegistry types,
        LotVariantCodec variants,
        StockFlowCodec flows,
        IContentTable<ReturnForm> returnForms)
    {
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(variants);
        ArgumentNullException.ThrowIfNull(flows);
        ArgumentNullException.ThrowIfNull(returnForms);
        types.Register<EnterResourceCommand, ResourceState>(
            EnterResourceCommand.Declaration,
            (in EnterResourceCommand command) =>
                EnterResourceCommand.CheckShape(in command)
                ?? ReservationCommands.CheckVariant(variants, command.Variant)
                ?? CheckFlow(flows, command.Flow));
        types.Register<LeaveResourceCommand, ResourceState>(
            LeaveResourceCommand.Declaration,
            (in LeaveResourceCommand command) =>
                LeaveResourceCommand.CheckShape(in command)
                ?? ReservationCommands.CheckVariant(variants, command.Variant)
                ?? CheckFlow(flows, command.Flow)
                ?? CheckReturnForm(returnForms, command.ReturnForm));
        types.Register<EnterLooseResourceCommand, ResourceState>(
            EnterLooseResourceCommand.Declaration,
            (in EnterLooseResourceCommand command) =>
                EnterLooseResourceCommand.CheckShape(in command)
                ?? ReservationCommands.CheckVariant(variants, command.Variant)
                ?? CheckFlow(flows, command.Flow));
    }

    internal static string? CheckFlow(StockFlowCodec flows, StockFlowKey flow) =>
        flows.FlawOf(flow) is { } flaw ? ReservationCommands.NamesNothing(flaw) : null;

    // No form is a matter of the kind of the exit, which its owner judges when it applies.
    private static string? CheckReturnForm(IContentTable<ReturnForm> returnForms, int? form) =>
        form is { } id && !returnForms.Contains(id)
            ? ReservationCommands.NamesNothing($"the return form {id}")
            : null;

    /// <summary>The command that brings that lot in as a loose pile.</summary>
    public static EnterLooseResourceCommand LooseEntry(StockFlowKey flow, CellIndex cell, Lot lot)
    {
        ArgumentNullException.ThrowIfNull(lot);
        return new EnterLooseResourceCommand(flow, cell, lot.Variant, lot.Quantity, lot.Sums);
    }

    /// <summary>The command that brings that lot in.</summary>
    public static EnterResourceCommand Entry(StockFlowKey flow, SiteId site, Lot lot)
    {
        ArgumentNullException.ThrowIfNull(lot);
        return new EnterResourceCommand(flow, site, lot.Variant, lot.Quantity, lot.Sums);
    }

    public static void Handle(
        CommandQueue queue, ResourceState state, ResourceOwnership ownership, IContentTable<ReturnForm> returnForms)
    {
        ArgumentNullException.ThrowIfNull(queue);
        ArgumentNullException.ThrowIfNull(state);
        queue.RegisterHandler(new EnterHandler(state, ownership));
        queue.RegisterHandler(new LeaveHandler(state.Sites, ownership, returnForms));
        queue.RegisterHandler(new EnterLooseHandler(state, ownership));
    }

    private static CommandResult Result(ReasonCode reason) => new(reason == ReasonCode.None, reason);

    // Whether the emitter may bring this in now, whatever the place it names.
    internal static ReasonCode AuthoriseEntry(
        ResourceOwnership ownership, StockFlowKey flow, int resourceId, CommandKey key)
    {
        var reason = ownership.Authorise(flow, resourceId, key, isEntry: true);
        if (reason != ReasonCode.None)
        {
            return reason;
        }

        // What a game starts with comes in with its first step, never later (rule 6c).
        return ownership.KindOf(flow) == ResourceChangeKind.Initial && key.Step > 0
            ? ResourceFlowRejections.GameAlreadyStarted
            : ReasonCode.None;
    }

    private static bool Fits(ResourceSites sites, SiteId site, LotVariant variant, long quantity)
    {
        var there = sites.LotsOf(site).FirstOrDefault(lot => lot.Variant == variant)?.Quantity ?? 0;
        return there <= long.MaxValue - quantity;
    }

    private sealed class EnterHandler(ResourceState state, ResourceOwnership ownership)
        : ICommandHandler<EnterResourceCommand>
    {
        private ResourceSites Sites => state.Sites;

        public CommandResult Validate(in EnterResourceCommand command, in CommandContext context)
        {
            var reason = AuthoriseEntry(ownership, command.Flow, command.Variant.ResourceId, context.Key);
            if (reason != ReasonCode.None)
            {
                return Result(reason);
            }

            if (!Sites.Exists(command.Site))
            {
                return Result(ResourceFlowRejections.NoSuchSite);
            }

            if (state.LotOf(command.Variant, command.Quantity, command.Sums) is null)
            {
                return Result(ResourceFlowRejections.MalformedLot);
            }

            return Result(
                Fits(Sites, command.Site, command.Variant, command.Quantity)
                    ? ReasonCode.None
                    : ResourceFlowRejections.DoesNotFit);
        }

        public long Apply(in EnterResourceCommand command, in CommandContext context)
        {
            // Validate has just built the same lot.
            Sites.Deposit(command.Site, state.LotOf(command.Variant, command.Quantity, command.Sums)!);
            Sites.Audit.Entered(command.Variant, command.Quantity);
            return command.Quantity;
        }
    }

    private sealed class EnterLooseHandler(ResourceState state, ResourceOwnership ownership)
        : ICommandHandler<EnterLooseResourceCommand>
    {
        private ResourceSites Sites => state.Sites;

        public CommandResult Validate(in EnterLooseResourceCommand command, in CommandContext context)
        {
            var reason = AuthoriseEntry(ownership, command.Flow, command.Variant.ResourceId, context.Key);
            if (reason != ReasonCode.None)
            {
                return Result(reason);
            }

            if (state.LotOf(command.Variant, command.Quantity, command.Sums) is null)
            {
                return Result(ResourceFlowRejections.MalformedLot);
            }

            return Result(
                Sites.PileAt(command.Cell) is { } pile && !Fits(Sites, pile, command.Variant, command.Quantity)
                    ? ResourceFlowRejections.DoesNotFit
                    : ReasonCode.None);
        }

        public long Apply(in EnterLooseResourceCommand command, in CommandContext context)
        {
            Sites.DropOnPile(command.Cell, state.LotOf(command.Variant, command.Quantity, command.Sums)!);
            Sites.Audit.Entered(command.Variant, command.Quantity);
            return command.Quantity;
        }
    }

    private sealed class LeaveHandler(
        ResourceSites sites, ResourceOwnership ownership, IContentTable<ReturnForm> returnForms)
        : ICommandHandler<LeaveResourceCommand>
    {
        public CommandResult Validate(in LeaveResourceCommand command, in CommandContext context)
        {
            var reason = ownership.Authorise(command.Flow, command.Variant.ResourceId, context.Key, isEntry: false);
            if (reason != ReasonCode.None)
            {
                return Result(reason);
            }

            if (!HasTheFormOfItsKind(command))
            {
                return Result(ResourceFlowRejections.WrongReturnForm);
            }

            if (!sites.Exists(command.Site))
            {
                return Result(ResourceFlowRejections.NoSuchSite);
            }

            return Result(IsThere(command) ? ReasonCode.None : ReservationRejections.NotThatMuch);
        }

        public long Apply(in LeaveResourceCommand command, in CommandContext context)
        {
            if (command.Reservation is { } group)
            {
                sites.Unset(
                    command.Site,
                    sites.ReservationPart(command.Site, command.Variant, command.Quantity, group));
            }

            sites.TryWithdraw(command.Site, command.Variant, command.Quantity, out _);
            sites.Audit.Left(command.Variant, command.Quantity);
            return command.Quantity;
        }

        private bool IsThere(in LeaveResourceCommand command) =>
            command.Reservation is { } group
                ? sites.KeepsSetAside(command.Site)
                    && sites.CanUnreserve(command.Site, command.Variant, command.Quantity, group)
                : sites.FreeAt(command.Site, command.Variant) >= command.Quantity;

        private bool HasTheFormOfItsKind(in LeaveResourceCommand command) =>
            ownership.KindOf(command.Flow) == ResourceChangeKind.Return
                ? command.ReturnForm is { } form && returnForms.Contains(form)
                : command.ReturnForm is null;
    }
}
