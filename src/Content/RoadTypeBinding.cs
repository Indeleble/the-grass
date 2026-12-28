using System.Collections.Generic;
using System.Text.Json.Nodes;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Roads;

namespace TheGrass.Content;

/// <summary>How the catalogue of road types is loaded from data/.</summary>
public static class RoadTypeBinding
{
    /// <summary>The name of the table and of the list that holds its entries.</summary>
    public const string Name = "road_types";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "logistics/roads/types.jsonc";

    public static TableBinding Table => TableBinding.Of(Name, DataPath, new SchemaMigrations(1), Typed);

    private static RoadType Typed(SourceEntry entry, ICollection<ContentError> errors) => new()
    {
        SurfaceFactor = Factor(entry, "surface_factor", errors),
        MaxSlopeDeg = Real(entry, "max_slope_deg", errors),
        MinCurveRadiusM = Real(entry, "min_curve_radius_m", errors),
        MinWidthM = Real(entry, "min_width_m", errors),
        MaxWidthM = Real(entry, "max_width_m", errors),
        BuildHoursPerM2 = Real(entry, "build_hours_per_m2", errors),
        InfiltrationFactor = Factor(entry, "infiltration_factor", errors),
        IsFootbridge = IsMarkedAsFootbridge(entry.Value),
    };

    /// <summary>Whether the entry of data/ lays footbridges: the mark is optional.</summary>
    internal static bool IsMarkedAsFootbridge(JsonNode type) => type["footbridge"]?.GetValue<bool>() ?? false;

    private static double Real(SourceEntry entry, string name, ICollection<ContentError> errors)
    {
        if (!entry.Quantities.TryReal($"{entry.EntryPointer}/{name}", out var real, out var error))
        {
            errors.Add(error);
        }

        return real;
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
