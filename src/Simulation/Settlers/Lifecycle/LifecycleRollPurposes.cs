using System;
using System.Collections.Generic;
using TheGrass.Simulation.Randomness;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>The roll purposes of the life cycle, resolved once from the registry.</summary>
public sealed class LifecycleRollPurposes
{
    public static IReadOnlyList<string> TextIds => throw new NotImplementedException();

    public LifecycleRollPurposes(RollPurposeRegistry registry) => throw new NotImplementedException();

    public RollPurpose ForSex => throw new NotImplementedException();

    public RollPurpose ForOrientation => throw new NotImplementedException();

    public RollPurpose ForName => throw new NotImplementedException();
}
