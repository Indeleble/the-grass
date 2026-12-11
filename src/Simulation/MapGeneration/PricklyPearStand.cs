using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>
/// The stand that feeds the colony until its first harvest (rule 8; ADR-0009 D10, mode N5): the viable cells
/// nearest to the start point outside its flat and blend, never more in a hectare than the density allows.
/// Distances are squared, in cells and in integers.
/// </summary>
internal static class PricklyPearStand
{
    private const double CellM = GridResolve.CellSizeMm / 1000.0;
    private const double SquareMetresPerHectare = 10_000;

    public static IReadOnlyList<GeneratedPlant> Place(PlantingGround ground, Rolls rolls)
    {
        var catalogue = ground.Catalogue;
        var species = Enumerable.Range(0, catalogue.Species.Count)
            .Where(kind => catalogue.Species[kind].FormsStartPatch)
            .Cast<int?>()
            .FirstOrDefault();
        if (species is not { } chosen)
        {
            return [];
        }

        var values = ground.Data.Vegetation;
        var crowd = new Crowd(
            SquareMetresPerHectare / Math.PI / (CellM * CellM), (int)Math.Floor(values.MaxNopalPatchDensityPerHa));
        var placed = new List<GeneratedPlant>();
        foreach (var cell in Nearest(ground))
        {
            if (placed.Count >= values.MinNopalPatchPlants)
            {
                break;
            }

            var side = ground.Viability.Relief.SideCells;
            if (!ground.Taken.Contains(cell) && ground.Viability.IsViable(cell, chosen) && crowd.TryAdd(cell, side))
            {
                var age = StarterVegetation.AgeOf(catalogue.Species[chosen], cell, rolls);
                placed.Add(new GeneratedPlant(cell, chosen, age, PlantSet.PricklyPearStand));
            }
        }

        return placed;
    }

    // The cells within the radius of the patch and beyond the blend of the flat, by distance and then by cell.
    private static IEnumerable<int> Nearest(PlantingGround ground)
    {
        var side = ground.Viability.Relief.SideCells;
        var start = ground.Skeleton.Start;
        var reach = ground.Data.Vegetation.NopalPatchRadiusM / CellM;
        var cleared = (ground.Data.Start.StartFlatRadiusM + ground.Data.Start.FinishingBlendWidthM) / CellM;
        var span = (int)reach;
        var found = new List<(long Squared, int Cell)>();
        for (var row = Math.Max(start.Row - span, 0); row <= Math.Min(start.Row + span, side - 1); row++)
        {
            for (var column = Math.Max(start.Column - span, 0); column <= Math.Min(start.Column + span, side - 1); column++)
            {
                var squared = Squared(column - start.Column, row - start.Row);
                if (squared > cleared * cleared && squared <= reach * reach)
                {
                    found.Add((squared, (row * side) + column));
                }
            }
        }

        return found.OrderBy(c => c.Squared).ThenBy(c => c.Cell).Select(c => c.Cell);
    }

    private static long Squared(int across, int down) => ((long)across * across) + ((long)down * down);

    // The hectare about each plant placed, which may not hold more than the density.
    private sealed class Crowd(double radiusSquared, int most)
    {
        private readonly List<(int Column, int Row)> _places = [];
        private readonly List<int> _around = [];

        public bool TryAdd(int cell, int side)
        {
            var (column, row) = (cell % side, cell / side);
            var near = new List<int>();
            for (var i = 0; i < _places.Count; i++)
            {
                if (Squared(_places[i].Column - column, _places[i].Row - row) <= radiusSquared)
                {
                    near.Add(i);
                }
            }

            if (near.Count + 1 > most || near.Exists(i => _around[i] + 1 > most))
            {
                return false;
            }

            near.ForEach(i => _around[i]++);
            _places.Add((column, row));
            _around.Add(near.Count + 1);
            return true;
        }
    }
}
