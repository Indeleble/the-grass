using System;
using System.IO;
using System.Linq;
using System.Text;
using TheGrass.Content.Saves;
using Xunit;

namespace TheGrass.Simulation.Tests.Saves;

public sealed class AtomicFileWriteTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "thegrass-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private string Destination => Path.Combine(_folder, "saves", "first.tgsave");

    private static void WriteText(AtomicFileWrite write, string text) =>
        write.Stream.Write(Encoding.UTF8.GetBytes(text));

    private static void Save(string path, string text, ExistingFilePolicy policy)
    {
        using var write = AtomicFileWrite.Begin(path, policy);
        WriteText(write, text);
        write.Commit();
    }

    [Fact]
    public void Commit_NewDestination_CreatesFolderAndFileAndLeavesNoTemporary()
    {
        Save(Destination, "new", ExistingFilePolicy.Fail);

        Assert.Equal("new", File.ReadAllText(Destination));
        Assert.Equal(new[] { Destination }, Directory.GetFiles(Path.GetDirectoryName(Destination)!));
    }

    [Fact]
    public void Begin_BeforeCommit_TemporaryLivesBesideDestinationAndDestinationIsAbsent()
    {
        using var write = AtomicFileWrite.Begin(Destination, ExistingFilePolicy.Fail);
        WriteText(write, "half");

        Assert.False(File.Exists(Destination));
        var temporary = Assert.Single(Directory.GetFiles(Path.GetDirectoryName(Destination)!));
        Assert.EndsWith(".tmp", temporary);
        Assert.StartsWith(Destination + ".", temporary);
    }

    // CA-36: an interrupted write leaves the previous save loadable and the half file out of the list.
    [Fact]
    public void Dispose_WithoutCommit_KeepsPreviousSaveAndDeletesOwnTemporary()
    {
        Save(Destination, "previous", ExistingFilePolicy.Fail);

        using (var write = AtomicFileWrite.Begin(Destination, ExistingFilePolicy.Replace))
        {
            WriteText(write, "interrup");
        }

        Assert.Equal("previous", File.ReadAllText(Destination));
        Assert.Equal(new[] { Destination }, Directory.GetFiles(Path.GetDirectoryName(Destination)!));
    }

    [Fact]
    public void Commit_ReplacePolicy_ReplacesTheExistingSave()
    {
        Save(Destination, "old", ExistingFilePolicy.Fail);

        Save(Destination, "newer", ExistingFilePolicy.Replace);

        Assert.Equal("newer", File.ReadAllText(Destination));
    }

    // CA-32 (file part): a failed commit deletes no save and the previous one stays intact.
    [Fact]
    public void Commit_FailPolicyWithExistingDestination_ThrowsLeavesItIntactAndRemovesTemporary()
    {
        Save(Destination, "old", ExistingFilePolicy.Fail);

        Assert.Throws<IOException>(() => Save(Destination, "other", ExistingFilePolicy.Fail));

        Assert.Equal("old", File.ReadAllText(Destination));
        Assert.Equal(new[] { Destination }, Directory.GetFiles(Path.GetDirectoryName(Destination)!));
    }

    [Fact]
    public void Dispose_AfterFailureInTheCoordinator_DoesNotDeleteOtherFilesNorTranslateTheException()
    {
        Save(Destination, "old", ExistingFilePolicy.Fail);
        var neighbour = Path.Combine(Path.GetDirectoryName(Destination)!, "neighbour.tgsave");
        File.WriteAllText(neighbour, "keep");

        var thrown = Assert.Throws<InvalidOperationException>((Action)(() =>
        {
            using var write = AtomicFileWrite.Begin(Destination, ExistingFilePolicy.Replace);
            WriteText(write, "partial");
            throw new InvalidOperationException("disk full");
        }));

        Assert.Equal("disk full", thrown.Message);
        Assert.Equal("old", File.ReadAllText(Destination));
        Assert.Equal("keep", File.ReadAllText(neighbour));
        Assert.Equal(2, Directory.GetFiles(Path.GetDirectoryName(Destination)!).Length);
    }

    [Fact]
    public void Begin_TwoWritersToTheSameDestination_UseDifferentTemporaries()
    {
        using var first = AtomicFileWrite.Begin(Destination, ExistingFilePolicy.Fail);
        using var second = AtomicFileWrite.Begin(Destination, ExistingFilePolicy.Fail);

        Assert.Equal(2, Directory.GetFiles(Path.GetDirectoryName(Destination)!).Length);
    }

    [Fact]
    public void DeleteOrphanTemporaries_RemovesOnlyTheExactTemporaryPatternAndSkipsSubfolders()
    {
        var saves = Path.GetDirectoryName(Destination)!;
        Directory.CreateDirectory(saves);
        var token = Guid.NewGuid().ToString("N");
        var orphan = Path.Combine(saves, $"first.tgsave.{token}.tmp");
        var save = Path.Combine(saves, "first.tgsave");
        var lookalikes = new[]
        {
            Path.Combine(saves, "notes.tmp"),
            Path.Combine(saves, "first.tgsave.tmp"),
            Path.Combine(saves, $"first.tgsave.{token}.tmpx"),
            Path.Combine(saves, $"first.txt.{token}.tmp"),
        };
        var subfolder = Path.Combine(saves, "sub");
        Directory.CreateDirectory(subfolder);
        var nested = Path.Combine(subfolder, $"deep.tgsave.{token}.tmp");
        foreach (var path in lookalikes.Append(orphan).Append(save).Append(nested))
        {
            File.WriteAllText(path, "x");
        }

        SaveFiles.DeleteOrphanTemporaries(saves);

        Assert.False(File.Exists(orphan));
        Assert.True(File.Exists(save));
        Assert.True(File.Exists(nested));
        Assert.All(lookalikes, path => Assert.True(File.Exists(path)));
    }

    [Fact]
    public void DeleteOrphanTemporaries_MissingFolder_DoesNothing()
    {
        SaveFiles.DeleteOrphanTemporaries(Path.Combine(_folder, "absent"));

        Assert.False(Directory.Exists(Path.Combine(_folder, "absent")));
    }

    [Fact]
    public void DeleteOrphanTemporaries_ALockedTemporary_IsIgnored()
    {
        using var write = AtomicFileWrite.Begin(Destination, ExistingFilePolicy.Fail);

        SaveFiles.DeleteOrphanTemporaries(Path.GetDirectoryName(Destination)!);
        WriteText(write, "still works");
        write.Commit();

        Assert.Equal("still works", File.ReadAllText(Destination));
    }
}
