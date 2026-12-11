using System;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.Resources;

public readonly record struct ReserveCommand(
    SiteId Site, LotVariant Variant, long Quantity, ReservationMode Mode, CommitGroupId Group)
    : ICommand<ResourceState>;

public readonly record struct CancelReservationCommand(
    SiteId Site, LotVariant Variant, long Quantity, CommitGroupId Group)
    : ICommand<ResourceState>;

public readonly record struct ReleaseCommitmentCommand(
    SiteId Site, LotVariant Variant, long Quantity, CommitGroupId Group)
    : ICommand<ResourceState>;

public readonly record struct SetStorageAvailabilityCommand(SiteId Site, bool IsAvailable) : ICommand<ResourceState>;

public static class ReservationRejections
{
    public static ReasonCode NotAStorage => new(1);

    public static ReasonCode StorageUnavailable => new(2);

    public static ReasonCode NotThatMuch => new(3);
}

public static class ReservationCommands
{
    public static void Register(CommandTypeRegistry types) => throw new NotImplementedException();

    public static void Handle(CommandQueue queue, ResourceSites sites) => throw new NotImplementedException();
}
