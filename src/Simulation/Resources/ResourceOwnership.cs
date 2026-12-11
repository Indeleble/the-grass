using System;
using System.Collections.Generic;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.Resources;

/// <summary>The kinds of entry and exit of rule 6: the first four bring in, the rest take out.</summary>
public enum ResourceChangeKind : byte
{
    Extraction = 1,
    Production = 2,
    Initial = 3,
    Recovery = 4,
    Consumption = 5,
    Return = 6,
    Transformation = 7,
}

/// <summary>
/// Which system owns each type of entry or exit, and of which kind that type is. Who owns what is kept by the
/// registry of commands (ADR-0003 D10); this adds what resources needs to know of each type.
/// </summary>
public sealed class ResourceOwnership
{
    private readonly StockFlowOwners _owners;

    // Only looked up, never iterated.
    private readonly Dictionary<StockFlowId, ResourceChangeKind> _kinds = [];

    public ResourceOwnership(StockFlowOwners owners)
    {
        ArgumentNullException.ThrowIfNull(owners);
        _owners = owners;
    }

    /// <summary>
    /// Declares a system the owner of a type of change, for one resource or, without one, for all of them. Throws
    /// <see cref="InvalidOperationException"/> if the type was declared with another kind, and as the registry does.
    /// </summary>
    public void Declare(StockFlowId flow, ResourceChangeKind kind, string systemId, string? resourceTextId = null)
    {
        if (_kinds.TryGetValue(flow, out var declared) && declared != kind)
        {
            throw new InvalidOperationException(
                $"Stock flow '{flow.TextId}' cannot be {kind}: it was declared as {declared}.");
        }

        if (resourceTextId is null)
        {
            _owners.DeclareForEveryResource(flow, systemId);
        }
        else
        {
            _owners.Declare(flow, resourceTextId, systemId);
        }

        _kinds[flow] = kind;
    }

    /// <summary>The kind of a declared type.</summary>
    internal ResourceChangeKind KindOf(StockFlowKey type) => _kinds[_owners.FlowOf(type)];

    /// <returns>Why the emitter may not make this change; <see cref="ReasonCode.None"/> if it may.</returns>
    internal ReasonCode Authorise(StockFlowKey type, int resourceId, CommandKey key, bool isEntry)
    {
        if (type == default)
        {
            return ResourceFlowRejections.MissingType;
        }

        // A number nobody has gives no flow, which is not the "no type" the command names.
        var flow = _owners.FlowOf(type);
        if (flow == default)
        {
            return ResourceFlowRejections.UnknownType;
        }

        var verdict = _owners.Check(flow, resourceId, key.Origin, key.Emitter);
        return verdict switch
        {
            StockFlowVerdict.Undeclared => ResourceFlowRejections.UnknownType,
            StockFlowVerdict.NotOwner => ResourceFlowRejections.NotOwner,
            _ => IsEntry(_kinds[flow]) == isEntry ? ReasonCode.None : ResourceFlowRejections.WrongDirection,
        };
    }

    private static bool IsEntry(ResourceChangeKind kind) => kind <= ResourceChangeKind.Recovery;
}
