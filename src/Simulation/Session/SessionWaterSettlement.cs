using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Session;

/// <summary>
/// Gives a game that has just been mounted its settled water (hydrology rule 16), with the method that runs no solver
/// (ADR-0009 D13). The owner of the water is started as when a save is loaded, not by commands (ADR-0024 D2).
/// </summary>
internal sealed class SessionWaterSettlement(SessionBase game, TerrainGrid terrain, MountedWater water)
{
    public void Settle()
    {
        var hydrology = game.Table<HydrologyParameters>().Get(0);
        var bed = SessionWater.BedOf(terrain);
        var settled = WaterSettlingStart.Build(Valley(bed), River(hydrology));

        water.Simulation.Load(SessionWater.Start(game.Request, settled, bed));
        var photo = Photo(settled);
        water.Processes.Publication.PublishFirst(photo);
        // As the close of a day would have left them, so that whoever asks before the first one finds the river wet.
        water.Processes.CellStates.Evaluate(photo, game.Request.Ports.CellMoisture);
    }

    private SettlingValley Valley(Elevation[] bed)
    {
        var cells = game.Request.Terrain.StaticWater;
        return new SettlingValley(terrain.Shape, bed, cells.Channel, cells.Pond, cells.Entries, cells.Exits);
    }

    // The river of a spring step of a normal year without a peak. Not asked of RiverInflow, whose remainder would move.
    private SettlingRiver River(HydrologyParameters hydrology)
    {
        var spring = hydrology.Inflow.SpringM3PerS;
        var calendar = game.Calendar.Factor;
        var inflow = new Ratio(
            checked(spring.Numerator * calendar.Numerator), checked(spring.Denominator * calendar.Denominator));
        return new SettlingRiver(inflow, hydrology.Settlement.ManningN, hydrology.Surface.VisibleMinDepthM);
    }

    private WaterSheet Photo(WaterState settled)
    {
        var units = Enumerable.Range(0, settled.Shape.CellCount)
            .Select(cell => settled.WaterAt(new CellIndex(cell)))
            .ToArray();
        return new WaterSheet(game.Request.CompletedSteps, units);
    }
}
