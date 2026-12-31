using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terraforming;

namespace TheGrass.Content;

/// <summary>How the terraforming parameters are loaded from data/.</summary>
public static class TerraformingBinding
{
    /// <summary>The name of the parameters in the content set, and of their only entry.</summary>
    public const string Name = "terraforming";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "world/terraforming/terraforming.jsonc";

    private const string WallMaterials = "wall_materials";

    /// <summary>The file, with the restrictions between its values, which its schema cannot write.</summary>
    public static ParameterBinding Parameters =>
        ParameterBinding.Of(Name, DataPath, new SchemaMigrations(1), Typed).CheckedBy(new TerraformingRules());

    private static TerraformingParameters Typed(SourceEntry root, ICollection<ContentError> errors)
    {
        var values = new Reader(root, root.EntryPointer, errors);
        return new TerraformingParameters
        {
            SegmentSizeM = values.Real("segment_size_m"),
            TopLayerThicknessM = values.Real("top_layer_thickness_m"),
            ExcavationWorkPerM3H = values.Rate("excavation_work_per_m3_h"),
            FillWorkPerM3H = values.Rate("fill_work_per_m3_h"),
            OutcropRockWorkFactor = values.Factor("outcrop_rock_work_factor"),
            MassiveRockWorkFactor = values.Factor("massive_rock_work_factor"),
            RockWorkIncreasePerM = values.Factor("rock_work_increase_per_m"),
            WallMaterials = Walls(root, errors),
            MaxBatterWidthM = values.Real("max_batter_width_m"),
            StockpileCapacity = values.Volume("stockpile_capacity_m3"),
            StockpilePreparation = values.Duration("stockpile_preparation_h"),
            UnderwaterMinDepthM = values.Real("underwater_min_depth_m"),
            UnderwaterHysteresisM = values.Real("underwater_hysteresis_m"),
            PlantRemoval = values.Duration("plant_removal_h"),
            ColumnFillsDepthMax = values.Whole("column_fills_depth_max"),
            ToolRegionMarginChunks = values.Whole("tool_region_margin_chunks"),
        };
    }

    private static WallMaterialParameters[] Walls(SourceEntry root, ICollection<ContentError> errors)
    {
        var walls = JsonPointerText.Child(root.EntryPointer, WallMaterials);
        return
        [
            .. root.Value[WallMaterials]!.AsObject()
                .Select(member => member.Key)
                .Order(StringComparer.Ordinal)
                .Select(id => Wall(id, new Reader(root, JsonPointerText.Child(walls, id), errors))),
        ];
    }

    private static WallMaterialParameters Wall(string resourceId, Reader values) => new(
        resourceId,
        values.Rate("wall_work_per_m2_h"),
        values.Rate("wall_demolition_work_per_m2_h"),
        values.Real("max_wall_height_m"),
        values.Factor("wall_material_per_m2_m3"));

    // One object of the file, already valid for its schema: only a number too fine for its unit is left to find.
    private sealed class Reader(SourceEntry file, string pointer, ICollection<ContentError> errors)
    {
        public double Real(string name) =>
            file.Quantities.TryReal(At(name), out var real, out var error) ? real : Reported(error, 0.0);

        public Ratio Factor(string name) =>
            file.Quantities.TryFactor(At(name), out var factor, out var error)
                ? factor
                : Reported(error, default(Ratio));

        public Ratio Rate(string name) =>
            file.Quantities.TryRate(At(name), out var rate, out var error) ? rate : Reported(error, default(Ratio));

        public Volume Volume(string name) =>
            file.Quantities.TryVolume(At(name), out var volume, out var error)
                ? volume
                : Reported(error, default(Volume));

        public Duration Duration(string name) =>
            file.Quantities.TryDuration(At(name), out var duration, out var error)
                ? duration
                : Reported(error, default(Duration));

        // The schema bounds it to a small whole number.
        public int Whole(string name) => (int)file.Value[name]!.GetValue<decimal>();

        private string At(string name) => JsonPointerText.Child(pointer, name);

        private T Reported<T>(ContentError error, T discarded)
        {
            errors.Add(error);
            return discarded;
        }
    }
}

/// <summary>The restrictions of the terraforming parameters that their schema cannot write (CA-35).</summary>
public sealed class TerraformingRules : ICrossValidator
{
    private const string OutcropFactor = "outcrop_rock_work_factor";
    private const string MassiveFactor = "massive_rock_work_factor";
    private const string SegmentSize = "segment_size_m";

    public string Id => "terraforming.restrictions";

    public IReadOnlyList<string> Reads => [TerraformingBinding.Name, SubstrateBinding.Name];

    public IReadOnlyList<string> RunsAfter => [];

    public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
    {
        ArgumentNullException.ThrowIfNull(tables);
        var file = tables[TerraformingBinding.Name];
        var report = new FileReport(file.File, file.Document);
        var values = file.Document.Root!;

        if (Number(values, MassiveFactor) < Number(values, OutcropFactor))
        {
            yield return At(report, MassiveFactor, $"must be at least {OutcropFactor} = {Text(values, OutcropFactor)}");
        }

        const decimal CellM = GridResolve.CellSizeMm / 1000m;
        if (Number(values, SegmentSize) % CellM != 0)
        {
            var cell = CellM.ToString(CultureInfo.InvariantCulture);
            yield return At(report, SegmentSize, $"must be a whole number of terrain cells of {cell} m");
        }

        // A fill takes the smallest angle among the soils (rule 8), so there has to be one.
        if (!HasSoil(tables[SubstrateBinding.Name]))
        {
            yield return report.At(
                string.Empty, "no substrate of type 'soil': a fill has no max_batter_angle_deg to take");
        }
    }

    private static bool HasSoil(ContentFile substrates) =>
        substrates.Document.Root![SubstrateBinding.Name]!.AsArray()
            .Any(entry => entry!["type"]!.GetValue<string>() == "soil");

    private static ContentError At(FileReport report, string key, string statement) =>
        report.At(JsonPointerText.Child(string.Empty, key), $"{key} {statement}");

    private static decimal Number(JsonNode values, string key) => values[key]!.GetValue<decimal>();

    private static string Text(JsonNode values, string key) =>
        Number(values, key).ToString(CultureInfo.InvariantCulture);
}
