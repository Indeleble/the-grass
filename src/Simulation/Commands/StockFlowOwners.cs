using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace TheGrass.Simulation.Commands;

/// <summary>What the registry answers about one change of stock.</summary>
public enum StockFlowVerdict : byte
{
    // The default value is a rejection, so that a verdict nobody filled in lets nothing through.
    MissingType = 0,
    Undeclared = 1,
    NotOwner = 2,
    Accepted = 3,
}

/// <summary>
/// Which system owns each type of entry or exit of each resource, declared in code at start-up and closed
/// before the first step (ADR-0003 D10). A pair has one owner at most: a second declaration fails, so that
/// nothing is ever settled by the order of registration.
/// </summary>
public sealed class StockFlowOwners
{
    private readonly EmitterTable _emitters;
    private readonly Func<string, int> _resourceIdOf;

    // Looked up; only iterated to number the types, which sorts them first.
    private readonly Dictionary<StockFlowId, FlowDeclarations> _byFlow = [];
    private ImmutableArray<StockFlowId> _inKeyOrder = [];
    private bool _isClosed;

    /// <param name="emitters">The systems that may own a flow.</param>
    /// <param name="resourceIdOf">The integer id of a resource in the content of this load.</param>
    public StockFlowOwners(EmitterTable emitters, Func<string, int> resourceIdOf)
    {
        _emitters = emitters;
        _resourceIdOf = resourceIdOf;
    }

    /// <summary>
    /// Declares a system the owner of a flow for every resource, those added by data included. Throws like
    /// <see cref="Declare"/>.
    /// </summary>
    public void DeclareForEveryResource(StockFlowId flow, string systemId)
    {
        var owner = NewOwner(flow, systemId);
        var declarations = DeclarationsOf(flow);
        if (declarations.OfEveryResource is { } other)
        {
            throw TwoOwners(flow, "every resource", other, owner);
        }

        if (declarations.ByResource.Count > 0)
        {
            var (resourceTextId, resourceOwner) = declarations.ByResource.Values.First();
            throw TwoOwners(flow, $"resource '{resourceTextId}'", resourceOwner, owner);
        }

        declarations.OfEveryResource = owner;
    }

    /// <summary>
    /// Declares a system the owner of a flow for one resource. Throws <see cref="ArgumentException"/> on no
    /// type, <see cref="KeyNotFoundException"/> on an unknown system or resource and
    /// <see cref="InvalidOperationException"/> on a pair that already has an owner and once closed.
    /// </summary>
    public void Declare(StockFlowId flow, string resourceTextId, string systemId)
    {
        var owner = NewOwner(flow, systemId);
        var resourceId = _resourceIdOf(resourceTextId);
        var declarations = DeclarationsOf(flow);
        if (declarations.OfEveryResource is { } other)
        {
            throw TwoOwners(flow, $"resource '{resourceTextId}'", other, owner);
        }

        if (declarations.ByResource.TryGetValue(resourceId, out var declared))
        {
            throw TwoOwners(flow, $"resource '{resourceTextId}'", declared.Owner, owner);
        }

        declarations.ByResource.Add(resourceId, (resourceTextId, owner));
    }

    /// <summary>Ends the declarations and numbers the types, in the ordinal order of their text ids.</summary>
    public void Close()
    {
        _isClosed = true;
        _inKeyOrder = [.. _byFlow.Keys.OrderBy(flow => flow.TextId, StringComparer.Ordinal)];
    }

    /// <summary>
    /// The number of a declared type; no type has the default number. Throws <see cref="InvalidOperationException"/>
    /// before closing and <see cref="KeyNotFoundException"/> on a type nobody declared.
    /// </summary>
    public StockFlowKey KeyOf(StockFlowId flow)
    {
        if (!_isClosed)
        {
            throw new InvalidOperationException("Stock flows have no number until the declarations are closed.");
        }

        if (flow == default)
        {
            return default;
        }

        var index = _inKeyOrder.IndexOf(flow);
        return index >= 0
            ? new StockFlowKey(index + 1)
            : throw new KeyNotFoundException($"Stock flow '{flow.TextId}' is not declared.");
    }

    /// <returns>The type with that number; the default value, "no type", if there is none.</returns>
    public StockFlowId FlowOf(StockFlowKey key) =>
        key.Value > 0 && key.Value <= _inKeyOrder.Length ? _inKeyOrder[key.Value - 1] : default;

    /// <summary>Whether the emitter of a change of stock owns its flow for that resource.</summary>
    public StockFlowVerdict Check(StockFlowId flow, int resourceId, CommandOrigin origin, EmitterId emitter)
    {
        if (flow == default)
        {
            return StockFlowVerdict.MissingType;
        }

        if (OwnerOf(flow, resourceId) is not { } owner)
        {
            return StockFlowVerdict.Undeclared;
        }

        // Systems and mods are numbered apart, so the index alone does not say who emits.
        return origin == CommandOrigin.System && emitter == owner.Emitter
            ? StockFlowVerdict.Accepted
            : StockFlowVerdict.NotOwner;
    }

    private Owner? OwnerOf(StockFlowId flow, int resourceId)
    {
        if (!_byFlow.TryGetValue(flow, out var declarations))
        {
            return null;
        }

        return declarations.ByResource.TryGetValue(resourceId, out var declared)
            ? declared.Owner
            : declarations.OfEveryResource;
    }

    private Owner NewOwner(StockFlowId flow, string systemId)
    {
        if (flow == default)
        {
            throw new ArgumentException($"System '{systemId}' cannot own a flow with no type.", nameof(flow));
        }

        return _isClosed
            ? throw new InvalidOperationException(
                $"Stock flow '{flow.TextId}' cannot be declared: the registry is closed.")
            : new Owner(systemId, _emitters.OfSystem(systemId));
    }

    private FlowDeclarations DeclarationsOf(StockFlowId flow)
    {
        if (!_byFlow.TryGetValue(flow, out var declarations))
        {
            declarations = new FlowDeclarations();
            _byFlow.Add(flow, declarations);
        }

        return declarations;
    }

    private static InvalidOperationException TwoOwners(StockFlowId flow, string resource, Owner first, Owner second) =>
        new($"Stock flow '{flow.TextId}' for {resource} has two owners: "
            + $"'{first.SystemId}' and '{second.SystemId}'.");

    private readonly record struct Owner(string SystemId, EmitterId Emitter);

    private sealed class FlowDeclarations
    {
        public Owner? OfEveryResource { get; set; }

        // Sorted, so that the resource named by an error does not depend on the order of the declarations.
        public SortedDictionary<int, (string ResourceTextId, Owner Owner)> ByResource { get; } = [];
    }
}
