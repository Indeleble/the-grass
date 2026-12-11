using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>A side wadi, its axis from the head down to the mouth and the height of its bed over the valley.</summary>
internal sealed record DryStream(Polyline Line, IReadOnlyList<double> Beds);

/// <summary>The side wadis of rule 4.</summary>
internal sealed class DryStreams
{
    public IReadOnlyList<DryStream> Streams => throw new NotImplementedException();
}
