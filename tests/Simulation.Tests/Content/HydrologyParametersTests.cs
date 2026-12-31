using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Water;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

/// <summary>
/// The parameters of hydrology against their real schema and restrictions (hidrologia 011, CA-24 and CA-33,
/// TR-agua-010).
/// </summary>
public sealed class HydrologyParametersTests : IDisposable
{
    private const string SchemaPath = "water/hydrology/hydrology.schema.json";

    private static readonly JsonDocumentOptions Jsonc =
        new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    private static readonly string[] Inflows =
    [
        "spring_inflow_m3_per_s", "summer_inflow_m3_per_s", "autumn_inflow_m3_per_s", "winter_inflow_m3_per_s",
    ];

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-hydrology-");

    public void Dispose() => _folder.Delete(recursive: true);

    [Fact]
    public void BaseData_Parameters_AreThoseOfTheSpecificationAndAdr0013()
    {
        var expected = new HydrologyParameters
        {
            Inflow = new()
            {
                SpringM3PerS = new Ratio(1_971, 200_000),
                SummerM3PerS = new Ratio(1_971, 2_000_000),
                AutumnM3PerS = new Ratio(657, 200_000),
                WinterM3PerS = new Ratio(1_971, 400_000),
                DryYearFactor = new Ratio(1, 2),
                WetYearFactor = new Ratio(8, 5),
            },
            Flood = new()
            {
                PeakInflowFactor = new Ratio(4, 1),
                PeakDays = 3,
                MarginM = 0.2,
                HysteresisM = 0.05,
                BankToleranceM = 60,
                MudStripDays = 10,
            },
            Surface = new()
            {
                VisibleMinDepthM = 0.05,
                DryMaxMoisturePct = 15,
                MinCutLengthM = 20,
                BankRadiusM = 4,
                MaxTranspirationFraction = new Ratio(4, 5),
                LateralMoistureReachM = 2,
            },
            Aquifer = new()
            {
                ZoneLengthM = 500,
                CapacityM3PerHa = 500,
                DischargePerDay = new Ratio(1, 100),
                InitialLevelFraction = new Ratio(3, 10),
            },
            Settlement = new()
            {
                ManningN = new Ratio(7, 200),
                InitialSoilMoisturePct = 10,
                ThresholdFractionPerDay = new Ratio(1, 100),
                MinThresholdM3PerDay = new Ratio(1, 1),
                StableDays = 5,
                MaxDays = 365,
            },
            Moisture = new() { SubstepsPerNaturalDay = 4, LeadSteps = 20 },
        };

        var parameters = ParametersOf(DataFolderTests.LoadBaseGame());

        Assert.Equal(expected, parameters);
    }

    [Fact]
    public void Binding_Names_AreTheEnglishOnes()
    {
        Assert.Equal("hydrology", HydrologyBinding.Name);
        Assert.Equal("water/hydrology/hydrology.jsonc", HydrologyBinding.DataPath);
    }

    [Theory]
    [MemberData(nameof(Ranges))]
    public void Load_ParameterAtTheEdgeOfItsRange_IsAccepted(string key, string lowest, string highest)
    {
        Assert.NotNull(Load(WithoutConflicts(key, lowest)));
        Assert.NotNull(Load(WithoutConflicts(key, highest)));
    }

