using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.MapGeneration;

namespace TheGrass.Content;

/// <summary>How the provisional list of species is loaded from data/.</summary>
public static class SpeciesBinding
{
    /// <summary>The name of the table and of the list that holds its entries.</summary>
    public const string Name = "species";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "ecology/vegetation/species.jsonc";

    public static TableBinding Table => TableBinding.Of(Name, DataPath, new SchemaMigrations(1), Typed);

    private static PlantSpecies Typed(SourceEntry entry, ICollection<ContentError> errors) => new()
    {
        // Sorted, so that the order a file writes them in never reaches the content hash.
        Substrates = [.. entry.Value["substrates"]!.AsArray()
            .Select(substrate => substrate!.GetValue<string>())
            .Order(System.StringComparer.Ordinal)],
        MinWaterDistanceM = Real(entry, "min_water_distance_m", errors),
        MaxWaterDistanceM = Real(entry, "max_water_distance_m", errors),
        MinPlacementAgeYears = Whole(entry, "min_placement_age_years"),
        MaxPlacementAgeYears = Whole(entry, "max_placement_age_years"),
        Timber = Volume(entry, "timber_per_plant_m3", errors),
        Firewood = Volume(entry, "firewood_per_plant_m3", errors),
        Residue = Volume(entry, "residue_per_plant_m3", errors),
        IsXerophyte = entry.Value["is_xerophyte"]!.GetValue<bool>(),
        AdultFood = Mass(entry, "adult_food_kg", errors),
        FormsStartPatch = entry.Value["forms_start_patch"]!.GetValue<bool>(),
    };

    // An integer may be written as '15.0', which only decimal reads.
    private static int Whole(SourceEntry entry, string name) => (int)entry.Value[name]!.GetValue<decimal>();

    private static double Real(SourceEntry entry, string name, ICollection<ContentError> errors)
    {
        if (!entry.Quantities.TryReal($"{entry.EntryPointer}/{name}", out var real, out var error))
        {
            errors.Add(error);
        }

        return real;
    }

    private static Volume Volume(SourceEntry entry, string name, ICollection<ContentError> errors)
    {
        if (!entry.Quantities.TryVolume($"{entry.EntryPointer}/{name}", out var volume, out var error))
        {
            errors.Add(error);
        }

        return volume;
    }

    private static Mass Mass(SourceEntry entry, string name, ICollection<ContentError> errors)
    {
        if (!entry.Quantities.TryMass($"{entry.EntryPointer}/{name}", out var mass, out var error))
        {
            errors.Add(error);
        }

        return mass;
    }
}
