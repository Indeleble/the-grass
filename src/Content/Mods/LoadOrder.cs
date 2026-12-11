using System;
using System.Collections.Generic;

namespace TheGrass.Content.Mods;

/// <summary>Why a mod cannot be loaded although its manifest is sound.</summary>
public enum IncompatibilityReason
{
    ModApiVersion,
    MissingDependency,
    DependencyTooOld,
    DependencyCycle,
}

/// <param name="DependencyId">The dependency at fault; empty for the version of ModApi.</param>
public sealed record IncompatibleMod(string Id, IncompatibilityReason Reason, string DependencyId);

/// <summary>The mods that load, in the effective order, and those that do not.</summary>
public sealed record LoadPlan(
    IReadOnlyList<DiscoveredMod> Order,
    IReadOnlyList<IncompatibleMod> Incompatible,
    IReadOnlyList<DiscoveredMod> WithError)
{
    /// <returns>The layers of the mods that load, in the order they apply: the last one wins.</returns>
    public IReadOnlyList<SourcedLayer> OrderLayers(IReadOnlyList<SourcedLayer> layers) =>
        throw new NotImplementedException();
}

public static class LoadOrder
{
    /// <summary>F1 and F2 of opciones-y-mods, with the algorithm of ADR-0021 D5.</summary>
    public static LoadPlan Arrange(IReadOnlyList<DiscoveredMod> mods, ModVersion modApi) =>
        throw new NotImplementedException();
}
