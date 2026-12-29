using System;
using System.IO;
using System.Linq;
using TheGrass.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

// Story render-del-terreno-y-camara 046: how finely the shadows of the sun are drawn is data of the drawn terrain.
public sealed class TerrainViewSunShadowTests : IDisposable
{
    private readonly DirectoryInfo _copy = Directory.CreateTempSubdirectory("thegrass-sun-shadow-");

    public TerrainViewSunShadowTests() => DataCopy.Of(DataFolderTests.Find(), _copy.FullName);

    public void Dispose() => _copy.Delete(recursive: true);

    private string DataFile => Path.Combine(_copy.FullName, TerrainViewBinding.DataPath);

    // CA-H046-1: the decision of the user of 2026-12-29.
    [Fact]
    public void BaseData_TerrainView_HasFourCascadesInAnAtlasOf2048() =>
        Assert.Equal(new SunShadowView(Cascades: 4, AtlasSidePx: 2_048), View().SunShadow);

    // CA-H046-1
    [Theory]
    [InlineData("sun_shadow_cascades", 1, 1, 2_048)]
    [InlineData("sun_shadow_cascades", 2, 2, 2_048)]
    [InlineData("sun_shadow_atlas_side_px", 1_024, 4, 1_024)]
    [InlineData("sun_shadow_atlas_side_px", 8_192, 4, 8_192)]
    public void Load_SunShadowChangedInData_IsWhatTheViewReads(string name, int value, int cascades, int side)
    {
        Rewrite(name, $"\"{name}\": {value},");

        Assert.Equal(new SunShadowView(cascades, side), View().SunShadow);
    }

    // CA-H046-1: the engine only knows one, two or four cascades, and an atlas whose side is a power of two.
    [Theory]
    [InlineData("sun_shadow_cascades", "0")]
    [InlineData("sun_shadow_cascades", "3")]
    [InlineData("sun_shadow_cascades", "8")]
    [InlineData("sun_shadow_atlas_side_px", "512")]
    [InlineData("sun_shadow_atlas_side_px", "2047")]
    [InlineData("sun_shadow_atlas_side_px", "16384")]
    public void Load_SunShadowTheEngineDoesNotKnow_IsRejectedNamingIt(string name, string value)
    {
        Rewrite(name, $"\"{name}\": {value},");

        AssertRejected(name);
    }

    // CA-H046-1
    [Theory]
    [InlineData("sun_shadow_cascades")]
    [InlineData("sun_shadow_atlas_side_px")]
    public void Load_SunShadowThatIsMissing_IsRejectedNamingIt(string name)
    {
        Rewrite(name, string.Empty);

        AssertRejected(name);
    }

    // CA-H046-1: a file of version 5, as the base game shipped it before 046, gets the values 046 shipped with.
    [Fact]
    public void Load_VersionFive_IsMigratedWithTheSunShadowOfTheBaseGame()
    {
        Rewrite("sun_shadow_cascades", string.Empty);
        Rewrite("sun_shadow_atlas_side_px", string.Empty);
        Rewrite("schema_version", "\"schema_version\": 5,");

        Assert.Equal(new SunShadowView(4, 2_048), View().SunShadow);
    }

    // CA-H046-1: presentation only.
    [Fact]
    public void Load_SunShadowChangedInData_DoesNotChangeTheHashOfTheContent()
    {
        var before = BaseGameContent.LoadWithPresentation(_copy.FullName).Content.Hash;
        Rewrite("sun_shadow_cascades", "\"sun_shadow_cascades\": 2,");
        var after = BaseGameContent.LoadWithPresentation(_copy.FullName);

        Assert.Equal(before, after.Content.Hash);
        Assert.Equal(2, BaseGameContent.TerrainView(after).SunShadow.Cascades);
    }

    private TerrainView View() => BaseGameContent.TerrainView(BaseGameContent.LoadWithPresentation(_copy.FullName));

    // The line of a value of the file, which is one per line.
    private void Rewrite(string name, string line) => File.WriteAllLines(
        DataFile,
        File.ReadAllLines(DataFile).Select(
            old => old.TrimStart().StartsWith($"\"{name}\":", StringComparison.Ordinal) ? line : old).ToArray());

    private void AssertRejected(string name)
    {
        var error = Assert.Single(Assert.Throws<ContentLoadException>(() => View()).Errors);

        Assert.Contains(name, error.Key + error.Reason, StringComparison.Ordinal);
    }
}
