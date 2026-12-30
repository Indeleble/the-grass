using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.HydraulicWorks;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

/// <summary>Ditch types as content of data/ (hydraulic works, rule 1; CA-25 and CA-40).</summary>
public sealed class DitchTypeBindingTests : IDisposable
{
    private const string Mod = "mod_a";
    private const string Earth = "earth";
    private const string MinWidth = "min_ditch_width_m";
    private const string MaxWidth = "max_ditch_width_m";
    private const string Width = "default_ditch_width_m";
    private const string MinDepth = "min_ditch_depth_m";
    private const string MaxChosenDepth = "max_chosen_ditch_depth_m";
    private const string Depth = "default_ditch_depth_m";
    private const string IntakeDepth = "min_ditch_intake_depth_m";
    private const string MaxDepth = "max_ditch_depth_m";
    private const string Slope = "default_ditch_slope_m_m";
    private const string Radius = "min_ditch_curve_radius_m";

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-ditch-types-");

    public void Dispose() => _folder.Delete(recursive: true);

    [Fact]
    public void BaseData_TheOnlyType_IsEarthWithTheApprovedValues()
    {
        var table = TypesOf(BaseGameContent.Load(DataFolderTests.Find()));

        Assert.Equal(1, table.Count);
        Assert.Equal(
            new DitchType
            {
                MinWidthCm = 20,
                MaxWidthCm = 100,
                WidthCm = 50,
                MinDepthUnits = 2_000,
                MaxChosenDepthUnits = 10_000,
                DepthUnits = 5_000,
                MinIntakeDepthUnits = 500,
                MaxDepthUnits = 15_000,
                DefaultSlope = new Ratio(0, 1),
                MinCurveRadiusMm = 2_000,
            },
            table.Get(table.IdOf(Earth)));
    }

    // The ranges of the specification, just past their ends.
    [Theory]
    [InlineData(MinWidth, 0.19)]
    [InlineData(MaxWidth, 1.01)]
    [InlineData(Width, 0.19)]
    [InlineData(Width, 1.01)]
    [InlineData(MinDepth, 0.19)]
    [InlineData(MaxChosenDepth, 1.01)]
    [InlineData(Depth, 0.19)]
    [InlineData(Depth, 1.01)]
    [InlineData(IntakeDepth, 0.04)]
    [InlineData(IntakeDepth, 0.21)]
    [InlineData(MaxDepth, 0.49)]
    [InlineData(MaxDepth, 3.01)]
    [InlineData(Slope, -0.001)]
    [InlineData(Slope, 0.051)]
    [InlineData(Radius, 1.9)]
    [InlineData(Radius, 51)]
    public void Load_ValueOutOfRange_IsRejectedNamingTheParameter(string key, double value)
    {
        var errors = ErrorsOf(type => type[key] = (decimal)value);

        // The order rules name two keys, so their errors would hide a limit missing from the schema.
        Assert.Contains(errors, error => error.ToString().Contains(key, StringComparison.Ordinal)
            && !error.Reason.Contains("must be at most", StringComparison.Ordinal));
    }

