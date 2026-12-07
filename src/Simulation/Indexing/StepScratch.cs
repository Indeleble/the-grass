using System;

namespace TheGrass.Simulation.Indexing;

public sealed class StepScratch<T>
    where T : unmanaged
{
    public Span<T> Rent(int length) => throw new NotImplementedException();

    public void Reset() => throw new NotImplementedException();
}