    [Theory]
    [MemberData(nameof(JustOutsideRanges))]
    public void Load_ParameterOutOfItsRange_IsRejectedByName(string key, string written)
    {
        AssertRejected(key, (key, written));
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void Load_WithoutAParameter_IsRejectedByName(string key)
    {
        AssertRejected(key, (key, null));
    }

    [Fact]
    public void Load_AllInflowsAtZero_IsRejectedByName()
    {
        AssertRejected(
            "spring_inflow_m3_per_s",
            ("spring_inflow_m3_per_s", "0"),
            ("summer_inflow_m3_per_s", "0"),
            ("autumn_inflow_m3_per_s", "0"),
            ("winter_inflow_m3_per_s", "0"));
    }

    [Theory]
    [InlineData("spring_inflow_m3_per_s")]
    [InlineData("summer_inflow_m3_per_s")]
    [InlineData("autumn_inflow_m3_per_s")]
    [InlineData("winter_inflow_m3_per_s")]
    public void Load_OnlyOneSeasonWithInflow_IsAccepted(string wet)
    {
        var changes = Inflows
            .Select(key => (key, (string?)(key == wet ? "0.001" : "0")))
            .ToArray();

        Assert.NotNull(Load(changes));
    }

    [Theory]
    [InlineData("30", "30", false)]
    [InlineData("29", "30", true)]
    public void Load_StableDays_MustBeBelowTheMaximumDays(string stable, string maximum, bool accepted)
    {
        AssertOutcome(
            accepted,
            "stable_settlement_days",
            ("stable_settlement_days", stable),
            ("max_settlement_days", maximum));
    }

    [Theory]
    [InlineData("0.2", "0.2", false)]
    [InlineData("0.21", "0.2", false)]
    [InlineData("0.19", "0.2", true)]
    public void Load_FloodHysteresis_MustBeBelowTheFloodMargin(string hysteresis, string margin, bool accepted)
    {
        AssertOutcome(
            accepted,
            "flood_hysteresis_m",
            ("flood_hysteresis_m", hysteresis),
            ("flood_margin_m", margin));
    }

    [Theory]
    [InlineData("9", "10", true)]
    [InlineData("10", "10", false)]
    [InlineData("14", "15", true)]
    public void Load_FloodPeakDays_MustLeaveTheFirstDayOfTheSeason(string peakDays, string seasonDays, bool accepted)
    {
        var changes = new (string, string?)[] { ("flood_peak_days", peakDays) };

        if (accepted)
        {
            Assert.NotNull(Load(seasonDays, changes));
            return;
        }

        var errors = Assert.Throws<ContentLoadException>(() => Load(seasonDays, changes)).Errors;
        Assert.Equal(
            (HydrologyBinding.DataPath, "flood_peak_days"),
            (Assert.Single(errors).File, errors[0].Key));
    }

    [Theory]
    [InlineData("flood_peak_days")]
    [InlineData("mud_strip_days")]
    [InlineData("settlement_threshold_frac_per_day")]
    [InlineData("settlement_min_threshold_m3_per_day")]
    [InlineData("stable_settlement_days")]
    [InlineData("max_settlement_days")]
    public void Schema_DataCountedPerGameDay_CarriesTheClockMark(string key)
    {
        Assert.Equal("game_day", (string?)Property(key)["x-clock"]);
    }

    [Fact]
    public void Schema_AquiferDischarge_IsPerNaturalDay()
    {
        Assert.Null(Property("aquifer_discharge_per_day")["x-clock"]);
    }

    [Theory]
    [MemberData(nameof(Variations))]
    public void ContentHash_AnyParameterChanged_Differs(HydrologyParameters changed)
    {
        Assert.NotEqual(HashOf(Baseline()), HashOf(changed));
    }

    public static TheoryData<string, string, string> Ranges() => new()
    {
        { "spring_inflow_m3_per_s", "0", "2" },
        { "summer_inflow_m3_per_s", "0", "2" },
        { "autumn_inflow_m3_per_s", "0", "2" },
        { "winter_inflow_m3_per_s", "0", "2" },
        { "dry_year_factor", "0.2", "0.9" },
        { "wet_year_factor", "1.1", "2.5" },
        { "flood_peak_inflow_factor", "1", "10" },
        { "settlement_manning_n", "0.02", "0.06" },
        { "flood_peak_days", "1", "14" },
        { "lateral_moisture_reach_m", "1", "10" },
        { "bank_radius_m", "1", "20" },
        { "max_transpiration_frac", "0", "0.95" },
        { "visible_min_depth_m", "0.01", "0.2" },
        { "dry_max_moisture_pct", "5", "30" },
        { "flood_margin_m", "0.05", "1" },
        { "flood_hysteresis_m", "0", "0.5" },
        { "bank_tolerance_m", "0", "300" },
        { "min_cut_length_m", "5", "200" },
        { "aquifer_zone_length_m", "200", "2000" },
        { "aquifer_capacity_m3_per_ha", "100", "5000" },
        { "aquifer_discharge_per_day", "0.001", "0.05" },
        { "initial_aquifer_level_frac", "0", "1" },
        { "initial_soil_moisture_pct", "0", "60" },
        { "settlement_threshold_frac_per_day", "0.001", "0.05" },
        { "settlement_min_threshold_m3_per_day", "0.01", "100" },
        { "stable_settlement_days", "1", "30" },
        { "max_settlement_days", "30", "1000" },
        { "mud_strip_days", "1", "60" },
        { "moisture_substeps_per_natural_day", "1", "24" },
        { "moisture_lead_steps", "1", "64" },
    };

    public static TheoryData<string, string> JustOutsideRanges() => new()
    {
        { "spring_inflow_m3_per_s", "-0.001" },
        { "spring_inflow_m3_per_s", "2.001" },
        { "summer_inflow_m3_per_s", "-0.001" },
        { "summer_inflow_m3_per_s", "2.001" },
        { "autumn_inflow_m3_per_s", "-0.001" },
        { "autumn_inflow_m3_per_s", "2.001" },
        { "winter_inflow_m3_per_s", "-0.001" },
        { "winter_inflow_m3_per_s", "2.001" },
        { "dry_year_factor", "0.19" },
        { "dry_year_factor", "1" },
        { "wet_year_factor", "1" },
        { "wet_year_factor", "2.51" },
        { "flood_peak_inflow_factor", "0.9" },
        { "flood_peak_inflow_factor", "10.1" },
        { "settlement_manning_n", "0.019" },
        { "settlement_manning_n", "0.061" },
        { "flood_peak_days", "0" },
        { "flood_peak_days", "15" },
        { "flood_peak_days", "3.5" },
        { "lateral_moisture_reach_m", "0.9" },
        { "lateral_moisture_reach_m", "10.1" },
        { "bank_radius_m", "0.9" },
        { "bank_radius_m", "20.1" },
        { "max_transpiration_frac", "-0.01" },
        { "max_transpiration_frac", "0.96" },
        { "visible_min_depth_m", "0.009" },
        { "visible_min_depth_m", "0.21" },
        { "dry_max_moisture_pct", "4.9" },
        { "dry_max_moisture_pct", "30.1" },
        { "flood_margin_m", "0.049" },
        { "flood_margin_m", "1.01" },
        { "flood_hysteresis_m", "-0.01" },
        { "flood_hysteresis_m", "0.51" },
        { "bank_tolerance_m", "-1" },
        { "bank_tolerance_m", "300.1" },
        { "min_cut_length_m", "4.9" },
        { "min_cut_length_m", "200.1" },
        { "aquifer_zone_length_m", "199" },
        { "aquifer_zone_length_m", "2001" },
        { "aquifer_capacity_m3_per_ha", "99" },
        { "aquifer_capacity_m3_per_ha", "5001" },
        { "aquifer_discharge_per_day", "0.0009" },
        { "aquifer_discharge_per_day", "0.051" },
        { "initial_aquifer_level_frac", "-0.01" },
        { "initial_aquifer_level_frac", "1.01" },
        { "initial_soil_moisture_pct", "-0.1" },
        { "initial_soil_moisture_pct", "60.1" },
        { "settlement_threshold_frac_per_day", "0.0009" },
        { "settlement_threshold_frac_per_day", "0.051" },
        { "settlement_min_threshold_m3_per_day", "0.009" },
        { "settlement_min_threshold_m3_per_day", "101" },
        { "stable_settlement_days", "0" },
        { "stable_settlement_days", "31" },
        { "max_settlement_days", "29" },
        { "max_settlement_days", "1001" },
        { "mud_strip_days", "0" },
        { "mud_strip_days", "61" },
        { "moisture_substeps_per_natural_day", "0" },
        { "moisture_substeps_per_natural_day", "25" },
        { "moisture_lead_steps", "0" },
        { "moisture_lead_steps", "65" },
    };

    public static TheoryData<string> Keys() =>
    [
        "spring_inflow_m3_per_s",
        "summer_inflow_m3_per_s",
        "autumn_inflow_m3_per_s",
        "winter_inflow_m3_per_s",
        "dry_year_factor",
        "wet_year_factor",
        "flood_peak_inflow_factor",
        "settlement_manning_n",
        "flood_peak_days",
        "lateral_moisture_reach_m",
        "bank_radius_m",
        "max_transpiration_frac",
        "visible_min_depth_m",
        "dry_max_moisture_pct",
        "flood_margin_m",
        "flood_hysteresis_m",
        "bank_tolerance_m",
        "min_cut_length_m",
        "aquifer_zone_length_m",
        "aquifer_capacity_m3_per_ha",
        "aquifer_discharge_per_day",
        "initial_aquifer_level_frac",
        "initial_soil_moisture_pct",
        "settlement_threshold_frac_per_day",
        "settlement_min_threshold_m3_per_day",
        "stable_settlement_days",
        "max_settlement_days",
        "mud_strip_days",
        "moisture_substeps_per_natural_day",
        "moisture_lead_steps",
    ];

    public static TheoryData<HydrologyParameters> Variations()
    {
        var b = Baseline();
        var other = new Ratio(7, 3);
        return
        [
            b with { Inflow = b.Inflow with { SpringM3PerS = other } },
            b with { Inflow = b.Inflow with { SummerM3PerS = other } },
            b with { Inflow = b.Inflow with { AutumnM3PerS = other } },
            b with { Inflow = b.Inflow with { WinterM3PerS = other } },
            b with { Inflow = b.Inflow with { DryYearFactor = other } },
            b with { Inflow = b.Inflow with { WetYearFactor = other } },
            b with { Flood = b.Flood with { PeakInflowFactor = other } },
            b with { Flood = b.Flood with { PeakDays = 99 } },
            b with { Flood = b.Flood with { MarginM = 99 } },
            b with { Flood = b.Flood with { HysteresisM = 99 } },
            b with { Flood = b.Flood with { BankToleranceM = 99 } },
            b with { Flood = b.Flood with { MudStripDays = 99 } },
            b with { Surface = b.Surface with { VisibleMinDepthM = 99 } },
            b with { Surface = b.Surface with { DryMaxMoisturePct = 99 } },
            b with { Surface = b.Surface with { MinCutLengthM = 99 } },
            b with { Surface = b.Surface with { BankRadiusM = 99 } },
            b with { Surface = b.Surface with { MaxTranspirationFraction = other } },
            b with { Surface = b.Surface with { LateralMoistureReachM = 99 } },
            b with { Aquifer = b.Aquifer with { ZoneLengthM = 99 } },
            b with { Aquifer = b.Aquifer with { CapacityM3PerHa = 99 } },
            b with { Aquifer = b.Aquifer with { DischargePerDay = other } },
            b with { Aquifer = b.Aquifer with { InitialLevelFraction = other } },
            b with { Settlement = b.Settlement with { ManningN = other } },
            b with { Settlement = b.Settlement with { InitialSoilMoisturePct = 99 } },
            b with { Settlement = b.Settlement with { ThresholdFractionPerDay = other } },
            b with { Settlement = b.Settlement with { MinThresholdM3PerDay = other } },
            b with { Settlement = b.Settlement with { StableDays = 99 } },
            b with { Settlement = b.Settlement with { MaxDays = 99 } },
            b with { Moisture = b.Moisture with { SubstepsPerNaturalDay = 99 } },
            b with { Moisture = b.Moisture with { LeadSteps = 99 } },
        ];
    }

    private static HydrologyParameters Baseline() => ParametersOf(DataFolderTests.LoadBaseGame());

    // A value at the edge of one range may break a restriction with another parameter: that one moves too.
    private static (string, string?)[] WithoutConflicts(string key, string written)
    {
        (string, string?)[] changes = [(key, written)];
        return (key, written) switch
        {
            ("flood_margin_m", "0.05") => [.. changes, ("flood_hysteresis_m", "0.01")],
            ("flood_hysteresis_m", "0.5") => [.. changes, ("flood_margin_m", "1")],
            ("stable_settlement_days", "30") => [.. changes, ("max_settlement_days", "31")],
            ("max_settlement_days", "30") => [.. changes, ("stable_settlement_days", "29")],
            _ => changes,
        };
    }

    private static JsonObject Property(string key)
    {
        var schema = JsonNode.Parse(
            File.ReadAllText(Path.Combine(DataFolderTests.Find(), SchemaPath)), documentOptions: Jsonc)!;
        return schema["properties"]![key]!.AsObject();
    }

    private static string HashOf(HydrologyParameters parameters)
    {
        var entry = new ContentEntry<HydrologyParameters>("hydrology", parameters, ContentLoader.BaseOrigin);
        return ContentSet.Create(new Dictionary<string, object>
        {
            ["hydrology"] = new ContentTable<HydrologyParameters>([entry]),
        }).Hash;
    }

    private static HydrologyParameters ParametersOf(ContentSet content)
    {
        var table = Assert.IsAssignableFrom<IContentTable<HydrologyParameters>>(content.Tables[HydrologyBinding.Name]);
        return table.Get(table.IdOf(HydrologyBinding.Name));
    }

    private void AssertOutcome(bool accepted, string key, params (string, string?)[] changes)
    {
        if (accepted)
        {
            Assert.NotNull(Load(changes));
            return;
        }

        AssertRejected(key, changes);
    }

    private void AssertRejected(string key, params (string, string?)[] changes)
    {
        var errors = Assert.Throws<ContentLoadException>(() => Load(changes)).Errors;

        Assert.NotEmpty(errors);
        Assert.All(errors, error => Assert.Equal((HydrologyBinding.DataPath, key), (error.File, error.Key)));
    }

    private ContentSet Load(params (string, string?)[] changes) => Load("15", changes);

    // The base file with the given values changed, or left out when null, next to the data of world time.
    private ContentSet Load(string daysPerSeason, (string Key, string? Written)[] changes)
    {
        var loader = new ContentLoader(
            _folder.FullName, [], [], parameters: [WorldTimeBinding.Parameters, HydrologyBinding.Parameters]);
        Copy(SchemaPath);
        Copy(Path.ChangeExtension(WorldTimeBinding.DataPath, ".schema.json"));

        var time = Read(WorldTimeBinding.DataPath);
        time["days_per_season"] = JsonNode.Parse(daysPerSeason);
        Write(WorldTimeBinding.DataPath, time);

        var data = Read(HydrologyBinding.DataPath);
        foreach (var (key, written) in changes)
        {
            Assert.True(data.Remove(key), key);
            if (written is not null)
            {
                data[key] = JsonNode.Parse(written);
            }
        }

        Write(HydrologyBinding.DataPath, data);
        return loader.Load();
    }

    private static JsonObject Read(string path) =>
        JsonNode.Parse(File.ReadAllText(Path.Combine(DataFolderTests.Find(), path)), documentOptions: Jsonc)!
            .AsObject();

    private void Write(string path, JsonObject values) =>
        File.WriteAllText(Path.Combine(_folder.FullName, path), values.ToJsonString());

    private void Copy(string path)
    {
        var target = Path.Combine(_folder.FullName, path);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Copy(Path.Combine(DataFolderTests.Find(), path), target, overwrite: true);
    }
}
