using System;
using System.IO;
using System.Linq;
using TheGrass.Content.Saves;
using Xunit;

namespace TheGrass.Simulation.Tests.Saves;

/// <summary>The file of a recording (story montaje 044).</summary>
public sealed class GameRecordingTests : IDisposable
{
    private const int Many = 10;

    private static readonly GameRecordingHeader Header = new("valé", "abc123", "1.0.0+commit", ["alpha@1.0.0"]);
    private static readonly byte[] First = [1, 2, 3];
    private static readonly byte[] Second = [4, 5, 6, 7, 8];

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-recording-");

    public void Dispose() => _folder.Delete(recursive: true);

    // CA-H044M-6: read with the writer still open, as after the game hangs or is killed.
    [Fact]
    public void Read_WhileTheGameWrites_GivesTheHeaderAndEveryOrderSoFar()
    {
        using var writer = Start("a");
        writer.Write(First);
        writer.Write(Second);

        var read = GameRecording.Read(writer.Path);

        Assert.Equal((Header.Seed, Header.DataHash, Header.Build), (read.Header.Seed, read.Header.DataHash, read.Header.Build));
        Assert.Equal(Header.Mods, read.Header.Mods);
        Assert.Equal([First, Second], read.Orders.Select(order => order.ToArray()));
        Assert.False(read.IsCutShort);
        Assert.Null(writer.Failure);
    }

    [Fact]
    public void Read_ARecordingWithoutOrders_GivesNone()
    {
        using var writer = Start("a");

        var read = GameRecording.Read(writer.Path);

        Assert.Empty(read.Orders);
        Assert.False(read.IsCutShort);
    }

    // CA-H044M-7: whatever byte of the last block the file ends at.
    [Fact]
    public void Read_CutAnywhereInTheLastBlock_GivesTheOrdersBeforeItAndSaysSo()
    {
        string path;
        long whole;
        using (var writer = Start("a"))
        {
            path = writer.Path;
            writer.Write(First);
            whole = new FileInfo(path).Length;
            writer.Write(Second);
        }

        var bytes = File.ReadAllBytes(path);
        for (var length = (int)whole + 1; length < bytes.Length; length++)
        {
            File.WriteAllBytes(path, bytes[..length]);

            var read = GameRecording.Read(path);

            Assert.True(read.IsCutShort, $"cut at {length}");
            Assert.Equal(First, Assert.Single(read.Orders).ToArray());
        }
    }

    // CA-H044M-7
    [Theory]
    [InlineData("")]
    [InlineData("not a recording of any game, but some longer text")]
    public void Read_AnotherFile_IsRefused(string text)
    {
        var path = Path.Combine(_folder.FullName, "other");
        File.WriteAllText(path, text);

        Assert.Throws<InvalidDataException>(() => GameRecording.Read(path));
    }

    // CA-H044M-8
    [Fact]
    public void Create_BeyondTheKeptOnes_DeletesTheOldestWithTheirCompanionsAndNothingElse()
    {
        foreach (var name in new[] { "20260101", "20260102", "20260103" })
        {
            Start(name).Dispose();
            File.WriteAllText(Path.Combine(_folder.FullName, name + ".water.log"), string.Empty);
        }

        File.WriteAllText(Path.Combine(_folder.FullName, "20250101.txt"), string.Empty);

        using var writer = Start("20260104", kept: 2);

        Assert.Equal(
            ["20250101.txt", "20260103.tgrec", "20260103.water.log", "20260104.tgrec"],
            _folder.GetFiles().Select(file => file.Name).Order(StringComparer.Ordinal));
    }

    // Two games started within the same second.
    [Fact]
    public void Create_WithANameThatIsTaken_WritesBesideIt()
    {
        using var first = Start("a");
        using var second = Start("a");

        Assert.NotEqual(first.Path, second.Path);
        Assert.Empty(GameRecording.Read(second.Path).Orders);
    }

    // CA-H044M-9
    [Fact]
    public void Write_OnceItCannotWrite_StopsWithTheReasonAndDoesNotThrow()
    {
        var writer = Start("a");
        writer.Write(First);
        writer.Dispose();

        writer.Write(Second);
        writer.Write(Second);

        Assert.NotNull(writer.Failure);
        Assert.Single(GameRecording.Read(writer.Path).Orders);
    }

    private GameRecordingWriter Start(string name, int kept = Many) =>
        GameRecordingWriter.Create(_folder.FullName, name, Header, kept);
}
