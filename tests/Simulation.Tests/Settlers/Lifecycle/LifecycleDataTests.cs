using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using TheGrass.Content;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Tests.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Lifecycle;

/// <summary>The life cycle data against its real schema (story ciclo-de-vida-001, CA-01).</summary>
public sealed class LifecycleDataTests : IDisposable
{
    private const string SchemaPath = "settlers/lifecycle/lifecycle.schema.json";

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-lifecycle-");

    public void Dispose() => _folder.Delete(recursive: true);

    [Fact]
    public void BaseData_Stages_AreTheFiveWithTheirWorkCapacity()
    {
        var stages = Base()["stages"]!.AsArray().Select(stage => stage!.AsObject()).ToList();

        Assert.Equal(
            ["childhood", "adolescence", "adulthood", "maturity", "old_age"],
            stages.Select(stage => stage["id"]!.GetValue<string>()));
        Assert.Equal([0m, 0.7m, 1m, 1m, 1m], stages.Select(stage => stage["work_capacity"]!.GetValue<decimal>()));
    }

    [Fact]
    public void BaseData_MortalityByAge_HasThePointsOfF2()
    {
        decimal[][] expected =
        [
            [0, 0.030m], [1, 0.010m], [5, 0.004m], [14, 0.002m], [30, 0.003m], [45, 0.008m],
            [55, 0.025m], [65, 0.070m], [75, 0.180m], [85, 0.400m], [100, 1.000m],
        ];

        Assert.Equal(expected, Pairs("mortality_by_age", "age_years", "rate_per_year"));
    }

    [Fact]
    public void BaseData_FemaleFertilityByAge_HasThePointsOfF5()
    {
        decimal[][] expected = [[16, 0], [18, 1], [35, 1], [45, 0]];

        Assert.Equal(expected, Pairs("female_fertility_by_age", "age_years", "fertility"));
    }

    [Fact]
    public void BaseData_MaleFertilityByAge_HasTheApprovedPoints()
    {
        decimal[][] expected = [[16, 0], [18, 1], [50, 1], [65, 0]];

        Assert.Equal(expected, Pairs("male_fertility_by_age", "age_years", "fertility"));
    }

    [Fact]
    public void BaseData_SexAndOrientation_HaveTheApprovedValues()
    {
        var data = Base();

        Assert.Equal(0.5m, data["female_probability"]!.GetValue<decimal>());
        var weights = data["orientation_weights"]!.AsObject();
        Assert.Equal(
            [("heterosexual", 90m), ("homosexual", 5m), ("bisexual", 5m)],
            weights.Select(weight => (weight.Key, weight.Value!.GetValue<decimal>())));
    }

    [Fact]
    public void BaseData_FunerarySpecies_HasAtLeastOne()
    {
        Assert.NotEmpty(Base()["funerary_species"]!.AsArray());
    }

    // The table «Valores» of the specification: every one with its proposed value.
    [Theory]
    [InlineData("childhood_end_age_years", 14)]
    [InlineData("adolescence_end_age_years", 17)]
    [InlineData("health_reference_points", 50)]
    [InlineData("health_risk_slope", 1)]
    [InlineData("health_factor_min", 0.5)]
    [InlineData("health_factor_max", 2)]
    [InlineData("deprivation_risk_factor", 3)]
    [InlineData("pair_formation_rate_per_year", 0.6)]
    [InlineData("pair_min_age_years", 17)]
    [InlineData("pair_max_age_gap_years", 15)]
    [InlineData("widowhood_wait_years", 1)]
    [InlineData("conception_rate_per_year", 0.45)]
    [InlineData("gestation_natural_days", 274)]
    [InlineData("postpartum_wait_years", 0.5)]
    [InlineData("funerary_min_viability", 0.5)]
    public void BaseData_Parameter_HasItsProposedValue(string name, double expected)
    {
        Assert.Equal((decimal)expected, Base()[name]!.GetValue<decimal>());
    }

