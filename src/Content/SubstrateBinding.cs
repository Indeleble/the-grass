using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.MapGeneration;

namespace TheGrass.Content;

/// <summary>How the catalogue of substrates is loaded from data/.</summary>
public static class SubstrateBinding
{
    /// <summary>The name of the table and of the list that holds its entries.</summary>
    public const string Name = "substrates";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "world/substrates/substrates.jsonc";

    // The schema has fixed the values of 'type' to these two words.
    private const string Rock = "rock";

    public static TableBinding Table => TableBinding.Of(Name, DataPath, new SchemaMigrations(1), Typed);

    private static Substrate Typed(SourceEntry entry, ICollection<ContentError> errors) => new()
    {
        Type = entry.Value["type"]!.GetValue<string>() == Rock ? SubstrateType.Rock : SubstrateType.Soil,
        InfiltrationMmPerDay = Rate(entry, "infiltration_k_mm_per_day", errors),
        RetentionMmPerM = Factor(entry, "retention_mm_per_m", errors),
        PercolationMmPerDay = Rate(entry, "percolation_k_mm_per_day", errors),
        LateralMmPerDay = Rate(entry, "lateral_k_mm_per_day", errors),
        FieldCapacityPct = Factor(entry, "field_capacity_pct", errors),
        MaxBatterAngleDeg = Real(entry, "max_batter_angle_deg", errors),
    };

    private static double Real(SourceEntry entry, string name, ICollection<ContentError> errors)
    {
        if (!entry.Quantities.TryReal($"{entry.EntryPointer}/{name}", out var real, out var error))
        {
            errors.Add(error);
        }

        return real;
    }

    private static Ratio Rate(SourceEntry entry, string name, ICollection<ContentError> errors)
    {
        if (!entry.Quantities.TryRate($"{entry.EntryPointer}/{name}", out var rate, out var error))
        {
            errors.Add(error);
        }

        return rate;
    }

    private static Ratio Factor(SourceEntry entry, string name, ICollection<ContentError> errors)
    {
        if (!entry.Quantities.TryFactor($"{entry.EntryPointer}/{name}", out var factor, out var error))
        {
            errors.Add(error);
        }

        return factor;
    }
}
