using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;

namespace TheGrass.Content;

/// <summary>One type of road the player can lay (roads rules 2 and 13).</summary>
public sealed record RoadType : IContentRecord
{
    public required Ratio SurfaceFactor { get; init; }

    public required double MaxSlopeDeg { get; init; }

    public required double MinCurveRadiusM { get; init; }

    public required double MinWidthM { get; init; }

    public required double MaxWidthM { get; init; }

    public required double BuildHoursPerM2 { get; init; }

    public required Ratio InfiltrationFactor { get; init; }

    public void WriteCanonical(ContentHashWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        Write(writer, SurfaceFactor);
        writer.WriteDouble(MaxSlopeDeg);
        writer.WriteDouble(MinCurveRadiusM);
        writer.WriteDouble(MinWidthM);
        writer.WriteDouble(MaxWidthM);
        writer.WriteDouble(BuildHoursPerM2);
        Write(writer, InfiltrationFactor);
    }

    private static void Write(ContentHashWriter writer, Ratio ratio)
    {
        writer.WriteInteger(ratio.Numerator);
        writer.WriteInteger(ratio.Denominator);
    }
}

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
    };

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
