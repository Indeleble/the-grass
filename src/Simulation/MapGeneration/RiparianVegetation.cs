using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>
/// The scarce strip of riverside plants along the channel and the pond (rule 8): the species that are not
/// xerophytes, at the density of the strip, chosen among its cells by their key.
/// </summary>
internal static class RiparianVegetation
{
    private const double CellM = GridResolve.CellSizeMm / 1000.0;
    private const double SquareMetresPerHectare = 10_000;

    public static IReadOnlyList<GeneratedPlant> Place(PlantingGround ground, Rolls rolls)
    {
        var values = ground.Data.Vegetation;
        var width = values.RiparianWidthM * values.RiparianWidthM;
        var relief = ground.Viability.Relief;
        var strip = Enumerable.Range(0, relief.Forms.Length)
            .Where(cell => !ground.Viability.IsWater(cell) && ground.Viability.WaterDistanceSquaredM(cell) <= width)
            .ToList();
        var target = (int)Math.Floor(
            (values.RiparianDensityPerHa * strip.Count * CellM * CellM / SquareMetresPerHectare) + 0.5);
        var kinds = Enumerable.Range(0, ground.Catalogue.Species.Count)
            .Where(kind => !ground.Catalogue.Species[kind].IsXerophyte)
            .ToList();

        var placed = new List<GeneratedPlant>();
        foreach (var cell in strip.OrderBy(cell => rolls.Below(1UL << 62, (ulong)cell, 0)).ThenBy(cell => cell))
        {
            if (placed.Count >= target)
            {
                break;
            }

            var viable = ground.Taken.Contains(cell)
                ? []
                : kinds.Where(kind => ground.Viability.IsViable(cell, kind)).ToList();
            if (viable.Count > 0)
            {
                var species = viable[(int)rolls.Below((ulong)viable.Count, (ulong)cell, 2)];
                var age = StarterVegetation.AgeOf(ground.Catalogue.Species[species], cell, rolls);
                placed.Add(new GeneratedPlant(cell, species, age, PlantSet.Riparian));
            }
        }

        return placed;
    }
}
