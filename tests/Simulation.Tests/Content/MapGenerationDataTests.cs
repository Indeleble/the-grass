using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.MapGeneration;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

/// <summary>Written data against the real schema of the map generation parameters (generacion-del-mapa 002).</summary>
public sealed class MapGenerationDataTests : IDisposable
{
    private const string SchemaPath = "world/map_generation/map_generation.schema.json";
    private const string Block = "technical_shape";

    private const string RealStep = "0.0001";
    private const string VolumeStep = "0.001";
    private const string CountStep = "1";

    // Key, proposed value, safe range (specification, "Parámetros") and the smallest step outside it.
    private static readonly Row[] Design =
    [
        new("map_size_m", "4000", "4000", "4000", CountStep),
        new("max_height_m", "150", "60", "400", RealStep),
        new("max_channel_to_centre_distance_m", "400", "0", "1000", RealStep),
        new("min_river_to_corner_distance_m", "600", "300", "1500", RealStep),
        new("river_straight_edge_length_m", "50", "20", "200", RealStep),
        new("max_sinuosity", "1.5", "1.0", "2.5", RealStep),
        new("min_channel_gradient", "0.0005", "0.0002", "0.005", RealStep),
        new("channel_width_m", "3", "1", "10", RealStep),
        new("channel_depth_m", "0.5", "0.2", "2", RealStep),
        new("max_crossing_bank_slope_deg", "5", "1", "15", RealStep),
        new("min_crossing_reach_m", "20", "10", "100", RealStep),
        new("dry_bed_width_m", "120", "60", "300", RealStep),
        new("floodplain_width_m", "250", "100", "600", RealStep),
        new("floodplain_height_above_channel_m", "1", "0.5", "3", RealStep),
        new("sand_strip_width_m", "20", "0", "60", RealStep),
        new("terrace_levels", "2", "1", "3", CountStep),
        new("terrace_step_height_m", "4", "2", "8", RealStep),
        new("terrace_width_m", "250", "150", "600", RealStep),
        new("max_terrace_slope_deg", "2", "1", "4", RealStep),
        new("min_scarp_slope_deg", "12", "8", "20", RealStep),
        new("max_natural_slope_deg", "20", "10", "24", RealStep),
        new("min_drainage_slope_deg", "0.3", "0.1", "1", RealStep),
        new("min_hillside_width_m", "200", "100", "600", RealStep),
        new("abandoned_meanders", "2", "0", "5", CountStep),
        new("meander_depth_m", "1.5", "0.5", "3", RealStep),
        new("meander_radius_m", "45", "30", "60", RealStep),
        new("meander_width_m", "6", "3", "12", RealStep),
        new("pond_depth_m", "1", "0.3", "3", RealStep),
        new("side_wadis", "6", "2", "12", CountStep),
        new("max_wadi_width_m", "8", "2", "11", RealStep),
        new("wadi_depth_m", "1", "0.5", "3", RealStep),
        new("min_wadi_gradient", "0.002", "0.001", "0.02", RealStep),
        new("min_wadi_to_start_flat_distance_m", "30", "10", "100", RealStep),
        new("max_pond_to_start_distance_m", "500", "150", "1000", RealStep),
        new("max_outcrop_to_start_distance_m", "800", "400", "1500", RealStep),
        new("min_outcrop_volume_m3", "300", "50", "10000", VolumeStep),
        new("max_outcrop_volume_m3", "2000", "50", "10000", VolumeStep),
        new("min_start_outcrop_volume_m3", "800", "100", "5000", VolumeStep),
        new("outcrops_per_km2", "1.5", "0.3", "5", RealStep),
        new("max_start_slope_deg", "3", "1", "6", RealStep),
        new("start_flat_radius_m", "60", "30", "150", RealStep),
        new("max_start_to_centre_distance_m", "600", "400", "1500", RealStep),
        new("min_start_terrace_height_m", "3", "1", "10", RealStep),
        new("finishing_blend_width_m", "30", "10", "100", RealStep),
        new("min_start_timber_m3", "6", "2", "30", VolumeStep),
        new("min_start_firewood_m3", "7", "0", "30", VolumeStep),
        new("max_start_plants_world", "240", "10", "720", CountStep),
        new("max_start_plant_density_per_ha", "15", "5", "40", RealStep),
        new("min_nopal_patch_plants_world", "974", "841", "3287", CountStep),
        new("max_nopal_patch_plants_world", "1500", "841", "4000", CountStep),
        new("nopal_patch_radius_m", "300", "100", "600", RealStep),
        new("max_nopal_patch_density_per_ha", "60", "20", "150", RealStep),
        new("start_vegetation_radius_m", "300", "50", "400", RealStep),
        new("scattered_xerophytes_per_ha", "2", "0", "10", RealStep),
        new("riparian_width_m", "6", "2", "12", RealStep),
        new("riparian_density_per_ha", "10", "2", "25", RealStep),
        new("water_thread_reading_distance_m", "800", "400", "1500", RealStep),
    ];

