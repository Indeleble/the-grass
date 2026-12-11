using System;
using System.Collections.Generic;
using System.Linq;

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
    public IReadOnlyList<SourcedLayer> OrderLayers(IReadOnlyList<SourcedLayer> layers)
    {
        var byOrigin = layers.ToLookup(layer => layer.Origin, StringComparer.Ordinal);
        return [.. Order.SelectMany(mod => byOrigin[mod.Id])];
    }
}

public static class LoadOrder
{
    /// <summary>F1 and F2 of opciones-y-mods, with the algorithm of ADR-0021 D5.</summary>
    public static LoadPlan Arrange(IReadOnlyList<DiscoveredMod> mods, ModVersion modApi)
    {
        ArgumentNullException.ThrowIfNull(mods);
        var incompatible = new List<IncompatibleMod>();
        var candidates = mods.Where(mod => mod.Manifest is not null).ToList();
        Leave(candidates, incompatible, mod => IsCompatible(mod.Manifest!, modApi)
            ? null
            : new IncompatibleMod(mod.Id, IncompatibilityReason.ModApiVersion, string.Empty));
        LeaveCycles(candidates, incompatible);
        LeaveUnsatisfied(candidates, incompatible);
        return new LoadPlan(Sorted(candidates), incompatible, [.. mods.Where(mod => mod.Manifest is null)]);
    }

    // Another major is never compatible, whatever the maximum says (F1).
    private static bool IsCompatible(ModManifest manifest, ModVersion modApi) =>
        manifest.ModApiMin <= modApi && modApi < manifest.ModApiMaxExcl && modApi.Major == manifest.ModApiMin.Major;

    // Judged on the whole list before any leaves, so that the order of the list does not change the answer.
    private static void Leave(
        List<DiscoveredMod> candidates,
        List<IncompatibleMod> incompatible,
        Func<DiscoveredMod, IncompatibleMod?> judge)
    {
        var leaving = candidates.Select(judge).OfType<IncompatibleMod>().ToList();
        incompatible.AddRange(leaving);
        candidates.RemoveAll(mod => leaving.Any(gone => gone.Id == mod.Id));
    }

    private static void LeaveCycles(List<DiscoveredMod> candidates, List<IncompatibleMod> incompatible)
    {
        var byId = candidates.ToDictionary(mod => mod.Id, StringComparer.Ordinal);
        Leave(candidates, incompatible, mod => mod.Manifest!.Requires
            .Where(need => Reaches(byId, need.Id, mod.Id))
            .Select(need => new IncompatibleMod(mod.Id, IncompatibilityReason.DependencyCycle, need.Id))
            .FirstOrDefault());
    }

    private static bool Reaches(Dictionary<string, DiscoveredMod> byId, string from, string target)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var pending = new Stack<string>([from]);
        while (pending.TryPop(out var id))
        {
            if (id == target)
            {
                return true;
            }

            if (seen.Add(id) && byId.TryGetValue(id, out var mod))
            {
                foreach (var need in mod.Manifest!.Requires)
                {
                    pending.Push(need.Id);
                }
            }
        }

        return false;
    }

    // Until nothing else leaves: whoever needs one that left, leaves too.
    private static void LeaveUnsatisfied(List<DiscoveredMod> candidates, List<IncompatibleMod> incompatible)
    {
        int before;
        do
        {
            before = candidates.Count;
            var byId = candidates.ToDictionary(mod => mod.Id, StringComparer.Ordinal);
            Leave(candidates, incompatible, mod => mod.Manifest!.Requires
                .Select(need => Fault(mod.Id, need, byId))
                .FirstOrDefault(fault => fault is not null));
        }
        while (candidates.Count < before);
    }

    private static IncompatibleMod? Fault(
        string id, ModDependency need, Dictionary<string, DiscoveredMod> present)
    {
        if (!present.TryGetValue(need.Id, out var dependency))
        {
            return new IncompatibleMod(id, IncompatibilityReason.MissingDependency, need.Id);
        }

        return need.VersionMin is { } oldest && dependency.Manifest!.Version < oldest
            ? new IncompatibleMod(id, IncompatibilityReason.DependencyTooOld, need.Id)
            : null;
    }

    // The first mod that is before one of its dependencies goes right after the last of them, until none is.
    // Without cycles this ends.
    private static List<DiscoveredMod> Sorted(List<DiscoveredMod> candidates)
    {
        var order = new List<DiscoveredMod>(candidates);
        var at = 0;
        while (at < order.Count)
        {
            var mod = order[at];
            var last = mod.Manifest!.Requires
                .Select(need => order.FindIndex(other => other.Id == need.Id))
                .DefaultIfEmpty(-1)
                .Max();
            if (last < at)
            {
                at++;
                continue;
            }

            order.RemoveAt(at);
            order.Insert(last, mod);
            at = 0;
        }

        return order;
    }
}
