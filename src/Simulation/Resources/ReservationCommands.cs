using System;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.Resources;

/// <summary>
/// <c>resources.reserve</c>: reserves from the lot of one variant in one storage, both chosen by the consumer. A group
/// of 0 is no group. The result value is the amount granted, which may be 0.
/// </summary>
public readonly record struct ReserveCommand(
    SiteId Site, LotVariant Variant, long Quantity, ReservationMode Mode, CommitGroupId Group)
    : ICommand<ResourceState>
{
    public static CommandDeclaration Declaration { get; } = ReservationCommands.Declare("resources.reserve");

    public static string? CheckShape(in ReserveCommand command)
    {
        var flaw = ReservationCommands.CheckAmount(command.Variant, command.Quantity, command.Group);
        return flaw ?? (Enum.IsDefined(command.Mode) ? null : "it says no reservation mode");
    }
}

/// <summary>
/// <c>resources.cancel_reservation</c>: gives back what was reserved to what it was before, in the same storage. With
/// a group, what came from its commitment goes back to it first. The result value is the amount given back.
/// </summary>
public readonly record struct CancelReservationCommand(
    SiteId Site, LotVariant Variant, long Quantity, CommitGroupId Group)
    : ICommand<ResourceState>
{
    public static CommandDeclaration Declaration { get; } =
        ReservationCommands.Declare("resources.cancel_reservation");

    public static string? CheckShape(in CancelReservationCommand command) =>
        ReservationCommands.CheckAmount(command.Variant, command.Quantity, command.Group);
}

/// <summary>
/// <c>resources.release_commitment</c>: makes free what a group no longer needs. The result value is the amount.
/// </summary>
public readonly record struct ReleaseCommitmentCommand(
    SiteId Site, LotVariant Variant, long Quantity, CommitGroupId Group)
    : ICommand<ResourceState>
{
    public static CommandDeclaration Declaration { get; } =
        ReservationCommands.Declare("resources.release_commitment");

    public static string? CheckShape(in ReleaseCommitmentCommand command) =>
        ReservationCommands.CheckAmount(command.Variant, command.Quantity, command.Group)
        ?? (command.Group.Value == 0 ? "it names no group" : null);
}

/// <summary>
/// <c>resources.set_storage_availability</c>: the owner of a storage says whether what it holds may be reserved.
/// Reservations already made stay.
/// </summary>
public readonly record struct SetStorageAvailabilityCommand(SiteId Site, bool IsAvailable) : ICommand<ResourceState>
{
    public static CommandDeclaration Declaration { get; } =
        ReservationCommands.Declare("resources.set_storage_availability");

    public static string? CheckShape(in SetStorageAvailabilityCommand command) => null;
}

/// <summary>Why a reservation command is rejected.</summary>
public static class ReservationRejections
{
    public static ReasonCode NotAStorage => new(1);

    public static ReasonCode StorageUnavailable => new(2);

    public static ReasonCode NotThatMuch => new(3);
}

/// <summary>The registration of the commands of reservations and commitments.</summary>
public static class ReservationCommands
{
    public static void Register(CommandTypeRegistry types, LotVariantCodec variants)
    {
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(variants);
        types.Register<ReserveCommand, ResourceState>(
            ReserveCommand.Declaration,
            (in ReserveCommand command) =>
                ReserveCommand.CheckShape(in command)
                ?? CheckVariant(variants, command.Variant));
        types.Register<CancelReservationCommand, ResourceState>(
            CancelReservationCommand.Declaration,
            (in CancelReservationCommand command) =>
                CancelReservationCommand.CheckShape(in command)
                ?? CheckVariant(variants, command.Variant));
        types.Register<ReleaseCommitmentCommand, ResourceState>(
            ReleaseCommitmentCommand.Declaration,
            (in ReleaseCommitmentCommand command) =>
                ReleaseCommitmentCommand.CheckShape(in command)
                ?? CheckVariant(variants, command.Variant));
        types.Register<SetStorageAvailabilityCommand, ResourceState>(
            SetStorageAvailabilityCommand.Declaration, SetStorageAvailabilityCommand.CheckShape);
    }

