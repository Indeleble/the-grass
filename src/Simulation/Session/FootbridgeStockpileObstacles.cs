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

    // How far from the centre of a cell the axis of a section that takes it can be.
    private int _reachMm;

    public void Read(RoadNetwork network, IRoadDecks decks, int maxRoadWidthMm) =>
        (_network, _decks, _reachMm) = (network, decks, (maxRoadWidthMm + GridResolve.CellSizeMm + 1) / 2);

    public StockpileObstacle At(CellIndex cell)
    {
        var found = host.At(cell);

        return found == StockpileObstacle.None && IsUnderADeck(cell) ? StockpileObstacle.Footbridge : found;
    }

    // Any live section, also one not built yet: a deck may not be laid over a stockpile, so no stockpile may
    // arrive under one that is on its way.
    // [PREGUNTA: aplicada la recomendada — the story says «a footbridge that is built»; a confirmed one and one
    // under works count too]
    // Only the sections near the cell: the automatic stockpile asks of tens of thousands of them. The index holds
    // no section in a final state.
    private bool IsUnderADeck(CellIndex cell)
    {
        if (_network is not { } network)
        {
            return false;
        }

        var centre = CentreOf(cell);

        return network
            .SectionsNear(
                new(centre.X - _reachMm, centre.Z - _reachMm), new(centre.X + _reachMm, centre.Z + _reachMm))
            .Any(id => _decks!.IsFootbridge(id)
                && RoadPlanSurface.StripCells(shape, network.Axis(id), network.Section(id).WidthMm).Contains(cell));
    }

    private Mm2 CentreOf(CellIndex cell)
    {
        var position = shape.CellAt(cell);
        const int Half = GridResolve.CellSizeMm / 2;

        return new(
            (position.X * GridResolve.CellSizeMm) + Half, (position.Z * GridResolve.CellSizeMm) + Half);
    }
}
