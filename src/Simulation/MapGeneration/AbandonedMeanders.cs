using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>One arc of the old river, left in the floodplain.</summary>
internal sealed record AbandonedMeander(MapPoint Centre, Polyline Line);

/// <summary>The abandoned meanders of rule 4.</summary>
internal sealed class AbandonedMeanders
{
    public IReadOnlyList<AbandonedMeander> Arcs => throw new NotImplementedException();
}
