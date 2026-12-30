using System;
using System.Collections.Generic;
using System.Globalization;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Content;

/// <summary>How the catalogue of ditch types is loaded from data/.</summary>
public static class DitchTypeBinding
{
    /// <summary>The name of the table and of the list that holds its entries.</summary>
    public const string Name = "ditch_types";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "water/hydraulic_works/ditch_types.jsonc";

    private const string DepthKey = "ditch_depth_m";
    private const string MaxDepthKey = "max_ditch_depth_m";

    // Universal constants, not balance.
    private const int CmPerMetre = 100;
    private const int MmPerMetre = 1_000;

    public static TableBinding Table => TableBinding.Of(Name, DataPath, new SchemaMigrations(1), Typed);

    /// <summary>What no schema can write between the fields of a type.</summary>
    public static ICrossValidator Validator => new Rules();

    private static DitchType Typed(SourceEntry entry, ICollection<ContentError> errors)
    {
        var slopePointer = $"{entry.EntryPointer}/default_ditch_slope_m_m";
        if (!entry.Quantities.TryFactor(slopePointer, out var slope, out var error))
        {
            errors.Add(error);
        }

        return new DitchType
        {
            MinWidthCm = 0,
            MaxWidthCm = 0,
            MinDepthUnits = 0,
            MaxChosenDepthUnits = 0,
            MinIntakeDepthUnits = 0,
            WidthCm = Length(entry, "ditch_width_m", CmPerMetre, errors),
            DepthUnits = Length(entry, DepthKey, Elevation.UnitsPerMetre, errors),
            MaxDepthUnits = Length(entry, MaxDepthKey, Elevation.UnitsPerMetre, errors),
            DefaultSlope = slope,
            MinCurveRadiusMm = Length(entry, "min_ditch_curve_radius_m", MmPerMetre, errors),
        };
    }

    private static int Length(SourceEntry entry, string name, int unitsPerMetre, ICollection<ContentError> errors)
    {
        if (!entry.Quantities.TryLength($"{entry.EntryPointer}/{name}", unitsPerMetre, out var length, out var error))
        {
            errors.Add(error);
        }

        return length;
    }

    private sealed class Rules : ICrossValidator
    {
        public string Id => "ditch_types.depths";

        public IReadOnlyList<string> Reads => [Name];

        public IReadOnlyList<string> RunsAfter => [];

        public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
        {
            ArgumentNullException.ThrowIfNull(tables);
            var types = tables[Name];
            var report = new FileReport(types.File, types.Document);
            var list = types.Document.Root![Name]!.AsArray();
            for (var i = 0; i < list.Count; i++)
            {
                var type = list[i]!;
                var depth = type[DepthKey]!.GetValue<decimal>();
                var maximum = type[MaxDepthKey]!.GetValue<decimal>();
                if (depth > maximum)
                {
                    yield return report.At(
                        $"/{Name}/{i}/{DepthKey}",
                        string.Create(
                            CultureInfo.InvariantCulture,
                            $"'{type[EntryListValidator.Id]}': {DepthKey} = {depth} must be at most {MaxDepthKey} = {maximum}"));
                }
            }
        }
    }
}
