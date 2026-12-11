using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Randomness;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>
/// The plants that help the start (rule 8; CA-11a, CA-11b, CA-11c, CA-11j and CA-11l): adults of the viable
/// species of most timber, about the start point and the pond, until timber and firewood are enough.
/// </summary>
internal static class StarterVegetation
{
    private const double CellM = GridResolve.CellSizeMm / 1000.0;
    private const double SquareMetresPerHectare = 10_000;

    public static IReadOnlyList<GeneratedPlant> Place(
        MapGenerationData data, MapSkeleton skeleton, PlantViability viability, VegetationCatalogue catalogue,
        Rolls rolls)
    {
        var zone = Zone(data, skeleton, viability.Relief);
        var open = zone.Where(cell => !IsCleared(data, skeleton, CentreOf(cell, viability.Relief.SideCells))).ToList();
        var species = Enumerable.Range(0, catalogue.Species.Count)
            .OrderByDescending(kind => catalogue.Species[kind].Timber.CubicCentimetres)
            .ThenBy(kind => catalogue.SpeciesIds[kind], StringComparer.Ordinal)
            .Where(kind => open.Exists(cell => viability.IsViable(cell, kind)))
            .Cast<int?>()
            .FirstOrDefault();
        if (species is not { } chosen)
        {
            return [];
        }

        var values = data.Vegetation;
        var density = values.MaxStartPlantDensityPerHa * zone.Count * CellM * CellM / SquareMetresPerHectare;
        var most = (int)Math.Min(values.MaxStartPlants, Math.Floor(density));
        var plant = catalogue.Species[chosen];

        // Candidates in the order of their key, so that the choice does not depend on how they were gathered.
        var count = Math.Min(most, Needed(values, plant, catalogue.CalendarFactor));
        return
        [
            .. open.Where(cell => viability.IsViable(cell, chosen))
                .OrderBy(cell => rolls.Below(1UL << 62, (ulong)cell, 0))
                .ThenBy(cell => cell)
                .Take(count)
                .Select(cell => new GeneratedPlant(cell, chosen, AgeOf(plant, cell, rolls), PlantSet.Starter)),
        ];
    }

    // The least plants whose timber and firewood are enough; as many as there are if one gives none of them.
    private static int Needed(StartVegetationParameters values, PlantSpecies plant, Ratio factor)
    {
        // The calendar factor is applied here and not in data/ (user's decision, 2026-11-30).
        var timber = Plants(values.MinStartTimber.CubicCentimetres, 1, plant.Timber.CubicCentimetres);
        var firewood = Plants(
            (Int128)values.MinStartFirewood.CubicCentimetres * factor.Numerator,
            factor.Denominator,
            plant.Firewood.CubicCentimetres);
        return Math.Max(timber, firewood);
    }

    private static int Plants(Int128 amount, long denominator, long perPlant)
    {
        if (amount == 0)
        {
            return 0;
        }

        var each = (Int128)perPlant * denominator;
        return each == 0 ? int.MaxValue : (int)Int128.Min((amount + each - 1) / each, int.MaxValue);
    }

    /// <summary>An age of the placement range of the species, by the cell.</summary>
    public static int AgeOf(PlantSpecies plant, int cell, Rolls rolls)
    {
        var ages = (ulong)(plant.MaxPlacementAgeYears - plant.MinPlacementAgeYears + 1);
        return plant.MinPlacementAgeYears + (int)rolls.Below(ages, (ulong)cell, 1);
    }

    /// <summary>The start zone: the discs about the start point and about the cell of the pond nearest to it.</summary>
    public static List<int> Zone(MapGenerationData data, MapSkeleton skeleton, MapRelief relief)
    {
        var side = relief.SideCells;
        var start = skeleton.Start.Centre;
        var radius = data.Vegetation.StartVegetationRadiusM;
        var pond = Enumerable.Range(0, relief.Forms.Length)
            .Where(cell => relief.Forms[cell] == ValleyForm.Pond)
            .Select(cell => CentreOf(cell, side))
            .DefaultIfEmpty(start)
            .MinBy(start.DistanceTo);

        var cells = new SortedSet<int>();
        foreach (var centre in new[] { start, pond })
        {
            for (var row = Index(centre.Z - radius, side); row <= Index(centre.Z + radius, side); row++)
            {
                for (var column = Index(centre.X - radius, side); column <= Index(centre.X + radius, side); column++)
                {
                    if (CentreOf((row * side) + column, side).DistanceTo(centre) <= radius)
                    {
                        cells.Add((row * side) + column);
                    }
                }
            }
        }

        return [.. cells];
    }

    private static int Index(double metres, int side) => Math.Clamp((int)Math.Floor(metres / CellM), 0, side - 1);

    // The flat of the start and its blend take no plants (ADR-0009 D10).
    private static bool IsCleared(MapGenerationData data, MapSkeleton skeleton, MapPoint at) =>
        at.DistanceTo(skeleton.Start.Centre) <= data.Start.StartFlatRadiusM + data.Start.FinishingBlendWidthM;

    private static MapPoint CentreOf(int cell, int side) =>
        new(((cell % side) + 0.5) * CellM, ((cell / side) + 0.5) * CellM);
}

internal sealed class VegetationStep(MapGenRollPurposes purposes, VegetationCatalogue catalogue) : IMapGenerationStep
{
    public MapGenerationPhase Phase => MapGenerationPhase.StrataAndVegetation;

    public void Run(MapDraft draft, CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        var viability = new PlantViability(draft.Relief!, draft.Column!, draft.Water!, catalogue);
        var random = new KeyedRandom(draft.Seed);
        var plants = new List<GeneratedPlant>(StarterVegetation.Place(
            draft.Request.Data, draft.Skeleton!, viability, catalogue, new Rolls(random, purposes.ForStarterPlants)));
        var ground = new PlantingGround(
            draft.Request.Data, draft.Skeleton!, viability, catalogue, [.. plants.Select(plant => plant.Cell)]);

        // In the order of the sets: each one only takes cells the ones before have left free.
        Add(PricklyPearStand.Place(ground, new Rolls(random, purposes.ForPricklyPears)));
        Add(RiparianVegetation.Place(ground, new Rolls(random, purposes.ForRiparian)));
        cancellation.ThrowIfCancellationRequested();
        Add(ScatteredVegetation.Place(ground, new Rolls(random, purposes.ForScattered)));
        draft.Plants = plants;

        void Add(IReadOnlyList<GeneratedPlant> placed)
        {
            plants.AddRange(placed);
            ground.Taken.UnionWith(placed.Select(plant => plant.Cell));
        }
    }
}

/// <summary>What the sets after the starter plants are placed with.</summary>
/// <param name="Taken">The cells that already hold a plant.</param>
internal sealed record PlantingGround(
    MapGenerationData Data,
    MapSkeleton Skeleton,
    PlantViability Viability,
    VegetationCatalogue Catalogue,
    HashSet<int> Taken);
