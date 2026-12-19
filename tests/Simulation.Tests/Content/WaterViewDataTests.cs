using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

/// <summary>The parameters of the drawn water, written as data (render-del-terreno-y-camara 025).</summary>
public sealed class WaterViewDataTests : IDisposable
{
    private const string Schema = "game/water_view/water_view.schema.json";

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-water-view-");

    public void Dispose() => _folder.Delete(recursive: true);

    // CA-H025-1
    [Fact]
    public void BaseData_WaterView_HasTheStartingValues()
    {
        var view = BaseGameContent.WaterView(BaseGameContent.LoadWithPresentation(DataFolderTests.Find()));

        Assert.Equal(
            new WaterViewParameters(
                new TerrainColour(0x6f, 0x9a, 0xa0), new TerrainColour(0x12, 0x33, 0x3d), 1.5, 0.45, 0.9, 0.05, 2.8),
            view.Parameters);
    }

    // The cap of D123 for the refresh and the surface; it is a decision of the design, not a datum of the water.
    private const decimal RefreshAndSurfaceCapMs = 1.2m;

    // CA-HID046-7
    [Fact]
    public void BaseData_SolverBudget_PlusTheRefreshCap_FitsTheBudgetOfTheWater()
    {
        var loaded = BaseGameContent.LoadWithPresentation(DataFolderTests.Find());
        var solverMs = BaseGameContent.WaterView(loaded).Parameters.SolverGpuBudgetMsPerFrame;
        var waterMs = ((IContentTable<WaterCoreParameters>)loaded.Content.Tables[WaterCoreBinding.Name])
            .Get(((IContentTable<WaterCoreParameters>)loaded.Content.Tables[WaterCoreBinding.Name])
                .IdOf(WaterCoreBinding.Name)).GpuBudgetMsPerFrame;

        // Decimal, so that 2.8 + 1.2 is exactly 4 and not a nearby binary value.
        var total = Ratio.ParseDecimal(((decimal)solverMs + RefreshAndSurfaceCapMs).ToString(CultureInfo.InvariantCulture));

        Assert.True(total <= waterMs, $"{total} ms is over the {waterMs} ms of the water");
    }

    // CA-HID046-7: absent or not positive, rejected naming the key.
    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    public void Load_SolverBudgetNotPositive_IsRejectedNamingIt(string written)
    {
        var error = Assert.Single(Assert.Throws<ContentLoadException>(
            () => LoaderOf("solver_gpu_budget_ms_per_frame", written).LoadWithMods()).Errors);

        Assert.Equal("solver_gpu_budget_ms_per_frame", error.Key.Split('.', '/').Last());
    }

    // CA-HID046-7
    [Fact]
    public void Load_SolverBudgetAbsent_IsRejectedNamingIt()
    {
        var loader = LoaderOf("edge_fade_depth_m", "0.05");
        var path = Path.Combine(_folder.FullName, WaterViewBinding.DataPath);
        File.WriteAllText(path, File.ReadAllText(path).Replace("\"solver_gpu_budget_ms_per_frame\": 2.8,", "", StringComparison.Ordinal));

        var errors = Assert.Throws<ContentLoadException>(() => loader.LoadWithMods()).Errors;

        Assert.Contains(errors, error => error.Reason.Contains("solver_gpu_budget_ms_per_frame", StringComparison.Ordinal)
            || error.Key.EndsWith("solver_gpu_budget_ms_per_frame", StringComparison.Ordinal));
    }

    // CA-H025-2
    [Theory]
    [InlineData(0.05)]
    [InlineData(0.12)]
    public void WaterView_VisibleMinDepth_IsTheOneOfHydrology(double depthM)
    {
        CopyBaseData();
        Replace(
            HydrologyBinding.DataPath,
            "\"visible_min_depth_m\": 0.05",
            "\"visible_min_depth_m\": " + depthM.ToString(CultureInfo.InvariantCulture));

        var view = BaseGameContent.WaterView(BaseGameContent.LoadWithPresentation(_folder.FullName));

        Assert.Equal(depthM, view.VisibleMinDepthM);
    }

    // CA-H025-2: one owner.
    [Fact]
    public void BaseData_VisibleMinDepth_IsWrittenOnlyInHydrology()
    {
        var root = DataFolderTests.Find();
        _ = BaseGameContent.WaterView(BaseGameContent.LoadWithPresentation(root));

        var files = Directory.EnumerateFiles(root, "*.jsonc", SearchOption.AllDirectories)
            .Where(file => File.ReadAllText(file).Contains("\"visible_min_depth_m\":", StringComparison.Ordinal))
            .Select(file => Path.GetRelativePath(root, file).Replace('\\', '/'));

        Assert.Equal([HydrologyBinding.DataPath], files);
    }