    // The "tec_" values have no safe range in ADR-0009: only their sign is checked. A null minimum
    // means "above zero"; a null maximum, "no upper limit".
    private static readonly Row[] Technical =
    [
        new("tec_min_curve_radius_m", "1200", null, null, RealStep),
        new("tec_min_channel_wavelength_m", "40", null, null, RealStep),
        new("tec_max_channel_wavelength_m", "80", null, null, RealStep),
        new("tec_min_channel_omega_rad", "0.85", null, null, RealStep),
        new("tec_max_channel_omega_rad", "1.10", null, null, RealStep),
        new("tec_channel_margin_m", "2", "0", null, RealStep),
        new("tec_channel_straight_apex_length_m", "200", "0", null, RealStep),
        new("tec_max_start_curve_radius_m", "3000", null, null, RealStep),
        new("tec_floodplain_transition_m", "900", null, null, RealStep),
        new("tec_meander_aperture_deg", "200", null, null, RealStep),
        new("tec_pond_aperture_deg", "150", null, null, RealStep),
        new("tec_pond_apex_distance_m", "100", "0", null, RealStep),
        new("tec_pond_centre_axis_distance_m", "6", "0", null, RealStep),
        new("tec_target_scarp_slope_deg", "14", null, null, RealStep),
        new("tec_noise_mask_ramp_m", "15", null, null, RealStep),
        new("tec_meander_apex_clearance_m", "200", "0", null, RealStep),
        new("tec_noise_coarsest_spacing_m", "512", "2", null, RealStep),
        new("tec_noise_octaves", "5", "1", "8", "1"),
        new("tec_noise_fine_spacing_m", "8", "2", null, RealStep),
        new("tec_noise_coarse_spread", "1.5", null, null, RealStep),
        new("tec_noise_floodplain_height_m", "0.25", "0", null, RealStep),
        new("tec_noise_hillside_foot_height_m", "3", "0", null, RealStep),
        new("tec_noise_plateau_height_m", "15", "0", null, RealStep),
        new("tec_noise_fine_height_m", "0.08", "0", null, RealStep),
    ];

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-map-");

    public void Dispose() => _folder.Delete(recursive: true);

    public static TheoryData<string> Keys() => [.. Design.Concat(Technical).Select(row => row.Key)];

    public static TheoryData<string, string> JustOutside()
    {
        var cases = new TheoryData<string, string>();
        foreach (var row in Design.Concat(Technical))
        {
            cases.Add(row.Key, row.Min is null ? "0" : Offset(row.Min, row.Step, -1));
            if (row.Max is not null)
            {
                cases.Add(row.Key, Offset(row.Max, row.Step, 1));
            }
        }

        return cases;
    }

    public static TheoryData<string, string> AtTheLimits()
    {
        var cases = new TheoryData<string, string>();
        foreach (var row in Design.Concat(Technical))
        {
            cases.Add(row.Key, row.Min ?? row.Step);
            if (row.Max is not null)
            {
                cases.Add(row.Key, row.Max);
            }
        }

        return cases;
    }