    // The maturity and old age start are of attributes: they are not written here.
    [Fact]
    public void BaseData_DoesNotDeclareTheStartOfMaturityNorOldAge()
    {
        var data = Base();

        Assert.False(data.ContainsKey("maturity_start_age_years"));
        Assert.False(data.ContainsKey("old_age_start_age_years"));
        Assert.DoesNotContain(
            data["stages"]!.AsArray(), stage => stage!.AsObject().ContainsKey("start_age_years"));
    }

    [Fact]
    public void BaseData_LoadedWithItsBinding_PassesItsSchema()
    {
        var content = LoadBase();

        Assert.True(content.Tables.ContainsKey(LifecycleDataBindings.Name));
    }

    // A real out of its range, a pair of a list and a weight: one of each type.
    [Theory]
    [InlineData("pair_formation_rate_per_year", "6")]
    [InlineData("female_probability", "1.1")]
    [InlineData("female_probability", "-0.1")]
    [InlineData("gestation_natural_days", "199")]
    [InlineData("gestation_natural_days", "301")]
    public void Load_RealOutOfItsRange_IsRejectedByName(string name, string written)
    {
        var data = Base();
        data[name] = JsonNode.Parse(written);

        AssertRejected(data, name);
    }

    [Fact]
    public void Load_PairOfAListOutOfItsRange_IsRejectedByName()
    {
        var data = Base();
        data["mortality_by_age"]![0]!["rate_per_year"] = 6;

        AssertRejected(data, "rate_per_year");
    }

    [Fact]
    public void Load_FertilityOutOfZeroToOne_IsRejectedByName()
    {
        var data = Base();
        data["male_fertility_by_age"]![1]!["fertility"] = 1.5;

        AssertRejected(data, "fertility");
    }

    [Fact]
    public void Load_NegativeOrientationWeight_IsRejectedByName()
    {
        var data = Base();
        data["orientation_weights"]!["bisexual"] = -1;

        AssertRejected(data, "bisexual");
    }

    [Fact]
    public void Load_ValueAtTheLimitOfItsRange_IsAccepted()
    {
        var data = Base();
        data["female_probability"] = 1;
        data["orientation_weights"]!["homosexual"] = 0;

        Assert.NotNull(LoadWritten(data));
    }

    [Fact]
    public void Load_TwiceTheSameData_GivesTheSameContentHash()
    {
        Assert.Equal(LoadBase().Hash, LoadBase().Hash);
    }

    private static ContentSet LoadBase() => DataFolderTests.LoadBaseGame();

    private static decimal[][] Pairs(string list, string first, string second) =>
        [.. Base()[list]!.AsArray().Select(pair => new[]
        {
            pair![first]!.GetValue<decimal>(),
            pair[second]!.GetValue<decimal>(),
        })];

    private static JsonObject Base()
    {
        var relative = LifecycleDataBindings.DataPath;
        var text = File.ReadAllText(Path.Combine(DataFolderTests.Find(), relative));
        Assert.True(JsoncReader.TryRead(relative, text, out var document, out var error), error?.ToString());
        return document.Root!.AsObject();
    }

    private ContentSet LoadWritten(JsonObject data)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PathOf(SchemaPath))!);
        File.Copy(Path.Combine(DataFolderTests.Find(), SchemaPath), PathOf(SchemaPath), overwrite: true);
        File.WriteAllText(PathOf(LifecycleDataBindings.DataPath), data.ToJsonString());
        LifecycleDataBindings.CopyCitedTables(_folder.FullName);
        return new ContentLoader(
            _folder.FullName, LifecycleDataBindings.CitedTables, [], parameters: [LifecycleDataBindings.Lifecycle]).Load();
    }

    private void AssertRejected(JsonObject data, string name)
    {
        var failure = Assert.Throws<ContentLoadException>(() => LoadWritten(data));

        Assert.Contains(failure.Errors, error => error.Key.Contains(name, StringComparison.Ordinal));
        Assert.All(failure.Errors, error => Assert.Equal(LifecycleDataBindings.DataPath, error.File));
    }

    private string PathOf(string relative) => Path.Combine(_folder.FullName, relative);
}