    // CA-H025-3, with the boundaries on the wrong side.
    [Theory]
    [InlineData("shallow_colour", "\"#6f9aa\"")]
    [InlineData("shallow_colour", "\"6f9aa0\"")]
    [InlineData("deep_colour", "\"blue\"")]
    [InlineData("deep_colour", "\"#12333g\"")]
    [InlineData("shallow_opacity", "-0.01")]
    [InlineData("shallow_opacity", "1.01")]
    [InlineData("deep_opacity", "-0.01")]
    [InlineData("deep_opacity", "1.01")]
    [InlineData("edge_fade_depth_m", "0")]
    [InlineData("edge_fade_depth_m", "-0.05")]
    [InlineData("deep_colour_depth_m", "0.2")]
    [InlineData("deep_colour_depth_m", "0")]
    public void Load_InvalidField_IsRejectedNamingIt(string field, string written)
    {
        var loader = LoaderOf(field, written);

        var error = Assert.Single(Assert.Throws<ContentLoadException>(() => loader.LoadWithMods()).Errors);

        Assert.Equal(field, error.Key.Split('.', '/').Last());
    }

    // CA-H025-3, with the boundaries on the right side.
    [Theory]
    [InlineData("shallow_opacity", "0")]
    [InlineData("shallow_opacity", "1")]
    [InlineData("deep_opacity", "0")]
    [InlineData("deep_opacity", "1")]
    [InlineData("edge_fade_depth_m", "0.001")]
    [InlineData("deep_colour_depth_m", "0.201")]
    public void Load_FieldAtItsLimit_IsAccepted(string field, string written)
    {
        var loaded = LoaderOf(field, written).LoadWithMods();

        Assert.Contains(WaterViewBinding.Name, loaded.Presentation.Tables.Keys);
    }

    // CA-H025-4
    [Fact]
    public void BaseData_WaterView_IsPresentationData()
    {
        var loaded = BaseGameContent.LoadWithPresentation(DataFolderTests.Find());

        Assert.DoesNotContain(WaterViewBinding.Name, loaded.Content.Tables.Keys);
        Assert.Contains(WaterViewBinding.Name, loaded.Presentation.Tables.Keys);
    }

    // CA-H025-4
    [Fact]
    public void WaterView_OtherValues_LeaveTheHashOfTheContentAsItWas()
    {
        CopyBaseData();
        var loaded = BaseGameContent.LoadWithPresentation(_folder.FullName);
        _ = BaseGameContent.WaterView(loaded);
        var before = loaded.Content.Hash;

        Replace(WaterViewBinding.DataPath, "#6f9aa0", "#ff0000");

        Assert.Equal(before, BaseGameContent.Load(_folder.FullName).Hash);
    }

    private ContentLoader LoaderOf(string field, string written)
    {
        var loader = new ContentLoader(_folder.FullName, [WaterViewBinding.Table], []);
        Write(field, written);
        return loader;
    }

    private void Write(string field, string written)
    {
        var values = new Dictionary<string, string>
        {
            ["shallow_colour"] = "\"#6f9aa0\"",
            ["deep_colour"] = "\"#12333d\"",
            ["deep_colour_depth_m"] = "1.5",
            ["shallow_opacity"] = "0.45",
            ["deep_opacity"] = "0.9",
            ["edge_fade_depth_m"] = "0.05",
            ["solver_gpu_budget_ms_per_frame"] = "2.8",
        };
        values[field] = written;
        var fields = string.Join(",", values.Select(pair => $"\"{pair.Key}\": {pair.Value}"));
        Copy(DataFolderTests.Find(), Schema);
        File.WriteAllText(
            Path.Combine(_folder.FullName, WaterViewBinding.DataPath),
            $$"""
            {
              "$schema": "water_view.schema.json",
              "schema_version": 1,
              "water_view": [ { "id": "default", {{fields}} } ]
            }
            """);
    }

    private void CopyBaseData()
    {
        var root = DataFolderTests.Find();
        foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            Copy(root, Path.GetRelativePath(root, file));
        }
    }

    private void Copy(string root, string relative)
    {
        var target = Path.Combine(_folder.FullName, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Copy(Path.Combine(root, relative), target, overwrite: true);
    }

    private void Replace(string relative, string before, string after)
    {
        var path = Path.Combine(_folder.FullName, relative);
        var text = File.ReadAllText(path);
        Assert.Contains(before, text, StringComparison.Ordinal);
        File.WriteAllText(path, text.Replace(before, after, StringComparison.Ordinal));
    }
}
