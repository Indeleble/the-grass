using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.MapGeneration;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

/// <summary>Written data against the real schema of the substrate catalogue (generacion-del-mapa 001).</summary>
public sealed class SubstrateDataTests : IDisposable
{
    private const string SchemaPath = "world/substrates/substrates.schema.json";
    private const string Mod = "granite_mod";

    private const string Type = "type";
    private const string Infiltration = "infiltration_k_mm_per_day";
    private const string Retention = "retention_mm_per_m";
    private const string Percolation = "percolation_k_mm_per_day";
    private const string Lateral = "lateral_k_mm_per_day";
    private const string FieldCapacity = "field_capacity_pct";
    private const string BatterAngle = "max_batter_angle_deg";

    private const int MaxSubstrates = 256;

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-substrates-");

    public void Dispose() => _folder.Delete(recursive: true);

    // The values of mundo/suelo, "Parámetros".
    [Theory]
    [InlineData("rock", SubstrateType.Rock, "1", "5", "0.5", "0", 90)]
    [InlineData("gravel", SubstrateType.Soil, "500", "40", "20", "10", 35)]
    [InlineData("sand", SubstrateType.Soil, "300", "60", "15", "10", 30)]
    [InlineData("silt", SubstrateType.Soil, "50", "180", "5", "10", 25)]
    [InlineData("clay", SubstrateType.Soil, "10", "200", "1", "5", 40)]
    public void BaseData_Substrate_HasTheApprovedValues(
        string id, SubstrateType type, string infiltration, string retention, string percolation, string lateral,
        double batterAngle)
    {
        var table = TableOf(DataFolderTests.LoadBaseGame());

        var substrate = table.Get(table.IdOf(id));

        Assert.Equal(
            new Substrate
            {
                Type = type,
                InfiltrationMmPerDay = RatioOf(infiltration),
                RetentionMmPerM = RatioOf(retention),
                PercolationMmPerDay = RatioOf(percolation),
                LateralMmPerDay = RatioOf(lateral),
                FieldCapacityPct = new Ratio(50, 1),
                MaxBatterAngleDeg = batterAngle,
            },
            substrate);
    }

    [Fact]
    public void BaseData_Catalogue_HasTheFiveSubstratesOfTheProject()
    {
        var table = TableOf(DataFolderTests.LoadBaseGame());

        Assert.Equal(5, Assert.IsType<ContentTable<Substrate>>(table).Count);
    }

    [Fact]
    public void Binding_Names_AreTheEnglishOnes()
    {
        Assert.Equal("substrates", SubstrateBinding.Name);
        Assert.Equal("world/substrates/substrates.jsonc", SubstrateBinding.DataPath);
    }

    // CA-11m
    [Theory]
    [InlineData(Type)]
    [InlineData(Infiltration)]
    [InlineData(Retention)]
    [InlineData(Percolation)]
    [InlineData(Lateral)]
    [InlineData(FieldCapacity)]
    [InlineData(BatterAngle)]
    public void Load_SubstrateWithoutAProperty_IsRejectedNamingBoth(string property)
    {
        var fields = Fields();
        fields.Remove(property);

        AssertRejected(Entry("marl", fields), $"substrates.marl.{property}");
    }

    // The safe ranges of mundo/suelo, "Parámetros".
    [Theory]
    [InlineData(Infiltration, "0.999")]
    [InlineData(Infiltration, "1000.001")]
    [InlineData(Retention, "4.999")]
    [InlineData(Retention, "300.001")]
    [InlineData(Percolation, "0.099")]
    [InlineData(Percolation, "200.001")]
    [InlineData(Lateral, "-0.001")]
    [InlineData(Lateral, "50.001")]
    [InlineData(FieldCapacity, "19.999")]
    [InlineData(FieldCapacity, "90.001")]
    [InlineData(BatterAngle, "9.999")]
    [InlineData(BatterAngle, "90.001")]
    [InlineData(Type, "\"mud\"")]
    [InlineData(Type, "\"Rock\"")]
    [InlineData(Infiltration, "\"50\"")]
    public void Load_PropertyOutsideItsSafeRange_IsRejectedNamingBoth(string property, string written)
    {
        var fields = Fields();
        fields[property] = written;

        AssertRejected(Entry("marl", fields), $"substrates.marl.{property}");
    }

    [Theory]
    [InlineData(Infiltration, "1")]
    [InlineData(Infiltration, "1000")]
    [InlineData(Retention, "5")]
    [InlineData(Retention, "300")]
    [InlineData(Percolation, "0.1")]
    [InlineData(Percolation, "200")]
    [InlineData(Lateral, "0")]
    [InlineData(Lateral, "50")]
    [InlineData(FieldCapacity, "20")]
    [InlineData(FieldCapacity, "90")]
    [InlineData(BatterAngle, "10")]
    [InlineData(BatterAngle, "90")]
    public void Load_PropertyAtItsLimits_IsAccepted(string property, string written)
    {
        var fields = Fields();
        fields[property] = written;

        Assert.NotNull(TableOf(Load(Entry("marl", fields))));
    }

    [Fact]
    public void Load_UnknownProperty_IsRejected()
    {
        var fields = Fields();
        fields["porosity_pct"] = "30";

        AssertRejected(Entry("marl", fields), "substrates.marl.porosity_pct");
    }