    // With shallow depths no order rule reaches the lower limit of the cap: only the schema holds it.
    [Theory]
    [InlineData(0.5, 0)]
    [InlineData(0.49, 1)]
    public void Load_CapAtItsLowerLimit_IsHeldByTheSchema(double cap, int expectedErrors)
    {
        var errors = ErrorsOf(type =>
        {
            type[MinDepth] = 0.4m;
            type[Depth] = 0.4m;
            type[MaxChosenDepth] = 0.4m;
            type[MaxDepth] = (decimal)cap;
        });

        Assert.Equal(expectedErrors, errors.Count);
        Assert.All(errors, error => Assert.Contains(MaxDepth, error.ToString(), StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(MinWidth)]
    [InlineData(MaxWidth)]
    [InlineData(Width)]
    [InlineData(MinDepth)]
    [InlineData(MaxChosenDepth)]
    [InlineData(Depth)]
    [InlineData(IntakeDepth)]
    [InlineData(MaxDepth)]
    [InlineData(Slope)]
    [InlineData(Radius)]
    public void Load_TypeWithoutAParameter_IsRejectedNamingIt(string key)
    {
        var errors = ErrorsOf(type => type.Remove(key));

        Assert.Contains(errors, error => error.ToString().Contains(key, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(MinWidth, 0.2)]
    [InlineData(Width, 0.2)]
    [InlineData(Width, 1)]
    [InlineData(MaxWidth, 1)]
    [InlineData(MinDepth, 0.2)]
    [InlineData(Depth, 0.2)]
    [InlineData(Depth, 1)]
    [InlineData(MaxChosenDepth, 1)]
    [InlineData(IntakeDepth, 0.05)]
    [InlineData(IntakeDepth, 0.2)]
    [InlineData(MaxDepth, 3)]
    [InlineData(Slope, 0)]
    [InlineData(Slope, 0.05)]
    [InlineData(Radius, 2)]
    [InlineData(Radius, 50)]
    public void Load_ValueAtItsBoundary_Passes(string key, double value)
    {
        var errors = ErrorsOf(type => type[key] = (decimal)value);

        Assert.Empty(errors);
    }

    [Theory]
    [InlineData(MinWidth, 0.51, "min_ditch_width_m = 0.51")]
    [InlineData(MaxWidth, 0.49, "default_ditch_width_m = 0.5")]
    [InlineData(MinDepth, 0.51, "min_ditch_depth_m = 0.51")]
    [InlineData(MaxChosenDepth, 0.49, "default_ditch_depth_m = 0.5")]
    [InlineData(MaxDepth, 0.99, "max_chosen_ditch_depth_m = 1")]
    public void Load_ValuesOutOfOrder_AreRejectedNamingTheTypeAndTheParameter(string key, double value, string named)
    {
        var error = Assert.Single(ErrorsOf(type => type[key] = (decimal)value));

        Assert.Equal(DitchTypeBinding.DataPath, error.File);
        Assert.Contains($"'{Earth}'", error.Reason, StringComparison.Ordinal);
        Assert.Contains(named, error.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Load_ValuesEqualToTheirNeighbours_Pass()
    {
        var errors = ErrorsOf(type =>
        {
            type[MinWidth] = 0.6m;
            type[Width] = 0.6m;
            type[MaxWidth] = 0.6m;
            type[MinDepth] = 0.8m;
            type[Depth] = 0.8m;
            type[MaxChosenDepth] = 0.8m;
            type[MaxDepth] = 0.8m;
        });

        Assert.Empty(errors);
    }

    // A width finer than the grid stores it cannot be rounded in silence.
    [Fact]
    public void Load_WidthFinerThanACentimetre_IsRejectedNamingTheParameter()
    {
        var error = Assert.Single(ErrorsOf(type => type[Width] = 0.505m));

        Assert.Contains(Width, error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void LoadWithMods_ModThatAddsASecondValidType_AddsIt()
    {
        var loaded = LoadWithModType(width: "0.75", depth: "0.5");

        Assert.Empty(loaded.WithError);
        var table = TypesOf(loaded.Content);
        Assert.Equal(2, table.Count);
        Assert.Equal(75, table.Get(table.IdOf("mod_ditch")).WidthCm);
    }

    // CA-25: one wider than a cell, the other deeper than the player may choose.
    [Theory]
    [InlineData("2.5", "0.5", Width)]
    [InlineData("0.75", "0.9", "default_ditch_depth_m = 0.9")]
    public void LoadWithMods_ModTypeThatBreaksARule_LeavesTheModOutNamingTheParameter(
        string width, string depth, string named)
    {
        var loaded = LoadWithModType(width, depth, maxChosenDepth: "0.8");

        var rejected = Assert.Single(loaded.WithError);
        Assert.Equal(Mod, rejected.Origin);
        Assert.Contains(named, rejected.Errors[0].ToString(), StringComparison.Ordinal);
        Assert.Equal(1, TypesOf(loaded.Content).Count);
    }

    [Theory]
    [InlineData(MinWidth, 0.3)]
    [InlineData(MaxWidth, 0.9)]
    [InlineData(Width, 0.75)]
    [InlineData(MinDepth, 0.3)]
    [InlineData(MaxChosenDepth, 0.9)]
    [InlineData(Depth, 0.6)]
    [InlineData(IntakeDepth, 0.1)]
    [InlineData(MaxDepth, 2)]
    [InlineData(Slope, 0.01)]
    [InlineData(Radius, 5)]
    public void ContentHash_AnyValueOfAType_ChangesIt(string key, double value)
    {
        Write(_ => { });
        var before = Loader().Load().Hash;
        Write(type => type[key] = (decimal)value);

        var after = Loader().Load().Hash;

        Assert.NotEqual(before, after);
    }

    private static IContentTable<DitchType> TypesOf(ContentSet content) =>
        (IContentTable<DitchType>)content.Tables[DitchTypeBinding.Name];

    private ContentLoader Loader(IReadOnlyList<SourcedLayer>? mods = null) =>
        new(_folder.FullName, [DitchTypeBinding.Table], [DitchTypeBinding.Validator], mods);

    private LoadedContent LoadWithModType(string width, string depth, string maxChosenDepth = "1")
    {
        Write(_ => { });
        Assert.True(JsoncReader.TryRead(
            "mod_a.jsonc",
            $$"""
            [{ "id": "mod_ditch", "min_ditch_width_m": 0.3, "max_ditch_width_m": 1, "default_ditch_width_m": {{width}},
               "min_ditch_depth_m": 0.3, "max_chosen_ditch_depth_m": {{maxChosenDepth}}, "default_ditch_depth_m": {{depth}},
               "min_ditch_intake_depth_m": 0.1, "max_ditch_depth_m": 2,
               "default_ditch_slope_m_m": 0.01, "min_ditch_curve_radius_m": 5 }]
            """,
            out var document,
            out var fault), fault?.ToString());
        var added = new SourcedChange(
            DitchTypeBinding.Name, LayerOperation.Add, new ContentFile("mod_a.jsonc", document), "/0");

        return Loader([new SourcedLayer(Mod, [added])]).LoadWithMods();
    }

    private List<ContentError> ErrorsOf(Action<JsonObject> editEarth)
    {
        Write(editEarth);
        try
        {
            Loader().Load();
            return [];
        }
        catch (ContentLoadException failure)
        {
            return [.. failure.Errors];
        }
    }

    private void Write(Action<JsonObject> editEarth)
    {
        var source = DataFolderTests.Find();
        var options = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        var path = DitchTypeBinding.DataPath;
        var root = JsonNode.Parse(File.ReadAllText(Path.Combine(source, path)), null, options)!.AsObject();
        editEarth(root[DitchTypeBinding.Name]![0]!.AsObject());

        var target = Path.Combine(_folder.FullName, path);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        var schema = Path.ChangeExtension(path, ".schema.json");
        File.Copy(Path.Combine(source, schema), Path.Combine(_folder.FullName, schema), overwrite: true);
        File.WriteAllText(target, root.ToJsonString());
    }
}
