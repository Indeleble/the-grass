using System;
using System.IO;
using TheGrass.Simulation.Loop;

namespace TheGrass.Simulation.Saving;

public static class WorldLoader
{
    public static LoadResult Load(Stream source, Func<SimulationWorld> newWorld, ContentIdResolver contentIds) =>
        throw new NotImplementedException();
}