    // CA-11k: the type says what a substrate is, whatever its name.
    [Theory]
    [InlineData("granite", "rock", true)]
    [InlineData("marl", "soil", false)]
    [InlineData("rock", "soil", false)]
    [InlineData("clay", "rock", true)]
    public void Load_SubstrateOfAnyName_IsRockOnlyByItsType(string id, string type, bool isRock)
    {
        var fields = Fields();
        fields[Type] = $"\"{type}\"";

        var table = TableOf(Load(Entry(id, fields)));

        Assert.Equal(isRock, table.Get(table.IdOf(id)).IsRock);
    }

    [Fact]
    public void Load_AsManySubstratesAsTheLimit_IsAccepted()
    {
        var table = TableOf(Load(Entries(MaxSubstrates)));

        Assert.Equal(MaxSubstrates, Assert.IsType<ContentTable<Substrate>>(table).Count);
    }

    [Fact]
    public void Load_OneSubstrateOverTheLimit_Fails()
    {
        AssertRejected(string.Join(",", Entries(MaxSubstrates + 1)), "substrates");
    }

    [Fact]
    public void LoadWithMods_ASubstrateOfAMod_JoinsTheCatalogue()
    {
        Write(string.Join(",", Entries(1)));

        var loaded = Loader(ModAdding(Entry("granite", Fields(type: "rock")))).LoadWithMods();

        Assert.Empty(loaded.WithError);
        var table = TableOf(loaded.Content);
        Assert.True(table.Get(table.IdOf("granite")).IsRock);
    }

    // 256 at most, mods included.
    [Fact]
    public void LoadWithMods_AModThatGoesOverTheLimit_IsLeftOut()
    {
        Write(string.Join(",", Entries(MaxSubstrates)));

        var loaded = Loader(ModAdding(Entry("granite", Fields()))).LoadWithMods();

        Assert.Equal([Mod], loaded.WithError.Select(layer => layer.Origin));
        Assert.Equal(MaxSubstrates, Assert.IsType<ContentTable<Substrate>>(TableOf(loaded.Content)).Count);
    }

    [Theory]
    [InlineData(Type, "\"rock\"")]
    [InlineData(Infiltration, "51")]
    [InlineData(Retention, "181")]
    [InlineData(Percolation, "6")]
    [InlineData(Lateral, "11")]
    [InlineData(FieldCapacity, "51")]
    [InlineData(BatterAngle, "26")]
    public void ContentHash_AnyChangedProperty_Differs(string property, string written)
    {
        var before = Load(Entry("silt", Fields())).Hash;
        var fields = Fields();
        fields[property] = written;

        Assert.NotEqual(before, Load(Entry("silt", fields)).Hash);
    }

    private static Dictionary<string, string> Fields(string type = "soil") => new(StringComparer.Ordinal)
    {
        [Type] = $"\"{type}\"",
        [Infiltration] = "50",
        [Retention] = "180",
        [Percolation] = "5",
        [Lateral] = "10",
        [FieldCapacity] = "50",
        [BatterAngle] = "25",
    };

    private static string Entry(string id, Dictionary<string, string> fields) =>
        $"{{ \"id\": \"{id}\", {string.Join(", ", fields.Select(field => $"\"{field.Key}\": {field.Value}"))} }}";

    private static string[] Entries(int count) =>
        Enumerable.Range(0, count).Select(index => Entry($"substrate_{index}", Fields())).ToArray();

    private static Ratio RatioOf(string written) =>
        written == "0.5" ? new Ratio(1, 2) : new Ratio(long.Parse(written, CultureInfo.InvariantCulture), 1);

    private static IContentTable<Substrate> TableOf(ContentSet content) =>
        Assert.IsAssignableFrom<IContentTable<Substrate>>(content.Tables[SubstrateBinding.Name]);

    private static SourcedLayer ModAdding(string entry)
    {
        var file = $"{Mod}.jsonc";
        Assert.True(JsoncReader.TryRead(file, entry, out var document, out var error), error?.ToString());
        return new SourcedLayer(
            Mod, [new SourcedChange(SubstrateBinding.Name, LayerOperation.Add, new ContentFile(file, document), string.Empty)]);
    }

    private void AssertRejected(string entries, string key)
    {
        var errors = Assert.Throws<ContentLoadException>(() => Load(entries)).Errors;

        Assert.NotEmpty(errors);
        Assert.All(errors, error => Assert.Equal((SubstrateBinding.DataPath, key), (error.File, error.Key)));
    }

    private ContentSet Load(params string[] entries)
    {
        Write(string.Join(",\n", entries));
        return Loader().Load();
    }

    private ContentLoader Loader(params SourcedLayer[] mods) =>
        new(_folder.FullName, [SubstrateBinding.Table], [], mods);

    private void Write(string entries)
    {
        var data = Path.Combine(_folder.FullName, SubstrateBinding.DataPath);
        Directory.CreateDirectory(Path.GetDirectoryName(data)!);
        File.Copy(
            Path.Combine(DataFolderTests.Find(), SchemaPath), Path.Combine(_folder.FullName, SchemaPath), overwrite: true);
        File.WriteAllText(
            data,
            $$"""{ "$schema": "substrates.schema.json", "schema_version": 1, "substrates": [{{entries}}] }""");
    }
}
