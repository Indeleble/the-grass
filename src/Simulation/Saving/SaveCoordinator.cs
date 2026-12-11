using System;
using TheGrass.Simulation.Loop;

namespace TheGrass.Simulation.Saving;

/// <summary>How the state is taken out of the live systems (ADR-0012 D9).</summary>
public enum SaveMode
{
    Background,
    Frozen,
}

/// <summary>A save that has been asked for.</summary>
public sealed class SaveTicket
{
    /// <summary>Null until the save is served.</summary>
    public StateSectionSet? Sections { get; internal set; }
}

public sealed class SaveCoordinator(SimulationWorld world)
{
    public SimulationWorld World { get; } = world;

    public SaveTicket RequestSave(SaveMode mode) => throw new NotImplementedException();

    public static void Restore(StateSectionSet save, SimulationWorld target, ILoadContext context) =>
        throw new NotImplementedException();
}
