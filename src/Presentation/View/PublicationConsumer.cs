using System;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>Takes every ready publication in order and keeps the two the view interpolates between.</summary>
public sealed class PublicationConsumer
{
    public PublicationConsumer(ISimulationView view, ViewMirror mirror, Action<StepPublication>? onPublication = null)
    {
    }

    public StepPublication? Previous => throw new NotImplementedException();

    public StepPublication? Current => throw new NotImplementedException();

    public int Consume() => throw new NotImplementedException();
}
