using System.Collections.Generic;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Session;

/// <summary>
/// The ditches of one game, as the root mounts them (obras-hidraulicas 006): their registry, which goes into the hash
/// and the save, the handler of their command and their publisher. It only connects.
/// </summary>
internal sealed class SessionDitches
{
    private readonly BuildDitchHandler _build;

    private SessionDitches(
        SessionBase game, SessionWorldStates states, SessionTerraforming terraforming, SessionRoads roads)
    {
        var terrain = states.Terrain;
        var types = game.Table<DitchType>();
        var ditches = new Ditches(types, terrain);
        var faces = new DitchFaceUse(
            terrain, roads.Footprints, roads.Network, new RoadDecksByType(roads.Network, roads.Rules),
            terraforming.Orders, terraforming.Stockpiles.Covers);
        _build = new BuildDitchHandler(ditches, types, terrain, new TerrainEditor(terrain), faces);
        States = [ditches];
        Publisher = new DitchPublisher(ditches, terrain);
    }

    public IReadOnlyList<IHashableState> States { get; }

    public IStatePublisher Publisher { get; }

    public static SessionDitches Mount(
        SessionBase game, SessionWorldStates states, SessionTerraforming terraforming, SessionRoads roads) =>
        new(game, states, terraforming, roads);

    public void Handle(CommandQueue queue) => queue.RegisterHandler(_build);
}
