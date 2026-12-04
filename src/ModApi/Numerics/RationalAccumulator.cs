using System;

namespace TheGrass.ModApi.Numerics;

/// <summary>Hands out whole units of amount times factor and keeps the remainder (ADR-0004).</summary>
public struct RationalAccumulator
{
    public RationalAccumulator(long remainder, Ratio factor)
    {
        throw new NotImplementedException();
    }

    public long Remainder => throw new NotImplementedException();

    public long Take(long amount, Ratio factor) => throw new NotImplementedException();
}
