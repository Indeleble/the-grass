using System;
using System.Diagnostics.CodeAnalysis;

namespace TheGrass.Simulation.Publication;

/// <summary>The fixed set of publication buffers shared by the simulation and the view.</summary>
internal sealed class PublicationPool : ISimulationView
{
    public bool TryTakeNext([NotNullWhen(true)] out StepPublication? publication) =>
        throw new NotImplementedException();

    public void Release(StepPublication publication) => throw new NotImplementedException();
}