    [Fact]
    public void BaseData_MapGeneration_HasTheProposedValues()
    {
        var data = DataOf(DataFolderTests.LoadBaseGame());

        Assert.Equal(Proposed(), data);
    }

    [Fact]
    public void BaseData_TechnicalShape_HasTheValuesOfTheAdr()
    {
        var data = DataOf(DataFolderTests.LoadBaseGame());

        Assert.Equal(ProposedShape(), data.TechnicalShape);
    }

    [Fact]
    public void Binding_Names_AreTheEnglishOnes()
    {
        Assert.Equal("map_generation", MapGenerationBinding.Name);
        Assert.Equal("world/map_generation/map_generation.jsonc", MapGenerationBinding.DataPath);
    }

    [Fact]
    public void Load_TheProposedValues_GivesTheSameRecordAsTheBaseData()
    {
        var data = DataOf(Load(Written()));

        Assert.Equal(Proposed(), data);
    }

    // CA-21
    [Trait("Category", "Slow")]
    [Theory]
    [MemberData(nameof(JustOutside))]
    public void Load_ParameterOutsideItsSafeRange_IsRejectedByName(string key, string written)
    {
        var values = Written();
        values[key] = written;

        AssertRejected(values, key);
    }

    // CA-21: a value on the limit of its range is inside it. With the others as proposed it may still break a
    // restriction between parameters (MapGenerationRulesTests), which is not a fault of its range.
    [Trait("Category", "Slow")]
    [Theory]
    [MemberData(nameof(AtTheLimits))]
    public void Load_ParameterAtItsLimits_IsInsideItsRange(string key, string written)
    {
        var values = Written();
        values[key] = written;

        var failure = Record.Exception(() => Load(values));

        if (failure is not null)
        {
            Assert.All(
                Assert.IsType<ContentLoadException>(failure).Errors,
                error => Assert.StartsWith("V", error.Reason, StringComparison.Ordinal));
        }
    }

    [Trait("Category", "Slow")]
    [Theory]
    [MemberData(nameof(Keys))]
    public void Load_WithoutAParameter_IsRejectedByName(string key)
    {
        var values = Written();
        values.Remove(key);

        AssertRejected(values, key);
    }

    [Theory]
    [InlineData("terrace_levels", "1.5")]
    [InlineData("side_wadis", "6.5")]
    [InlineData("max_height_m", "\"150\"")]
    [InlineData("max_height_m", "null")]
    public void Load_ValueOfTheWrongType_IsRejectedByName(string key, string written)
    {
        var values = Written();
        values[key] = written;

        AssertRejected(values, key);
    }

    [Fact]
    public void Load_UnknownKey_IsRejected()
    {
        var values = Written();
        values["max_depth_m"] = "1";

        AssertRejected(values, "max_depth_m");
    }

    // Every value, of the design and technical blocks, takes part in the canonical form.
    [Fact]
    public void ContentHash_AnyChangedValue_Differs()
    {
        var data = Proposed();
        var unchanged = HashOf(data);
        var changed = OneValueChanged(data).ToList();

        Assert.Equal(Design.Length + Technical.Length, changed.Count);
        Assert.All(changed, other => Assert.NotEqual(unchanged, HashOf(other)));
    }

    [Fact]
    public void ContentHash_TheSameValues_IsTheSame()
    {
        Assert.Equal(HashOf(Proposed()), HashOf(Proposed()));
    }

