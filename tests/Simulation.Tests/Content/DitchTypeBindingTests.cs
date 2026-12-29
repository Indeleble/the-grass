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
    private const string Width = "ditch_width_m";
    private const string Radius = "min_ditch_curve_radius_m";

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-ditch-types-");

    public void Dispose() => _folder.Delete(recursive: true);

    [Theory]
    [InlineData("narrow", 50)]
    [InlineData("wide", 100)]
    public void BaseData_Type_HasTheApprovedValues(string id, int widthCm)
    {
        var table = TypesOf(BaseGameContent.Load(DataFolderTests.Find()));

        Assert.Equal(
            new DitchType
            {
                WidthCm = widthCm,
                DepthUnits = 3_000,
                MaxDepthUnits = 12_000,
                DefaultSlope = new Ratio(3, 1_000),
                MinCurveRadiusMm = 2_000,
            },
            table.Get(table.IdOf(id)));
    }

    [Theory]
    [InlineData(Width, 1.01)]
    [InlineData(Width, 2.5)]
    [InlineData(Width, 0.49)]
    [InlineData(Radius, 1.9)]
    [InlineData(Radius, 51)]
    public void Load_ValueOutOfRange_IsRejectedNamingTheParameter(string key, double value)
    {
        var errors = ErrorsOf(narrow => narrow[key] = (decimal)value);

        Assert.Contains(errors, error => error.ToString().Contains(key, StringComparison.Ordinal));
    }

    [Fact]
    public void Load_TypeWithoutRadius_IsRejectedNamingTheParameter()
    {
        var errors = ErrorsOf(narrow => narrow.Remove(Radius));

        Assert.Contains(errors, error => error.ToString().Contains(Radius, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(Width, 0.5)]
    [InlineData(Width, 1)]
    [InlineData(Radius, 2)]
    [InlineData(Radius, 50)]
    public void Load_ValueAtItsBoundary_Passes(string key, double value)
    {
        var errors = ErrorsOf(narrow => narrow[key] = (decimal)value);

        Assert.Empty(errors);
    }

    [Fact]
    public void Load_DepthEqualToItsMaximum_Passes()
    {
        var errors = ErrorsOf(narrow =>
        {
            narrow["ditch_depth_m"] = 0.8m;
            narrow["max_ditch_depth_m"] = 0.8m;
        });

        Assert.Empty(errors);
    }

    [Fact]
    public void Load_DepthAboveItsMaximum_IsRejectedNamingTheType()
    {
        var error = Assert.Single(ErrorsOf(narrow =>
        {
            narrow["ditch_depth_m"] = 0.81m;
            narrow["max_ditch_depth_m"] = 0.8m;
        }));

        Assert.Equal(DitchTypeBinding.DataPath, error.File);
        Assert.Contains("'narrow'", error.Reason, StringComparison.Ordinal);
        Assert.Contains("ditch_depth_m = 0.81", error.Reason, StringComparison.Ordinal);
    }

    // A width finer than the grid stores it cannot be rounded in silence.
    [Fact]
    public void Load_WidthFinerThanACentimetre_IsRejectedNamingTheParameter()
    {
        var error = Assert.Single(ErrorsOf(narrow => narrow[Width] = 0.505m));

        Assert.Contains(Width, error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void LoadWithMods_ModThatAddsATypeInRange_AddsIt()
    {
        var loaded = LoadWithModType(width: "0.75", depth: "0.5");

        Assert.Empty(loaded.WithError);
        var table = TypesOf(loaded.Content);
        Assert.Equal(75, table.Get(table.IdOf("mod_ditch")).WidthCm);
    }

    // CA-25: one wider than a cell, the other deeper than its own maximum.
    [Theory]
    [InlineData("2.5", "0.5", "2", Width)]
    [InlineData("0.75", "0.9", "0.8", "ditch_depth_m = 0.9")]
    public void LoadWithMods_ModTypeThatBreaksARule_LeavesTheModOutNamingTheParameter(
        string width, string depth, string maxDepth, string named)
    {
        var loaded = LoadWithModType(width, depth, maxDepth);

        var rejected = Assert.Single(loaded.WithError);
        Assert.Equal(Mod, rejected.Origin);
        Assert.Contains(named, Assert.Single(rejected.Errors).ToString(), StringComparison.Ordinal);
        Assert.Equal(2, TypesOf(loaded.Content).Count);
    }

    [Theory]
    [InlineData(Width, 0.75)]
    [InlineData("ditch_depth_m", 0.5)]
    [InlineData("max_ditch_depth_m", 2)]
    [InlineData("default_ditch_slope_m_m", 0.01)]
    [InlineData(Radius, 5)]
    public void ContentHash_AnyValueOfAType_ChangesIt(string key, double value)
    {
        Write(_ => { });
        var before = Loader().Load().Hash;
        Write(narrow => narrow[key] = (decimal)value);

        var after = Loader().Load().Hash;

        Assert.NotEqual(before, after);
    }

    private static IContentTable<DitchType> TypesOf(ContentSet content) =>
        (IContentTable<DitchType>)content.Tables[DitchTypeBinding.Name];

    private ContentLoader Loader(IReadOnlyList<SourcedLayer>? mods = null) =>
        new(_folder.FullName, [DitchTypeBinding.Table], [DitchTypeBinding.Validator], mods);

    private LoadedContent LoadWithModType(string width, string depth, string maxDepth = "2")
    {
        Write(_ => { });
        Assert.True(JsoncReader.TryRead(
            "mod_a.jsonc",
            $$"""
            [{ "id": "mod_ditch", "ditch_width_m": {{width}}, "ditch_depth_m": {{depth}}, "max_ditch_depth_m": {{maxDepth}},
               "default_ditch_slope_m_m": 0.01, "min_ditch_curve_radius_m": 5 }]
            """,
            out var document,
            out var fault), fault?.ToString());
        var added = new SourcedChange(
            DitchTypeBinding.Name, LayerOperation.Add, new ContentFile("mod_a.jsonc", document), "/0");

        return Loader([new SourcedLayer(Mod, [added])]).LoadWithMods();
    }

    private List<ContentError> ErrorsOf(Action<JsonObject> editNarrow)
    {
        Write(editNarrow);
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

    private void Write(Action<JsonObject> editNarrow)
    {
        var source = DataFolderTests.Find();
        var options = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        var path = DitchTypeBinding.DataPath;
        var root = JsonNode.Parse(File.ReadAllText(Path.Combine(source, path)), null, options)!.AsObject();
        editNarrow(root[DitchTypeBinding.Name]![0]!.AsObject());

        var target = Path.Combine(_folder.FullName, path);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        var schema = Path.ChangeExtension(path, ".schema.json");
        File.Copy(Path.Combine(source, schema), Path.Combine(_folder.FullName, schema), overwrite: true);
        File.WriteAllText(target, root.ToJsonString());
    }
}
