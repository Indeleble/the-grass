using System;

namespace TheGrass.Simulation.Loop;

public sealed class PartitionRunner : IPartitionRunner, IDisposable
{
    public PartitionRunner(int threadCount) => throw new NotImplementedException();

    public void Run(int partitionCount, Action<int> body) => throw new NotImplementedException();

    public void Dispose() => throw new NotImplementedException();
}
