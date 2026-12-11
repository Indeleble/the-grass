using System.Collections.Generic;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>Which set of the starting vegetation a plant belongs to (rule 8): each has its own counts.</summary>
internal enum PlantSet : byte
{
    Starter,
    PricklyPearStand,
    Riparian,
    Scattered,
}

/// <summary>A plant of the generated valley, at the centre of its cell.</summary>
/// <param name="Species">The index of its species in the catalogue.</param>
internal readonly record struct GeneratedPlant(int Cell, int Species, int AgeYears, PlantSet Set);

/// <summary>What the starting vegetation is made with, which map generation does not own.</summary>
/// <param name="SpeciesIds">The text IDs of the species, in the order of <paramref name="Species"/>.</param>
/// <param name="CalendarFactor">"factor_calendario" of the time: what the world holds of a natural amount.</param>
public sealed record VegetationCatalogue(
    IReadOnlyList<string> SpeciesIds, IReadOnlyList<PlantSpecies> Species, Ratio CalendarFactor);