    public static void Handle(CommandQueue queue, ResourceSites sites)
    {
        queue.RegisterHandler(new ReserveHandler(sites));
        queue.RegisterHandler(new CancelReservationHandler(sites));
        queue.RegisterHandler(new ReleaseCommitmentHandler(sites));
        queue.RegisterHandler(new SetStorageAvailabilityHandler(sites));
    }

    // Only systems and mods consume resources: the player never moves them by hand (rule 13).
    internal static CommandDeclaration Declare(string textId) =>
        new(textId, Version: 1, ApplyStage.General, [CommandOrigin.System, CommandOrigin.Mod]);

    internal static string? CheckAmount(LotVariant variant, long quantity, CommitGroupId group)
    {
        // The default value names no resource: its vectors are not set.
        if (variant.Discrete.IsDefault)
        {
            return "it names no variant";
        }

        if (quantity <= 0)
        {
            return "its quantity is not above zero";
        }

        return group.Value < 0 ? "its group is negative" : null;
    }

    // Asked after the shape of the command itself, which has already refused a variant left at default.
    internal static string? CheckVariant(LotVariantCodec variants, LotVariant variant) =>
        variants.FlawOf(variant) is { } flaw ? NamesNothing(flaw) : null;

    internal static string NamesNothing(string what) => $"{what} names nothing in the content of this game";

    private static CommandResult Accept(bool isStorage, bool isEnough = true)
    {
        var reason = ReasonCode.None;
        if (!isStorage)
        {
            reason = ReservationRejections.NotAStorage;
        }
        else if (!isEnough)
        {
            reason = ReservationRejections.NotThatMuch;
        }

        return new CommandResult(reason == ReasonCode.None, reason);
    }

    private sealed class ReserveHandler(ResourceSites sites) : ICommandHandler<ReserveCommand>
    {
        public CommandResult Validate(in ReserveCommand command, in CommandContext context)
        {
            var isStorage = sites.IsStorage(command.Site);
            return isStorage && !sites.IsAvailable(command.Site)
                ? new CommandResult(false, ReservationRejections.StorageUnavailable)
                : Accept(isStorage);
        }

        public long Apply(in ReserveCommand command, in CommandContext context) =>
            sites.Reserve(command.Site, command.Variant, command.Quantity, command.Mode, command.Group);
    }

    private sealed class CancelReservationHandler(ResourceSites sites) : ICommandHandler<CancelReservationCommand>
    {
        public CommandResult Validate(in CancelReservationCommand command, in CommandContext context)
        {
            // A load carries what was set aside, so it may be given back on the way (rule 8).
            var keeps = sites.KeepsSetAside(command.Site);
            return Accept(
                keeps,
                keeps && sites.CanUnreserve(command.Site, command.Variant, command.Quantity, command.Group));
        }

        public long Apply(in CancelReservationCommand command, in CommandContext context)
        {
            sites.Unreserve(command.Site, command.Variant, command.Quantity, command.Group);
            return command.Quantity;
        }
    }

    private sealed class ReleaseCommitmentHandler(ResourceSites sites) : ICommandHandler<ReleaseCommitmentCommand>
    {
        public CommandResult Validate(in ReleaseCommitmentCommand command, in CommandContext context)
        {
            var keeps = sites.KeepsSetAside(command.Site);
            return Accept(
                keeps,
                keeps && sites.CommittedAt(command.Site, command.Variant, command.Group) >= command.Quantity);
        }

        public long Apply(in ReleaseCommitmentCommand command, in CommandContext context)
        {
            sites.ReleaseCommitment(command.Site, command.Variant, command.Group, command.Quantity);
            return command.Quantity;
        }
    }

    private sealed class SetStorageAvailabilityHandler(ResourceSites sites)
        : ICommandHandler<SetStorageAvailabilityCommand>
    {
        public CommandResult Validate(in SetStorageAvailabilityCommand command, in CommandContext context) =>
            Accept(sites.IsStorage(command.Site));

        public long Apply(in SetStorageAvailabilityCommand command, in CommandContext context)
        {
            sites.SetAvailable(command.Site, command.IsAvailable);

            // This command type declares no result value.
            return 0;
        }
    }
}
