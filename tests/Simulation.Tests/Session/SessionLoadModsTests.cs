using System.IO;
using TheGrass.Simulation.Mods;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.Guardado;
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

        var load = Load(Saved(Mod("alpha", "1.0.0")), new Decisions(true), mods);

        Assert.Equal(LoadStatus.ModsDiffer, load.Result.Status);
        Assert.True(load.Result.Mods!.Blocked);
        Assert.Null(load.Session);
        Assert.False(started);
    }

    // CA-MON027-2: the same major with another version is for the player to decide.
    [Fact]
    public void Load_WithAnotherVersionOfAMod_EntersIfThePlayerSaysSo()
    {
        var load = Load(Saved(Mod("alpha", "1.0.0")), new Decisions(true), Mod("alpha", "1.1.0"));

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
            new Decisions(true),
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
        var save = WithHeader(
            Saved(), header => header with { MapSideCells = mapSide, ChunkSideCells = chunkSide });

        var load = Load(save, decisions: null);

        Assert.Equal(LoadStatus.Damaged, load.Result.Status);
        Assert.Contains("side", load.Result.Detail);
        Assert.Null(load.Session);
    }

    // CA-H036-1, CA-H036-3: a save of other data is refused without a decision, and nothing is mounted.
    [Fact]
    public void Load_OfASaveOfOtherData_WithoutADecision_IsRefused()
    {
        var load = Load(SavedWithDataHash("x"), decisions: null);

        Assert.Equal(LoadStatus.DataDiffers, load.Result.Status);
        Assert.Null(load.Session);
        Assert.Null(load.Result.World);
    }

    // CA-H036-2, CA-H036-3: the player decides.
    [Theory]
    [InlineData(true, LoadStatus.Loaded)]
    [InlineData(false, LoadStatus.DataDiffers)]
    public void Load_OfASaveOfOtherData_FollowsTheDecision(bool answer, LoadStatus expected)
    {
        var decisions = new Decisions(answer);

        var load = Load(SavedWithDataHash("x"), decisions);

        Assert.Equal(expected, load.Result.Status);
        Assert.Equal(answer, load.Session is not null);
    }

    // CA-H036-3: with the same data nothing is asked and the game loads as ever.
    [Fact]
    public void Load_OfASaveOfTheSameData_DoesNotAsk()
    {
        var decisions = new Decisions(Answer: false);

        var load = Load(Saved(), decisions);

        Assert.Equal(LoadStatus.Loaded, load.Result.Status);
        Assert.Equal(0, decisions.DataAsked);
    }

    private static byte[] SavedWithDataHash(string hash) =>
        SessionContinuityTests.SaveFile(
            GameSession.Build(SessionFixture.Request()), header => header with { DataHash = hash });

    // Written by hand: the codec would not write a header like some of these.
    private static byte[] WithHeader(byte[] save, System.Func<SaveHeader, SaveHeader> change)
    {
        var source = new MemoryStream(save);
        var header = change(SaveHeaderCodec.ReadHeader(source));
        return [.. HandWrittenHeader.Frame(header), .. save[(int)source.Position..]];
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

    private sealed class Decisions(bool Answer) : ILoadDecisions
    {
        public int DataAsked { get; private set; }

        public bool EnterWithModDifferences(ModSetReport report) => Answer;

        public bool EnterWithChangedData(string savedHash, string currentHash)
        {
            DataAsked++;
            return Answer;
        }
    }
}
