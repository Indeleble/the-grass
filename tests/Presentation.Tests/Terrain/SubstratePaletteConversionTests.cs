using System;
using System.IO;
using TheGrass.Content;
using TheGrass.Presentation.Tests.Hosting;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Tests.Content;
using Xunit;
using static TheGrass.Game.Valley.SubstratePaletteConversion;

namespace TheGrass.Presentation.Tests.Terrain;

// Story 028b-2: the palette of the valley is the one of data/game/terrain_view, and only data/ changes it.
public sealed class SubstratePaletteConversionTests : IDisposable
{
    // The order the published bytes point into is the game's, not the file's: here, deliberately another one.
    private static readonly string[] GameOrder = ["clay", "rock", "sand", "silt", "gravel"];

    private readonly DirectoryInfo _copy = Directory.CreateTempSubdirectory("thegrass-palette-");

    public void Dispose() => _copy.Delete(recursive: true);

    // CA-H028b-1 and CA-H028b-9: each substrate takes its colour of data/ as it is written there.
    [Fact]
    public void PaletteOf_BaseData_GivesEachSubstrateItsColourByTheOrderOfTheGame()
    {
        var palette = PaletteOf(TerrainViewOf(RepositoryData.Find()), GameOrder);

        Assert.Equal(new PaintColour(0xa0, 0x60, 0x3f), palette.ColourOf(0));
        Assert.Equal(new PaintColour(0x7d, 0x7a, 0x75), palette.ColourOf(1));
        Assert.Equal(new PaintColour(0x9c, 0x96, 0x8a), palette.ColourOf(4));
    }

    // CA-H028b-2: one colour changed in data/ changes that substrate and no other.
    [Fact]
    public void PaletteOf_OneColourChangedInData_ChangesThatSubstrateOnly()
    {
        var before = PaletteOf(TerrainViewOf(RepositoryData.Find()), GameOrder);
        Rewrite("{ \"substrate\": \"sand\", \"colour\": \"#d2b97c\" }", "{ \"substrate\": \"sand\", \"colour\": \"#102030\" }");

        var after = PaletteOf(TerrainViewOf(_copy.FullName), GameOrder);

        Assert.Equal(new PaintColour(0x10, 0x20, 0x30), after.ColourOf(2));
        Assert.All([0, 1, 3, 4], substrate => Assert.Equal(before.ColourOf((byte)substrate), after.ColourOf((byte)substrate)));
    }

    private static TerrainView TerrainViewOf(string dataFolder) =>
        BaseGameContent.TerrainView(BaseGameContent.LoadWithPresentation(dataFolder));

    private void Rewrite(string from, string to)
    {
        DataCopy.Of(RepositoryData.Find(), _copy.FullName);
        var path = Path.Combine(_copy.FullName, TerrainViewBinding.DataPath);
        var text = File.ReadAllText(path);
        Assert.Contains(from, text, StringComparison.Ordinal);
        File.WriteAllText(path, text.Replace(from, to, StringComparison.Ordinal));
    }
}
