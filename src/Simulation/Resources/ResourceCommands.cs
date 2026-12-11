using System;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;

namespace TheGrass.Simulation.Resources;

/// <summary>A form in which an amount goes back to the world (rule 6). Its text id is all it has.</summary>
public sealed record ReturnForm : IContentRecord
{
    public void WriteCanonical(ContentHashWriter writer)
    {
    }
}

/// <summary><c>resources.enter</c>: a lot enters the game at a site, under a type of entry.</summary>
public readonly record struct EnterResourceCommand(StockFlowId Flow, SiteId Site, Lot Lot) : ICommand<ResourceState>
{
    public static CommandDeclaration Declaration => throw new NotImplementedException();
}

/// <summary><c>resources.leave</c>: an amount of a lot of a site leaves the game, under a type of exit.</summary>
public readonly record struct LeaveResourceCommand(
    StockFlowId Flow, SiteId Site, LotVariant Variant, long Quantity, int? ReturnForm)
    : ICommand<ResourceState>;

/// <summary>Why an entry or an exit is rejected.</summary>
public static class ResourceFlowRejections
{
    public static ReasonCode WrongDirection => throw new NotImplementedException();

    public static ReasonCode WrongReturnForm => throw new NotImplementedException();

    public static ReasonCode GameAlreadyStarted => throw new NotImplementedException();

    public static ReasonCode NoSuchSite => throw new NotImplementedException();

    public static ReasonCode NotOwner => throw new NotImplementedException();

    public static ReasonCode DoesNotFit => throw new NotImplementedException();
}

/// <summary>The registration of the commands of entries and exits.</summary>
public static class ResourceCommands
{
    public static void Register(CommandTypeRegistry types) => throw new NotImplementedException();

    public static void Handle(
        CommandQueue queue, ResourceSites sites, ResourceOwnership ownership, IContentTable<ReturnForm> returnForms) =>
        throw new NotImplementedException();
}
