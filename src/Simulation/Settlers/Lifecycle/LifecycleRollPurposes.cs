using System;
using System.Collections.Generic;
using TheGrass.Simulation.Randomness;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>
/// The roll purposes of the life cycle, declared once. Word A of the key of each is the settler id; B and C
/// are unused.
/// </summary>
public sealed class LifecycleRollPurposes
{
    public const string SexId = "lifecycle.sex";
    public const string OrientationId = "lifecycle.orientation";
    public const string NameId = "lifecycle.name";

    /// <summary>What the game declares to the registry, in the order the traits are rolled.</summary>
    public static IReadOnlyList<string> TextIds { get; } = [SexId, OrientationId, NameId];

    public LifecycleRollPurposes(RollPurposeRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ForSex = registry.Get(SexId);
        ForOrientation = registry.Get(OrientationId);
        ForName = registry.Get(NameId);
    }

    public RollPurpose ForSex { get; }

    public RollPurpose ForOrientation { get; }

    public RollPurpose ForName { get; }
}