    private static MapGenerationData Proposed() => new()
    {
        River = new()
        {
            MapSizeM = 4000,
            MaxHeightM = 150,
            MaxChannelToCentreDistanceM = 400,
            MinRiverToCornerDistanceM = 600,
            RiverStraightEdgeLengthM = 50,
            MaxSinuosity = 1.5,
            MinChannelGradient = 0.0005,
            ChannelWidthM = 3,
            ChannelDepthM = 0.5,
            MaxCrossingBankSlopeDeg = 5,
            MinCrossingReachM = 20,
            WaterThreadReadingDistanceM = 800,
        },
        Valley = new()
        {
            DryBedWidthM = 120,
            FloodplainWidthM = 250,
            FloodplainHeightAboveChannelM = 1,
            SandStripWidthM = 20,
            TerraceLevels = 2,
            TerraceStepHeightM = 4,
            TerraceWidthM = 250,
            MaxTerraceSlopeDeg = 2,
            MinScarpSlopeDeg = 12,
            MaxNaturalSlopeDeg = 20,
            MinDrainageSlopeDeg = 0.3,
            MinHillsideWidthM = 200,
        },
        Landforms = new()
        {
            AbandonedMeanders = 2,
            MeanderDepthM = 1.5,
            MeanderRadiusM = 45,
            MeanderWidthM = 6,
            PondDepthM = 1,
            SideWadis = 6,
            MaxWadiWidthM = 8,
            WadiDepthM = 1,
            MinWadiGradient = 0.002,
            MinWadiToStartFlatDistanceM = 30,
        },
        Outcrops = new()
        {
            MaxOutcropToStartDistanceM = 800,
            MinOutcropVolume = CubicMetres(300),
            MaxOutcropVolume = CubicMetres(2000),
            MinStartOutcropVolume = CubicMetres(800),
            OutcropsPerKm2 = 1.5,
        },
        Start = new()
        {
            MaxPondToStartDistanceM = 500,
            MaxStartSlopeDeg = 3,
            StartFlatRadiusM = 60,
            MaxStartToCentreDistanceM = 600,
            MinStartTerraceHeightM = 3,
            FinishingBlendWidthM = 30,
        },
        Vegetation = new()
        {
            MinStartTimber = CubicMetres(6),
            MinStartFirewood = CubicMetres(7),
            MaxStartPlants = 240,
            MaxStartPlantDensityPerHa = 15,
            MinNopalPatchPlants = 974,
            MaxNopalPatchPlants = 1500,
            NopalPatchRadiusM = 300,
            MaxNopalPatchDensityPerHa = 60,
            StartVegetationRadiusM = 300,
            ScatteredXerophytesPerHa = 2,
            RiparianWidthM = 6,
            RiparianDensityPerHa = 10,
        },
        TechnicalShape = ProposedShape(),
    };

    private static TechnicalShapeParameters ProposedShape() => new()
    {
        MinCurveRadiusM = 1200,
        MinChannelWavelengthM = 40,
        MaxChannelWavelengthM = 80,
        MinChannelOmegaRad = 0.85,
        MaxChannelOmegaRad = 1.10,
        ChannelMarginM = 2,
        ChannelStraightApexLengthM = 200,
        MaxStartCurveRadiusM = 3000,
        FloodplainTransitionM = 900,
        MeanderApertureDeg = 200,
        PondApertureDeg = 150,
        PondApexDistanceM = 100,
        PondCentreAxisDistanceM = 6,
        TargetScarpSlopeDeg = 14,
        NoiseMaskRampM = 15,
        MeanderApexClearanceM = 200,
        NoiseCoarsestSpacingM = 512,
        NoiseOctaves = 5,
        NoiseFineSpacingM = 8,
        NoiseCoarseSpread = 1.5,
        NoiseFloodplainHeightM = 0.25,
        NoiseHillsideFootHeightM = 3,
        NoisePlateauHeightM = 15,
        NoiseFineHeightM = 0.08,
    };

    private static Volume CubicMetres(long cubicMetres) => new(cubicMetres * 1_000_000);

    private static string Offset(string limit, string step, int sign) =>
        (decimal.Parse(limit, CultureInfo.InvariantCulture)
            + (sign * decimal.Parse(step, CultureInfo.InvariantCulture))).ToString(CultureInfo.InvariantCulture);

    private static Dictionary<string, string> Written() =>
        Design.Concat(Technical).ToDictionary(row => row.Key, row => row.Value, StringComparer.Ordinal);

    // One copy of the data per leaf value, each with that value alone changed.
    private static IEnumerable<MapGenerationData> OneValueChanged(MapGenerationData data)
    {
        foreach (var group in PropertiesOf(typeof(MapGenerationData)))
        {
            var original = group.GetValue(data)!;
            foreach (var leaf in PropertiesOf(original.GetType()))
            {
                var changedGroup = CopyOf(original);
                leaf.SetValue(changedGroup, Another(leaf.GetValue(original)!));
                var changed = data with { };
                group.SetValue(changed, changedGroup);
                yield return changed;
            }
        }
    }

