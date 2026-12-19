using System.Collections.Generic;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Preview;

/// <summary>The stockpiles and storages under a footprint, and the stockpiles a cut would need, as the step
/// published them.</summary>
internal sealed class CaptureStores(PublishedEarthworks earthworks) : IStoreSites, ISurplusForecast
{
    public IReadOnlyList<ClearingStore> StoresOn(IReadOnlyCollection<CellIndex> footprint) =>
        earthworks.StoresOn(footprint);

    public IReadOnlyList<int> AutomaticsFor(IReadOnlyList<long> cuts, IReadOnlyList<CellIndex> footprint) =>
        earthworks.AutomaticsFor(cuts, footprint);
}
