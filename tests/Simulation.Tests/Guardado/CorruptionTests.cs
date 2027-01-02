using System;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;
using Xunit;
using static TheGrass.Simulation.Tests.Guardado.FakeWorld;

namespace TheGrass.Simulation.Tests.Guardado;

// guardado-y-carga 010: a damaged or truncated file is rejected, naming the section, and nothing is half loaded.
public class CorruptionTests
{
    // The version, the length and the hash that frame the header (ADR-0012 D3).
    private const int HeaderByte = 20;

    public static TheoryData<string> StateSystems() => new("commands", "loop.clock", "loop.deferred_day", "stock");

    // CA-30: an unreadable header.
    [Theory]
    [InlineData(0)]
    [InlineData(HeaderByte)]
    public void UnreadableHeader_IsRejectedAndTheGameBeingPlayedIsNotTouched(int position)
    {
        var current = new FakeWorld();
        current.RunTo(7);
        var before = current.World.ComputeHash().Total;
        var bytes = Saved();
        bytes[position] ^= 1;

        var result = Load(bytes);

        AssertDamaged(result);
        Assert.Contains("save", result.Detail, StringComparison.Ordinal);
        Assert.Equal(before, current.World.ComputeHash().Total);
    }

    // CA-40.
    [Fact]
    public void DamagedPresentation_LoadsAndSaysItIsMissing()
    {
        var played = Played();
        var bytes = SavedGame.Of(played);
        bytes[SaveFiles.PositionOf(bytes, "camera")] ^= 1;

        var result = Load(bytes);

        Assert.Equal(LoadStatus.Loaded, result.Status);
        Assert.Equal([SaveWarning.PresentationLost], result.File!.Warnings);
        Assert.Null(result.File.Presentation);
        Assert.Equal(played.World.ComputeHash().Total, result.World!.ComputeHash().Total);
    }

    // CA-GUA010-1: one changed byte in the stored blocks of each section.
    [Theory]
    [MemberData(nameof(StateSystems))]
    public void ChangedByteInASection_IsRejectedByName(string section)
    {
        var bytes = Saved();
        bytes[PositionOfSection(bytes, section)] ^= 1;

        var result = Load(bytes);

        AssertDamaged(result);
        Assert.Equal(section, result.Section);
        Assert.Contains(section, result.Detail, StringComparison.Ordinal);
    }

    // CA-GUA010-1: cut at every boundary of the file.
    [Theory]
    [MemberData(nameof(StateSystems))]
    public void FileCutWhereASectionStartsOrEnds_IsRejected(string section)
    {
        var bytes = Saved();
        var start = PositionOfSection(bytes, section);
        var end = start + StateOf(section).Length;

        AssertDamaged(Load(bytes[..start]));
        AssertDamaged(Load(bytes[..end]));
    }

    [Fact]
    public void FileCutAnywhere_IsRejected()
    {
        var bytes = Saved();

        for (var length = 0; length < bytes.Length; length++)
        {
            var result = Load(bytes[..length]);

            Assert.True(result.Status == LoadStatus.Damaged, $"Cut at {length}: {result.Status}.");
        }
    }

    // CA-GUA010-1: a section that reads but whose content is not what a save writes.
    [Fact]
    public void UnorderedContentIds_AreRejectedByName()
    {
        var content = SavedGame.Content(new FakeWorld(new Fields()));
        var unordered = new CanonicalWriter();
        unordered.WriteCount(2);
        unordered.Write("nopal");
        unordered.Write("millet");
        var bytes = SaveFiles.Written(content with
        {
            StateSections = content.StateSections
                .Select(section => section.SystemId == "fields"
                    ? section with { State = unordered.WrittenBytes.ToArray() }
                    : section)
                .ToList(),
        });

        var result = WorldLoader.Load(
            SavedGame.Stream(bytes), _ => new FakeWorld(new Fields()).World, Resolver());

        AssertDamaged(result);
        Assert.Equal("fields", result.Section);
    }

    // A system that fails on corrupt data with something else than InvalidDataException still rejects the load.
    [Theory]
    [MemberData(nameof(StateSystems))]
    public void SectionCutShortWithAValidBlockHash_IsRejectedByName(string section)
    {
        var bytes = SavedGame.WithSection(Played(), section, state => state[..^1]);

        var result = Load(bytes);

        AssertDamaged(result);
        Assert.Equal(section, result.Section);
    }

    // guardado-y-carga 018: a system that does not read its whole section is not reading what was saved.
    [Theory]
    [MemberData(nameof(StateSystems))]
    public void SectionWithAByteTooMany_IsRejectedByName(string section)
    {
        var bytes = SavedGame.WithSection(Played(), section, state => [.. state, 0]);

        var result = Load(bytes);

        AssertDamaged(result);
        Assert.Equal(section, result.Section);
        Assert.Contains(section, result.Detail, StringComparison.Ordinal);
    }

    private static FakeWorld Played()
    {
        var world = new FakeWorld();
        world.RunTo(ClosingStep);
        world.Order(100);
        return world;
    }

    private static byte[] Saved() => SavedGame.Of(Played());

    private static byte[] StateOf(string section) =>
        SavedGame.Content(Played()).StateSections.Single(saved => saved.SystemId == section).State.ToArray();

    // The sections are stored as they are, one after another in ordinal order of their ids.
    private static int PositionOfSection(byte[] bytes, string section)
    {
        var sections = SavedGame.Content(Played()).StateSections;
        var from = SaveFiles.PositionOf(bytes, SaveFiles.Metadata) + SaveFiles.Metadata.Length;
        return from + sections.TakeWhile(saved => saved.SystemId != section).Sum(saved => saved.State.Length);
    }

    private static ContentIdResolver Resolver()
    {
        var resolver = new ContentIdResolver(new ContentAliasTable([]));
        resolver.Register("crops", new ContentTable<int>([]));
        return resolver;
    }

    private static LoadResult Load(byte[] bytes) =>
        WorldLoader.Load(SavedGame.Stream(bytes), _ => new FakeWorld().World, Resolver());

    private static void AssertDamaged(LoadResult result)
    {
        Assert.Equal(LoadStatus.Damaged, result.Status);
        Assert.Null(result.World);
        Assert.False(string.IsNullOrEmpty(result.Detail));
    }
}
