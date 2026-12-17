using System.Collections.Immutable;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;

namespace TheGrass.Simulation.Session;

internal static class SessionRoadRules
{
    // Signature only: placeholder rules until the tests have been seen to fail.
    public static RoadPlanRules From(SessionBase game)
    {
        var junctions = game.Table<RoadJunctionParameters>().Get(0);
        return new(
            1,
            default,
            new JunctionLimits(default, 0, 1, junctions.MinDistance),
            new RoadElevationRules(0, 0, 0, ImmutableArray.Create(0)),
            [default],
            [default(Duration)]);
    }
}
