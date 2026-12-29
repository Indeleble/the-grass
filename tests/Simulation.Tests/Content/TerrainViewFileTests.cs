using System;
using System.IO;
using System.Linq;
using TheGrass.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

// What the tests of the values of the drawn terrain share: a copy of data/ whose terrain view file they rewrite.
public abstract class TerrainViewFileTests : IDisposable
{
    private readonly DirectoryInfo _copy;

    protected TerrainViewFileTests(string folderPrefix)
    {
        _copy = Directory.CreateTempSubdirectory(folderPrefix);
        DataCopy.Of(DataFolderTests.Find(), _copy.FullName);
    }

    protected string DataFolder => _copy.FullName;

    protected string DataFile => Path.Combine(DataFolder, TerrainViewBinding.DataPath);

    public void Dispose()
    {
        _copy.Delete(recursive: true);
        GC.SuppressFinalize(this);
    }

    private protected TerrainView View() => BaseGameContent.TerrainView(BaseGameContent.LoadWithPresentation(DataFolder));

    // The line of a value of the file, which is one per line.
    protected void Rewrite(string name, string line) => File.WriteAllLines(
        DataFile,
        File.ReadAllLines(DataFile).Select(
            old => old.TrimStart().StartsWith($"\"{name}\":", StringComparison.Ordinal) ? line : old).ToArray());

    protected void AssertRejected(string name)
    {
        var error = Assert.Single(Assert.Throws<ContentLoadException>(() => View()).Errors);

        Assert.Contains(name, error.Key + error.Reason, StringComparison.Ordinal);
    }
}
