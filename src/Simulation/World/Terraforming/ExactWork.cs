using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>An exact amount of work in milliseconds, so that splitting a cut never changes it (F3).</summary>
public readonly record struct ExactWork
{
    public ExactWork(Int128 numerator, Int128 denominator)
    {
        throw new NotImplementedException();
    }

    public static ExactWork operator +(ExactWork left, ExactWork right) => throw new NotImplementedException();

    public Duration ToDuration() => throw new NotImplementedException();
}
