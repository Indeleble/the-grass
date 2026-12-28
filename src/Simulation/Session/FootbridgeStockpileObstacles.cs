using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Session;

/// <summary>
/// What the port of the host answers and, where it answers nothing, the decks of the footbridges (terraforming,
/// rule 5). Terraforming is mounted before the roads, so they are given to it afterwards.
/// </summary>
/// <remarks>Nothing is kept between questions, as the port asks.</remarks>
internal sealed class FootbridgeStockpileObstacles(IStockpileObstacles host, GridShape shape) : IStockpileObstacles
{
    private RoadNetwork? _network;
    private IRoadDecks? _decks;

    public void Read(RoadNetwork network, IRoadDecks decks) => (_network, _decks) = (network, decks);

    public StockpileObstacle At(CellIndex cell)
    {
        var found = host.At(cell);

        return found == StockpileObstacle.None && IsUnderADeck(cell) ? StockpileObstacle.Footbridge : found;
    }

    // Any live section, also one not built yet: a deck may not be laid over a stockpile, so no stockpile may
    // arrive under one that is on its way.
    // [PREGUNTA: aplicada la recomendada — the story says «a footbridge that is built»; a confirmed one and one
    // under works count too]
    private bool IsUnderADeck(CellIndex cell) =>
        _network is { } network
        && network.SectionIds.Any(id =>
            network.HasLiveSection(id) && _decks!.IsFootbridge(id) && Covers(network, id, cell));

    // The cells a footbridge is checked against when it is laid over a stockpile.
    private bool Covers(RoadNetwork network, RoadSectionId id, CellIndex cell)
    {
        var axis = network.Axis(id);

        return RoadPlanSurface
            .Strip(shape, new(axis, [axis], network.Section(id).WidthMm), (_, _) => 0)
            .Any(target => target.Cell == cell);
    }
}
