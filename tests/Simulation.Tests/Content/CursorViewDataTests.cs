using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using TheGrass.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

/// <summary>The look of the magnet mark and of the texts of the terrain tool, written as data (previa r747).</summary>
public sealed class CursorViewDataTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-cursor-view-");

    public void Dispose() => _folder.Delete(recursive: true);

    private static DrawingToolParameters Base() =>
        BaseGameContent.DrawingTool(BaseGameContent.LoadWithPresentation(DataFolderTests.Find()));

    [Fact]
    public void BaseData_MagnetView_HasTheStartingValues()
    {
        Assert.Equal(
            new MagnetViewParameters(
                RingColour: new TerrainColour(0xff, 0xff, 0xff),
                RingOpacity: 0.9,
                RingWidthRatio: 0.08,
                IconColour: new TerrainColour(0xff, 0xff, 0xff),
                RefusedIconColour: new TerrainColour(0xff, 0x73, 0x73),
                IconLiftM: 3,
                IconSizeRatio: 0.04,
                LabelPixelSizeRatio: 0.0005,
                LabelFontSizePx: 48,
                LabelOutlinePx: 12,
                LabelOffsetPx: 60),
            Base().MagnetView);
    }

    // Icon and text keep their size on screen, both in the same unit (a part of the depth), so this holds at any
    // distance of the camera. The outline of the text reaches back from where it starts.
    [Fact]
    public void BaseData_MagnetText_StartsClearOfItsIcon()
    {
        var look = Base().MagnetView;

        var textStart = (look.LabelOffsetPx - look.LabelOutlinePx) * look.LabelPixelSizeRatio;

        Assert.InRange(look.IconSizeRatio / 2, 0, textStart);
    }

    [Fact]
    public void BaseData_TrenchView_HasTheStartingValues()
    {
        Assert.Equal(
            new TrenchViewParameters(
                WarningLiftM: 3,
                WarningPixelSizeRatio: 0.0005,
                WarningFontSizePx: 48,
                WarningOutlinePx: 12,
                CursorOffsetPx: 20,
                CursorOutlinePx: 6),
            Base().TrenchView);
    }

    [Theory]
    [InlineData("magnet_view", "ring_width_ratio", "1")]
    [InlineData("magnet_view", "refused_icon_colour", "\"red\"")]
    [InlineData("magnet_view", "icon_size_ratio", "0")]
    [InlineData("magnet_view", "label_pixel_size_ratio", "0.02")]
    [InlineData("trench_view", "warning_pixel_size_ratio", "0")]
    [InlineData("trench_view", "cursor_outline_px", "2.5")]
    public void Load_InvalidViewField_IsRejectedNamingIt(string block, string field, string written)
    {
        DataCopy.Of(DataFolderTests.Find(), _folder.FullName);
        var path = Path.Combine(_folder.FullName, DrawingToolBinding.DataPath);
        var options = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        var root = JsonNode.Parse(File.ReadAllText(path), null, options)!.AsObject();
        var view = root["drawing"]![0]![block]?.AsObject();
        Assert.NotNull(view);
        view[field] = JsonNode.Parse(written);
        File.WriteAllText(path, root.ToJsonString());

        var errors = Assert.Throws<ContentLoadException>(
            () => BaseGameContent.LoadWithPresentation(_folder.FullName)).Errors;

        Assert.Equal(field, Assert.Single(errors).Key.Split('.', '/').Last());
    }
}
