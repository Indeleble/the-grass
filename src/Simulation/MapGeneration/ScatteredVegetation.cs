using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>
/// The very scarce xerophytes of the rest of the map (rule 8): outside the start zone, each cell where one may
/// grow draws on its own whether it holds one (ADR-0009 D6), so the density is that of the viable ground.
/// </summary>
internal static class ScatteredVegetation
{
    private const double CellM = GridResolve.CellSizeMm / 1000.0;
    private const double SquareMetresPerHectare = 10_000;
    private const ulong Whole = 1UL << 62;

    public static IReadOnlyList<GeneratedPlant> Place(PlantingGround ground, Rolls rolls)
    {
        var chance = (ulong)(ground.Data.Vegetation.ScatteredXerophytesPerHa * CellM * CellM
            / SquareMetresPerHectare * Whole);

        // The patch species is not a shrub of the open ground: it has its own stand.
        var kinds = Enumerable.Range(0, ground.Catalogue.Species.Count)
            .Where(kind => ground.Catalogue.Species[kind] is { IsXerophyte: true, FormsStartPatch: false })
            .ToArray();
        var placed = new List<GeneratedPlant>();
        if (chance == 0 || kinds.Length == 0)
        {
            return placed;
        }

        var relief = ground.Viability.Relief;
        var zone = StarterVegetation.Zone(ground.Data, ground.Skeleton, relief).ToHashSet();
        var viable = new List<int>(kinds.Length);
        for (var cell = 0; cell < relief.Forms.Length; cell++)
        {
            // The draw first: nearly every cell draws no plant, and viability costs more.
            if (rolls.Below(Whole, (ulong)cell, 0) >= chance || zone.Contains(cell) || ground.Taken.Contains(cell))
            {
                continue;
            }

            viable.Clear();
            viable.AddRange(kinds.Where(kind => ground.Viability.IsViable(cell, kind)));
            if (viable.Count > 0)
            {
                var species = viable[(int)rolls.Below((ulong)viable.Count, (ulong)cell, 2)];
                var age = StarterVegetation.AgeOf(ground.Catalogue.Species[species], cell, rolls);
                placed.Add(new GeneratedPlant(cell, species, age, PlantSet.Scattered));
            }
        }

        return placed;
    }
}
