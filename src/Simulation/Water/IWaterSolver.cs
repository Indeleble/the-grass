using System;

namespace TheGrass.Simulation.Water;

public sealed record WaterSheet(long Step, ReadOnlyMemory<int> Water);

public interface IWaterSolver : IDisposable
{
}
