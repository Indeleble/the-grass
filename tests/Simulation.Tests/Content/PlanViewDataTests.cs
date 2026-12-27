using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using TheGrass.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

/// <summary>The look of the drawn plan and of the orbit mark, written as data (story 107, TD-519).</summary>
public sealed class PlanViewDataTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-plan-view-");

    public void Dispose() => _folder.Delete(recursive: true);

    [Fact]
    public void BaseData_PlanView_HasTheStartingValues()
    {
        var drawing = BaseGameContent.DrawingTool(BaseGameContent.LoadWithPresentation(DataFolderTests.Find()));

        Assert.Equal(
            new PlanViewParameters(
                UnknownColour: new TerrainColour(0xcc, 0xcc, 0xcc),
                BuildableColour: new TerrainColour(0x59, 0xa6, 0xf2),
                AdjustedColour: new TerrainColour(0xfa, 0xbf, 0x33),
                NotBuildableColour: new TerrainColour(0xe6, 0x40, 0x4c),
                ChangingColour: new TerrainColour(0xb3, 0x73, 0xf2),
                PlanOpacity: 0.85,
                BorderShade: 0.45,
                PatternShade: 0.55,
                PatternTileM: 1,
                GhostBorderOpacity: 0.35,
                PendingOpacityFactor: 0.45,
                LabelLiftM: 3,
                LabelPixelSizeRatio: 0.0005,
                LabelFontSizePx: 48,
                LabelOutlinePx: 12,
                OrbitMarkColour: new TerrainColour(0xff, 0xd9, 0x33),
                OrbitMarkOpacity: 0.9,
                OrbitMarkRadiusPx: 24,
                OrbitMarkThicknessRatio: 0.2,
                DashLengthM: 0.5,
                DashGapM: 0.25,
                PatternMinTilePx: 12),
            drawing.PlanView);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(64)]
    public void Load_PatternMinTilePxAtAnEndOfItsRange_IsTaken(int written)
    {
        CopyWithPlanView(view => view["pattern_min_tile_px"] = written);

        var drawing = BaseGameContent.DrawingTool(BaseGameContent.LoadWithPresentation(_folder.FullName));

        Assert.Equal(written, drawing.PlanView.PatternMinTilePx);
    }

    [Fact]
    public void Load_MissingPatternMinTilePx_IsRejectedNamingIt()
    {
        CopyWithPlanView(view => view.Remove("pattern_min_tile_px"));

        AssertRejectedNaming("pattern_min_tile_px");
    }

    [Theory]
    [InlineData("pending_opacity_factor", "0")]
    [InlineData("pending_opacity_factor", "1.01")]
    [InlineData("unknown_colour", "\"grey\"")]
    [InlineData("orbit_mark_radius_px", "3")]
    [InlineData("label_font_size_px", "12.5")]
    [InlineData("label_pixel_size_ratio", "0.02")]
    [InlineData("dash_length_m", "0")]
    [InlineData("dash_gap_m", "0")]
    [InlineData("pattern_min_tile_px", "3")]
    [InlineData("pattern_min_tile_px", "65")]
    public void Load_InvalidPlanViewField_IsRejectedNamingIt(string field, string written)
    {
        CopyWithPlanView(view => view[field] = JsonNode.Parse(written));

        AssertRejectedNaming(field);
    }

    private void CopyWithPlanView(Action<JsonObject> change)
    {
        DataCopy.Of(DataFolderTests.Find(), _folder.FullName);
        var path = Path.Combine(_folder.FullName, DrawingToolBinding.DataPath);
        var options = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        var root = JsonNode.Parse(File.ReadAllText(path), null, options)!.AsObject();
        var view = root["drawing"]![0]!["plan_view"]?.AsObject();
        Assert.NotNull(view);
        change(view);
        File.WriteAllText(path, root.ToJsonString());
    }

    private void AssertRejectedNaming(string field)
    {
        var errors = Assert.Throws<ContentLoadException>(
            () => BaseGameContent.LoadWithPresentation(_folder.FullName)).Errors;

        Assert.Equal(field, Assert.Single(errors).Key.Split('.', '/').Last());
    }
}
