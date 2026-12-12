using System.IO;
using TheGrass.Simulation.Mods;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Session;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>Loading compares the mods and the map of the header with what the host hands (ADR-0012 D3, D12).</summary>
public sealed class SessionLoadModsTests
{
    // CA-MON027-1: nothing is mounted or started when the save cannot be entered.
    [Theory]
    [InlineData(null)]
    [InlineData("2.0.0")]
    [InlineData("0.9.0")]
    public void Load_WithAModMissingOrOfAnotherMajor_IsRefusedBeforeMounting(string? installed)
    {
        var started = false;
        LoadedMod[] mods = installed is null ? [] : [Mod("alpha", installed, () => started = true)];

        var load = Load(Saved(Mod("alpha", "1.0.0")), new Decisions(Answer: true), mods);

        Assert.Equal(LoadStatus.ModsDiffer, load.Result.Status);
        Assert.True(load.Result.Mods!.Blocked);
        Assert.Null(load.Session);
        Assert.False(started);
    }

    // CA-MON027-2: the same major with another version is for the player to decide.
    [Fact]
    public void Load_WithAnotherVersionOfAMod_EntersIfThePlayerSaysSo()
    {
        var load = Load(Saved(Mod("alpha", "1.0.0")), new Decisions(Answer: true), Mod("alpha", "1.1.0"));

        Assert.Equal(LoadStatus.Loaded, load.Result.Status);
        Assert.NotNull(load.Session);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Load_WithAnotherVersionOfAMod_IsRefusedWithoutAYes(bool asked)
    {
        var decisions = asked ? new Decisions(Answer: false) : null;

        var load = Load(Saved(Mod("alpha", "1.0.0")), decisions, Mod("alpha", "1.1.0"));

        Assert.Equal(LoadStatus.ModsDiffer, load.Result.Status);
        Assert.False(load.Result.Mods!.Blocked);
        Assert.Null(load.Session);
    }

    // CA-MON027-3: a mod the save did not use is left out of this game.
    [Fact]
    public void Load_WithAModTheSaveDidNotUse_LeavesItOut()
    {
        var started = false;

        var load = Load(
            Saved(Mod("alpha", "1.0.0")),
            new Decisions(Answer: true),
            Mod("alpha", "1.0.0"),
            Mod("beta", "1.0.0", () => started = true));

        Assert.Equal(LoadStatus.Loaded, load.Result.Status);
        Assert.Equal("alpha", Assert.Single(load.Session!.Mods).Id);
        Assert.False(started);
    }

    // CA-MON027-4: the reason given is the real one, not a damaged terrain section.
    [Theory]
    [InlineData(64, 16)]
    [InlineData(32, 8)]
    public void Load_OfASaveOfAnotherMapOrChunkSide_IsRefusedWithThatReason(int mapSide, int chunkSide)
    {
        var save = SessionContinuityTests.SaveFile(
            GameSession.Build(SessionFixture.Request()),
            header => header with { MapSideCells = mapSide, ChunkSideCells = chunkSide });

        var load = Load(save, decisions: null);

        Assert.Equal(LoadStatus.Damaged, load.Result.Status);
        Assert.Contains("side", load.Result.Detail);
        Assert.Null(load.Session);
    }

    private static LoadedMod Mod(string id, string version, System.Action? started = null) =>
        new(id, version, new ScriptedMod(_ => started?.Invoke()));

    private static byte[] Saved(params LoadedMod[] mods) =>
        SessionContinuityTests.SaveFile(GameSession.Build(SessionFixture.Request(mods: mods)));

    private static SessionLoadResult Load(byte[] save, ILoadDecisions? decisions, params LoadedMod[] mods) =>
        SessionLoad.Load(
            new MemoryStream(save),
            _ => SessionFixture.Request(mods: mods),
            new ContentAliasTable([]),
            decisions);

    private sealed record Decisions(bool Answer) : ILoadDecisions
    {
        public bool EnterWithModDifferences(ModSetReport report) => Answer;

        public bool EnterWithChangedData(string savedHash, string currentHash) => Answer;
    }
}
