using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Saving;
using Xunit;

namespace TheGrass.Simulation.Tests.Guardado;

// guardado-y-carga 014: the set of mods and the hash of data/ when loading.
public class ModSetCheckTests
{
    private const int HashBytes = 8;

    // CA-36 (inicio y fin), also for what the next save records after loading.
    [Fact]
    public void ASave_RecordsSeedSizeModsAndVersions()
    {
        var report = ModSetCheck.Compare(
            [Saved("zeta", "2.0.1"), Saved("alpha", "1.0.0")],
            [Present("zeta", "2.1.0", mark: 3), Present("alpha", "1.0.0")]);
        var stream = new MemoryStream();

        SaveHeaderCodec.Write(stream, Header(report.LoadSet));
        stream.Position = 0;
        var read = SaveHeaderCodec.ReadHeader(stream);

        Assert.Equal("valley", read.SeedText);
        Assert.Equal(2048, read.MapSideCells);
        Assert.Equal(["zeta", "alpha"], read.Mods.Select(mod => mod.Id));
        Assert.Equal(["2.1.0", "1.0.0"], read.Mods.Select(mod => mod.Version));
        Assert.Equal(Fingerprint(3), read.Mods[0].Fingerprint.ToArray());
    }

    [Fact]
    public void TheSameMods_GiveNoNoticeAndAskNothing()
    {
        var player = new Player(answer: false);

        var report = ModSetCheck.Compare([Saved("alpha"), Saved("beta")], [Present("alpha"), Present("beta")]);

        Assert.Empty(report.Notices);
        Assert.False(report.Blocked);
        Assert.True(ModSetCheck.Accept(report, player));
        Assert.Equal(0, player.ModQuestions);
    }

    // CA-GUA014-1: what blocks.
    [Theory]
    [InlineData(null, false, ModNoticeKind.Missing)]
    [InlineData("2.0.0", false, ModNoticeKind.MajorChanged)]
    [InlineData("0.9.0", false, ModNoticeKind.MajorChanged)]
    [InlineData("10.0.0", false, ModNoticeKind.MajorChanged)]
    [InlineData("1.0.0", true, ModNoticeKind.Faulty)]
    public void AModThatCannotBeUsed_Blocks(string? installed, bool faulty, ModNoticeKind expected)
    {
        var player = new Player(answer: true);
        PresentMod[] present = installed is null ? [] : [Present("alpha", installed) with { Faulty = faulty }];

        var report = ModSetCheck.Compare([Saved("alpha", "1.0.0")], present);

        var notice = Assert.Single(report.Notices);
        Assert.Equal(expected, notice.Kind);
        Assert.Equal("alpha", notice.ModId);
        Assert.Equal("1.0.0", notice.SavedVersion);
        Assert.Equal(installed, notice.InstalledVersion);
        Assert.True(report.Blocked);
        Assert.Empty(report.LoadSet);
        Assert.False(ModSetCheck.Accept(report, player));
        Assert.Equal(0, player.ModQuestions);
    }

    // CA-GUA014-1: the same major warns and lets in or cancels.
    [Theory]
    [InlineData("1.0.1", true)]
    [InlineData("1.3.0", false)]
    public void AnotherVersionOfTheSameMajor_WarnsAndThePlayerChooses(string installed, bool answer)
    {
        var player = new Player(answer);

        var report = ModSetCheck.Compare([Saved("alpha", "1.0.0")], [Present("alpha", installed, mark: 2)]);

        var notice = Assert.Single(report.Notices);
        Assert.Equal(new ModNotice(ModNoticeKind.VersionChanged, "alpha", "1.0.0", installed), notice);
        Assert.False(report.Blocked);
        Assert.Equal(answer, ModSetCheck.Accept(report, player));
        Assert.Equal(1, player.ModQuestions);
    }

    // CA-GUA014-1: active mods the game did not use are switched off for it.
    [Fact]
    public void AnActiveModTheGameDidNotUse_IsLeftOut()
    {
        var report = ModSetCheck.Compare(
            [Saved("alpha")],
            [Present("extra"), Present("alpha"), Present("off") with { Active = false }]);

        Assert.Equal(new ModNotice(ModNoticeKind.ExtraDeactivated, "extra", null, "1.0.0"), Assert.Single(report.Notices));
        Assert.Equal(["alpha"], report.LoadSet.Select(mod => mod.Id));
        Assert.False(report.Blocked);
    }

    [Fact]
    public void AModSwitchedOffThatTheGameUsed_IsLoaded()
    {
        var report = ModSetCheck.Compare([Saved("alpha")], [Present("alpha") with { Active = false }]);

        Assert.Empty(report.Notices);
        Assert.Equal(["alpha"], report.LoadSet.Select(mod => mod.Id));
    }

    // CA-GUA014-3.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AnotherFingerprintOfTheSameVersion_WarnsButDoesNotBlock(bool answer)
    {
        var report = ModSetCheck.Compare([Saved("alpha")], [Present("alpha", mark: 2)]);

        Assert.Equal(
            new ModNotice(ModNoticeKind.ContentChanged, "alpha", "1.0.0", "1.0.0"), Assert.Single(report.Notices));
        Assert.False(report.Blocked);
        Assert.Equal(answer, ModSetCheck.Accept(report, new Player(answer)));
    }

    // Determinism: the load order is that of the save, whatever the player has now.
    [Fact]
    public void TheLoadOrder_IsThatOfTheSave()
    {
        var report = ModSetCheck.Compare(
            [Saved("zeta"), Saved("alpha")], [Present("alpha"), Present("zeta")]);

        Assert.Equal(["zeta", "alpha"], report.LoadSet.Select(mod => mod.Id));
        Assert.Equal(new ModNotice(ModNoticeKind.OrderChanged, null), Assert.Single(report.Notices));
    }

