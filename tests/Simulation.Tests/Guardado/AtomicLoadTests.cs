using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;
using Xunit;
using static TheGrass.Simulation.Tests.Guardado.FakeWorld;

namespace TheGrass.Simulation.Tests.Guardado;

// guardado-y-carga 005: a load builds a new world, or changes nothing.
public class AtomicLoadTests
{
    private const string Crops = "crops";

    // CA-GUA005-1.
    [Theory]
    [InlineData(0)]
    [InlineData(ClosingStep)]
    [InlineData((2 * ClosingStep) + 3)]
    public void ValidSave_GivesANewPausedWorldAtTheSavedStep(long step)
    {
        var played = new FakeWorld();
        played.RunTo(step);
        played.Order(100);

        var (result, built) = Load(SavedGame.Of(played), () => new FakeWorld());

        Assert.Equal(LoadStatus.Loaded, result.Status);
        Assert.True(result.EntersPaused);
        Assert.Same(built!.World, result.World);
        Assert.Equal(step, result.World!.StepCount);
        Assert.Equal(played.World.ComputeHash().Total, result.World.ComputeHash().Total);
    }

    // CA-GUA005-1: every system is imported, in ordinal order of the ids, before any is rebuilt.
    [Fact]
    public void Systems_AreImportedInOrdinalOrderAndRebuiltAfterwards()
    {
        var calls = new List<string>();
        IHashableState[] Recorders() => [new Recorder("zeta", calls), new Recorder("alpha", calls)];
        var save = SavedGame.Of(new FakeWorld(Recorders()));

        var result = Load(save, () => new FakeWorld(Recorders())).Result;

        Assert.Equal(LoadStatus.Loaded, result.Status);
        Assert.Equal(["import alpha", "import zeta", "rebuild alpha", "rebuild zeta"], calls);
    }

    // CA-GUA005-2: a section that fails its validation.
    [Fact]
    public void SectionThatFailsValidation_IsRejectedByName()
    {
        var played = new FakeWorld();
        played.RunTo(3);
        var save = SavedGame.WithSection(played, "stock", bytes => bytes[..^1]);

        var result = Load(save, () => new FakeWorld()).Result;

        AssertRejected(LoadStatus.Damaged, result);
        Assert.Equal("stock", result.Section);
        Assert.Contains("stock", result.Detail, StringComparison.Ordinal);
    }

    // CA-GUA005-2: a section that is not there.
    [Fact]
    public void MissingSection_IsRejectedByName()
    {
        var content = SavedGame.Content(new FakeWorld());
        var save = SaveFiles.Written(content with
        {
            StateSections = content.StateSections.Where(section => section.SystemId != "stock").ToList(),
        });

        var result = Load(save, () => new FakeWorld()).Result;

        AssertRejected(LoadStatus.Damaged, result);
        Assert.Contains("stock", result.Detail, StringComparison.Ordinal);
    }

    // CA-GUA005-2: a state that is not the one of the footer.
    [Fact]
    public void OtherHashThanTheFooter_IsRejectedByName()
    {
        var played = new FakeWorld();
        played.RunTo(3);
        var save = SavedGame.WithSection(played, "stock", bytes =>
        {
            bytes[0] ^= 1;
            return bytes;
        });

        var result = Load(save, () => new FakeWorld()).Result;

        AssertRejected(LoadStatus.Damaged, result);
        Assert.Equal("stock", result.Section);
    }

    // CA-GUA005-2: the game being played keeps its hash.
    [Fact]
    public void RejectedLoad_LeavesTheGameBeingPlayedAsItWas()
    {
        var current = new FakeWorld();
        current.RunTo(7);
        var before = current.World.ComputeHash().Total;
        var other = new FakeWorld();
        other.RunTo(3);

        var result = Load(SavedGame.WithSection(other, "stock", bytes => bytes[..^1]), () => new FakeWorld()).Result;

        Assert.Null(result.World);
        Assert.Equal(7, current.World.StepCount);
        Assert.Equal(before, current.World.ComputeHash().Total);
    }

    // CA-GUA005-3.
    [Fact]
    public void MissingContentIds_AreRejectedWithTheirList()
    {
        var save = SavedGame.Of(new FakeWorld(new Fields("millet", "nopal")));

        var result = Load(save, () => new FakeWorld(new Fields()), "millet").Result;

        AssertRejected(LoadStatus.MissingContent, result);
        Assert.Equal([new MissingContentId("fields", Crops, "nopal")], result.Missing);
    }

    [Fact]
    public void KnownContentIds_AreLoaded()
    {
        var save = SavedGame.Of(new FakeWorld(new Fields("millet")));

        var result = Load(save, () => new FakeWorld(new Fields()), "millet").Result;

        Assert.Equal(LoadStatus.Loaded, result.Status);
        Assert.Empty(result.Missing);
    }

    // A file that cannot be read never reaches the building of a world.
    [Fact]
    public void UnreadableFile_IsRejectedWithoutBuildingAWorld()
    {
        var (result, built) = Load(SavedGame.Of(new FakeWorld())[..^1], () => new FakeWorld());

        AssertRejected(LoadStatus.Damaged, result);
        Assert.Null(built);
    }

    private static (LoadResult Result, FakeWorld? Built) Load(
        byte[] save, Func<FakeWorld> build, params string[] crops)
    {
        var resolver = new ContentIdResolver(new ContentAliasTable([]));
        resolver.Register(
            Crops, new ContentTable<int>(crops.Select(textId => new ContentEntry<int>(textId, 0, "base"))));
        FakeWorld? built = null;

        var result = WorldLoader.Load(SavedGame.Stream(save), () => (built = build()).World, resolver);

        return (result, built);
    }

    private static void AssertRejected(LoadStatus expected, LoadResult result)
    {
        Assert.Equal(expected, result.Status);
        Assert.Null(result.World);
        Assert.False(result.EntersPaused);
        Assert.False(string.IsNullOrEmpty(result.Detail));
    }

    private sealed class Recorder(string id, List<string> calls) : ISavableState
    {
        public string SystemId => id;

        public int StateVersion => 1;

        public void WriteState(ICanonicalWriter writer) => writer.Write(1);

        public ISaveSnapshot CaptureForSave(ISnapshotArena arena)
        {
            var writer = new CanonicalWriter();
            WriteState(writer);
            return new Snapshot(writer.WrittenBytes.ToArray());
        }

        public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context)
        {
            calls.Add($"import {id}");
            reader.ReadInt32();
        }

        public void RebuildDerived(ILoadContext context) => calls.Add($"rebuild {id}");
    }

    /// <summary>A system whose state is a list of crops, saved by their text ids.</summary>
    private sealed class Fields(params string[] crops) : ISavableState
    {
        private string[] _crops = crops;

        public string SystemId => "fields";

        public int StateVersion => 1;

        public void WriteState(ICanonicalWriter writer) => ContentIdList.Write(writer, _crops);

        public ISaveSnapshot CaptureForSave(ISnapshotArena arena)
        {
            var writer = new CanonicalWriter();
            WriteState(writer);
            return new Snapshot(writer.WrittenBytes.ToArray());
        }

        public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context)
        {
            var saved = ContentIdList.Read(reader);
            context.ResolveContentIds(Crops, saved);
            _crops = saved;
        }

        public void RebuildDerived(ILoadContext context)
        {
        }
    }

    private sealed class Snapshot(byte[] bytes) : ISaveSnapshot
    {
        public void WriteState(ICanonicalWriter writer) => writer.Write(bytes.AsSpan());
    }
}
