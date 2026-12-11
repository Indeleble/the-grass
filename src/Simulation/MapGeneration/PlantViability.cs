using System;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>Where a species may be placed (F4 of vegetation, with the provisional contract).</summary>
internal sealed class PlantViability(
    MapRelief relief, ColumnBase column, StaticWaterMap water, VegetationCatalogue catalogue)
{
    public bool IsViable(int cell, int species) =>
        throw new NotImplementedException(
            $"{relief.SideCells} {column.SubstrateIds.Count} {water.Channel.Length} {catalogue.SpeciesIds.Count} "
                + $"{cell} {species}");
}
