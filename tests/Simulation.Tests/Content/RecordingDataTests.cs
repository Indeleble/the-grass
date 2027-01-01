using System;
using System.IO;
using TheGrass.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

/// <summary>The parameters of the recordings of the games, written as data (story montaje 046).</summary>
public sealed class RecordingDataTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-recording-data-");

    public RecordingDataTests() => DataCopy.Of(DataFolderTests.Find(), _folder.FullName);

    public void Dispose() => _folder.Delete(recursive: true);

    // CA-H046M-3
    [Fact]
    public void BaseData_Recording_IsRead() =>
        Assert.Equal(
            new RecordingParameters(20, 60),
            BaseGameContent.Recording(BaseGameContent.LoadWithPresentation(DataFolderTests.Find())));

    // CA-H046M-3
    [Theory]
    [InlineData("\"recordings_kept\": 20", "\"recordings_kept\": 0", "recordings_kept")]
    [InlineData("\"water_report_interval_steps\": 60", "\"water_report_interval_steps\": 0", "water_report_interval_steps")]
    public void Load_AValueOutOfRange_IsRejectedNamingIt(string written, string wrong, string named)
    {
        Replace(written, wrong);

        var error = Assert.Single(Assert.Throws<ContentLoadException>(() => BaseGameContent.Load(_folder.FullName)).Errors);

        Assert.Contains(named, error.ToString(), StringComparison.Ordinal);
    }

    // CA-H046M-4
    [Fact]
    public void OtherValues_LeaveTheHashOfTheContentAsItWas()
    {
        var before = BaseGameContent.Load(_folder.FullName).Hash;

        Replace("\"recordings_kept\": 20", "\"recordings_kept\": 3");

        Assert.Equal(before, BaseGameContent.Load(_folder.FullName).Hash);
    }

    private void Replace(string written, string other)
    {
        var path = Path.Combine(_folder.FullName, RecordingBinding.DataPath);
        var text = File.ReadAllText(path);
        Assert.Contains(written, text, StringComparison.Ordinal);
        File.WriteAllText(path, text.Replace(written, other, StringComparison.Ordinal));
    }
}
