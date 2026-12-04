using System;

namespace TheGrass.Simulation.Time;

/// <summary>A date and time of the game world.</summary>
public readonly record struct WorldDate
{
    public long Year => throw new NotImplementedException();

    public Season Season => throw new NotImplementedException();

    public int Day => throw new NotImplementedException();

    public int SecondOfDay => throw new NotImplementedException();

    public int Hour => throw new NotImplementedException();

    public int Minute => throw new NotImplementedException();
}
