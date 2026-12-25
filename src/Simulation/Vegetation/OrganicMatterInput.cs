using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Vegetation;

/// <summary>Where the mass that leaves the grass of a cell goes: the soil below it (vegetation, rule 21).</summary>
public interface IOrganicMatterInput
{
    /// <summary>Never called from two threads at once, and always in the same order.</summary>
    /// <param name="units">Of dry mass, in those of <see cref="HerbaceousLayer"/>: <see
    /// cref="HerbaceousLayer.FullCover"/> of them are the biomass of a whole cover over the cell.</param>
    void Add(CellIndex cell, int units);
}

/// <summary>What takes the organic matter while there is no soil system: it only adds it up.</summary>
public sealed class AbsentSoilOrganicMatter : IOrganicMatterInput
{
    public long TotalUnits { get; private set; }

    public void Add(CellIndex cell, int units) => TotalUnits += units;
}
