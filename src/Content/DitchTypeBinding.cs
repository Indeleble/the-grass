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

    private const string MinWidthKey = "min_ditch_width_m";
    private const string MaxWidthKey = "max_ditch_width_m";
    private const string WidthKey = "default_ditch_width_m";
    private const string MinDepthKey = "min_ditch_depth_m";
    private const string MaxChosenDepthKey = "max_chosen_ditch_depth_m";
    private const string DepthKey = "default_ditch_depth_m";
    private const string IntakeDepthKey = "min_ditch_intake_depth_m";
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
            MinWidthCm = Length(entry, MinWidthKey, CmPerMetre, errors),
            MaxWidthCm = Length(entry, MaxWidthKey, CmPerMetre, errors),
            WidthCm = Length(entry, WidthKey, CmPerMetre, errors),
            MinDepthUnits = Length(entry, MinDepthKey, Elevation.UnitsPerMetre, errors),
            MaxChosenDepthUnits = Length(entry, MaxChosenDepthKey, Elevation.UnitsPerMetre, errors),
            DepthUnits = Length(entry, DepthKey, Elevation.UnitsPerMetre, errors),
            MinIntakeDepthUnits = Length(entry, IntakeDepthKey, Elevation.UnitsPerMetre, errors),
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
        // Each pair of one type whose first value must not be above the second.
        private static readonly (string Lower, string Upper)[] Ordered =
        [
            (MinWidthKey, WidthKey),
            (WidthKey, MaxWidthKey),
            (MinDepthKey, DepthKey),
            (DepthKey, MaxChosenDepthKey),
            (MaxChosenDepthKey, MaxDepthKey),
        ];

        public string Id => "ditch_types.ranges";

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
                foreach (var (lower, upper) in Ordered)
                {
                    var (low, high) = (type[lower]!.GetValue<decimal>(), type[upper]!.GetValue<decimal>());
                    if (low > high)
                    {
                        yield return report.At(
                            $"/{Name}/{i}/{lower}",
                            string.Create(
                                CultureInfo.InvariantCulture,
                                $"'{type[EntryListValidator.Id]}': {lower} = {low} must be at most {upper} = {high}"));
                    }
                }
            }
        }
    }
}