    private static PropertyInfo[] PropertiesOf(Type type) =>
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance);

    private static object CopyOf(object record) =>
        record.GetType().GetMethod("<Clone>$")!.Invoke(record, null)!;

    private static object Another(object value) => value switch
    {
        int count => count + 1,
        double real => real + 1,
        Volume volume => new Volume(volume.CubicCentimetres + 1),
        _ => throw new InvalidOperationException($"No other value for {value.GetType()}."),
    };

    private static string HashOf(MapGenerationData data)
    {
        var entry = new ContentEntry<MapGenerationData>(MapGenerationBinding.Name, data, ContentLoader.BaseOrigin);
        return ContentSet.Create(new Dictionary<string, object>
        {
            [MapGenerationBinding.Name] = new ContentTable<MapGenerationData>([entry]),
        }).Hash;
    }

    private static MapGenerationData DataOf(ContentSet content)
    {
        var table = Assert.IsAssignableFrom<IContentTable<MapGenerationData>>(content.Tables[MapGenerationBinding.Name]);
        return table.Get(table.IdOf(MapGenerationBinding.Name));
    }

    private void AssertRejected(Dictionary<string, string> values, string key)
    {
        var errors = Assert.Throws<ContentLoadException>(() => Load(values)).Errors;
        var expected = Technical.Any(row => row.Key == key) ? $"{Block}.{key}" : key;

        Assert.NotEmpty(errors);
        Assert.All(errors, error => Assert.Equal((MapGenerationBinding.DataPath, expected), (error.File, error.Key)));
    }

    private ContentSet Load(Dictionary<string, string> values)
    {
        // The restrictions of F4 read other files too.
        var loader = new ContentLoader(
            _folder.FullName, [SubstrateBinding.Table, SpeciesBinding.Table, RoadTypeBinding.Table], [],
            parameters: [MapGenerationBinding.Parameters, RoadLimitsBinding.Parameters, WorldTimeBinding.Parameters]);
        CopyFromBase(SubstrateBinding.DataPath);
        CopyFromBase(RoadLimitsBinding.DataPath);
        CopyFromBase(RoadTypeBinding.DataPath);
        CopyFromBase(SpeciesBinding.DataPath);
        CopyFromBase(WorldTimeBinding.DataPath);
        var data = Path.Combine(_folder.FullName, MapGenerationBinding.DataPath);
        Directory.CreateDirectory(Path.GetDirectoryName(data)!);
        File.Copy(
            Path.Combine(DataFolderTests.Find(), SchemaPath), Path.Combine(_folder.FullName, SchemaPath), overwrite: true);
        File.WriteAllText(data, JsonOf(values));
        return loader.Load();
    }

    private void CopyFromBase(string dataPath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(_folder.FullName, dataPath))!);
        foreach (var file in new[] { dataPath, Path.ChangeExtension(dataPath, ".schema.json") })
        {
            File.Copy(Path.Combine(DataFolderTests.Find(), file), Path.Combine(_folder.FullName, file), overwrite: true);
        }
    }

    private static string JsonOf(Dictionary<string, string> values)
    {
        var technical = Technical.Select(row => row.Key).ToHashSet(StringComparer.Ordinal);
        var shape = values.Where(value => technical.Contains(value.Key)).Select(Member);
        string[] header = ["\"$schema\": \"map_generation.schema.json\"", "\"schema_version\": 1"];
        var root = header
            .Concat(values.Where(value => !technical.Contains(value.Key)).Select(Member))
            .Append($"\"{Block}\": {{ {string.Join(", ", shape)} }}");
        return "{" + string.Join(",\n", root) + "}";

        static string Member(KeyValuePair<string, string> value) => $"\"{value.Key}\": {value.Value}";
    }

    private sealed record Row(string Key, string Value, string? Min, string? Max, string Step);
}
