using System.Collections.Generic;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Roads;

namespace TheGrass.Simulation.Session;

/// <summary>
/// The systems of the land of one game, mounted one on the other (story montaje-041): the water, terraforming, the
/// roads, the ditches and the vegetation. It only connects.
/// </summary>
internal sealed class SessionWorldSystems
{
    private SessionWorldSystems(SessionBase game, SessionWorldStates states)
    {
        // First: terraforming reads the water.
        Water = SessionWater.Mount(game, states.Terrain);
        RoadFootprints = new DeferredRoadFootprints(game.Request.Ports.RoadFootprints);
        Terraforming = SessionTerraforming.Mount(game, states, Water.Processes.Publication, RoadFootprints);
        Roads = SessionRoads.Mount(game, states, Terraforming);
        Terraforming.FootbridgeObstacles.Read(
            Roads.Network, new RoadDecksByType(Roads.Network, Roads.Rules), Roads.Rules.MaxRoadWidthMm);

        // The roads are mounted now; unless a host gave its own, terraforming reads them.
        if (RoadFootprints.Target is AbsentRoadFootprints)
        {
            RoadFootprints.Target = Roads.Footprints;
        }

        // After the roads: no ditch is dug through them.
        Ditches = SessionDitches.Mount(game, states, Terraforming, Roads);

        // Last: what is free for the grass is what the others leave.
        Vegetation = SessionVegetation.Mount(
            game,
            new CellOwners(states.Terrain, states.Resources.Sites, Water.Processes.CellStates, Terraforming)
            {
                Roads = Roads,
            });
    }

    public MountedWater Water { get; }

    public DeferredRoadFootprints RoadFootprints { get; }

    public SessionTerraforming Terraforming { get; }

    public SessionRoads Roads { get; }

    public SessionDitches Ditches { get; }

    public SessionVegetation Vegetation { get; }

    /// <summary>What goes into the hash and the save, but for terraforming, whose states come with <see
    /// cref="SessionStates.Hashed"/>.</summary>
    public IReadOnlyList<IHashableState> States =>
        [Water.Processes.State, .. Roads.States, .. Ditches.States, .. Vegetation.States];

    public static SessionWorldSystems Mount(SessionBase game, SessionWorldStates states) => new(game, states);

    public IReadOnlyList<IStepProcess> Processes(CommandQueue queue) =>
        [.. Water.Processes.All, .. Terraforming.Processes(queue), .. Roads.Processes, .. Vegetation.Processes];
}