    // CA-GUA014-2, in the received list.
    [Theory]
    [InlineData("", "1.0.0")]
    [InlineData("Alpha", "1.0.0")]
    [InlineData("al-pha", "1.0.0")]
    [InlineData("alpha\n", "1.0.0")]
    [InlineData("alphá", "1.0.0")]
    [InlineData("alpha", "1.0")]
    [InlineData("alpha", "1.0.0.0")]
    [InlineData("alpha", "1.0.0-beta")]
    [InlineData("alpha", "01.0.0")]
    [InlineData("alpha", "1.0.0\n")]
    [InlineData("alpha", "١.0.0")]
    public void AnIdOrAVersionOfAnotherForm_IsRejectedInTheList(string id, string version) =>
        Assert.Throws<ArgumentException>(() => ModSetCheck.Compare([], [Present(id, version)]));

    // CA-GUA014-2, in the header.
    [Theory]
    [InlineData("zeta", "Zeta")]
    [InlineData("zeta", "ze-a")]
    [InlineData("zeta", "ze a")]
    [InlineData("1.0.0", "1.0.x")]
    [InlineData("1.0.0", "1.000")]
    public void AnIdOrAVersionOfAnotherForm_IsRejectedInTheHeader(string written, string patched)
    {
        var bytes = Written(Header([Saved("zeta", "1.0.0")]));
        var at = bytes.AsSpan().IndexOf(Encoding.UTF8.GetBytes(written));
        Encoding.UTF8.GetBytes(patched).CopyTo(bytes.AsSpan(at));
        BinaryPrimitives.WriteUInt64LittleEndian(
            bytes.AsSpan(bytes.Length - HashBytes), XxHash64.Hash(bytes.AsSpan(..^HashBytes), seed: 0));

        Assert.Throws<InvalidDataException>(() => SaveHeaderCodec.ReadHeader(new MemoryStream(bytes)));
    }

    [Theory]
    [InlineData("Zeta", "1.0.0")]
    [InlineData("zeta", "1.0")]
    public void AHeaderThatCouldNotBeReadBack_IsNotWritten(string id, string version)
    {
        var stream = new MemoryStream();

        Assert.Throws<ArgumentException>(() => SaveHeaderCodec.Write(stream, Header([Saved(id, version)])));
        Assert.Equal(0, stream.Length);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OtherDataWithTheSameMods_WarnsAndThePlayerChooses(bool answer)
    {
        var content = ContentSet.Create(new Dictionary<string, object>());
        var player = new Player(answer);

        var accepted = ModSetCheck.AcceptData(
            Header([]) with { DataHash = "another" }, content, ModSetCheck.Compare([], []), player);

        Assert.Equal(answer, accepted);
        Assert.Equal(("another", content.Hash), player.DataQuestion);
    }

    [Fact]
    public void TheSameData_AsksNothing()
    {
        var content = ContentSet.Create(new Dictionary<string, object>());
        var player = new Player(answer: false);

        var accepted = ModSetCheck.AcceptData(
            Header([]) with { DataHash = content.Hash }, content, ModSetCheck.Compare([], []), player);

        Assert.True(accepted);
        Assert.Null(player.DataQuestion);
    }

    // The player has already accepted that the mod is another one: its data are expected to differ.
    [Theory]
    [InlineData("1.1.0", 1)]
    [InlineData("1.0.0", 2)]
    public void OtherDataBecauseAModChanged_AsksNothingMore(string installed, byte mark)
    {
        var report = ModSetCheck.Compare([Saved("alpha")], [Present("alpha", installed, mark)]);
        var player = new Player(answer: false);

        var accepted = ModSetCheck.AcceptData(
            Header([]) with { DataHash = "another" }, ContentSet.Create(new Dictionary<string, object>()), report, player);

        Assert.True(accepted);
        Assert.Null(player.DataQuestion);
    }

    private static SavedMod Saved(string id, string version = "1.0.0", byte mark = 1) =>
        new(id, version, Fingerprint(mark));

    private static PresentMod Present(string id, string version = "1.0.0", byte mark = 1) =>
        new(id, version, Fingerprint(mark));

    private static byte[] Fingerprint(byte value) => Enumerable.Repeat(value, 32).ToArray();

    private static byte[] Written(SaveHeader header)
    {
        var stream = new MemoryStream();
        SaveHeaderCodec.Write(stream, header);
        return stream.ToArray();
    }

    private static SaveHeader Header(IReadOnlyList<SavedMod> mods) => new()
    {
        GameVersion = "0.1.0",
        SeedText = "valley",
        GeneratorVersion = 1,
        ValleyHash = 1,
        MapSideCells = 2048,
        ChunkSideCells = 16,
        RandomVersion = 1,
        RollPurposes = [],
        DetMathVersion = 1,
        DataHash = "ab12",
        SchemaVersions = [],
        Mods = mods,
        WorldStepSeconds = 60,
        SubstepsPerNaturalDay = 1440,
        WaterDelaySteps = 8,
        Step = 5,
        Finished = false,
        River = true,
        AbsentSystems = [],
    };

    private sealed class Player(bool answer) : ILoadDecisions
    {
        public int ModQuestions { get; private set; }

        public (string Saved, string Current)? DataQuestion { get; private set; }

        public bool EnterWithModDifferences(ModSetReport report)
        {
            ModQuestions++;
            return answer;
        }

        public bool EnterWithChangedData(string savedHash, string currentHash)
        {
            DataQuestion = (savedHash, currentHash);
            return answer;
        }
    }
}
