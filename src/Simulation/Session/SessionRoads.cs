using System.Collections.Generic;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Roads;

namespace TheGrass.Simulation.Session;

internal sealed class SessionRoads
{
    private SessionRoads(RoadPlanRules rules) => Rules = rules;

    public RoadPlanRules Rules { get; }

    public IReadOnlyList<IHashableState> States { get; } = [];

    public IReadOnlyList<IStepProcess> Processes { get; } = [];

    public static SessionRoads Mount(SessionBase game) => new(SessionRoadRules.From(game));
}
