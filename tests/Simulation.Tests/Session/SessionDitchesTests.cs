using System.IO;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>The ditches mounted in the root (obras-hidraulicas 006), over the small flat map of the fixture.</summary>
public sealed class SessionDitchesTests
{
    private const int Earth = 0;
    private const int StepsAfterLoad = 3;

    internal static readonly Ratio Slope = new(3, 1_000);

    [Fact]
    public void Build_InAGame_RegistersTheDitchAndDigsItsFaces()
    {
        var session = GameSession.Build(SessionFixture.Request());

        Send(session, Command(session, Straight()));

        var ditches = DitchesOf(session);
        var id = Assert.Single(ditches.Ids.ToArray());
        Assert.All(ditches.FacesOf(id), face => Assert.True(session.Terrain.TryGetChannel(face.Face, out _)));
    }

    [Fact]
    public void SavedWithADitch_AndLoadedByTheRoot_GivesTheSameHashAndChain()
    {
        var played = GameSession.Build(SessionFixture.Request());
        Send(played, Command(played, Straight()));

        var loaded = Load(played);

        Assert.True(loaded.Result.Status == LoadStatus.Loaded, $"{loaded.Result}");
        var id = Assert.Single(DitchesOf(played).Ids.ToArray());
        Assert.Equal(DitchesOf(played).FacesOf(id), DitchesOf(loaded.Session!).FacesOf(id));
        Assert.Equal(played.World.ComputeHash().Total, loaded.Session!.World.ComputeHash().Total);

        // The first step after loading hands the whole table of canals to the water again (ADR-0002 D11).
        SessionFixture.Run(played, StepsAfterLoad);
        SessionFixture.Run(loaded.Session!, StepsAfterLoad);
        Assert.Equal(played.World.ComputeHash().Total, loaded.Session!.World.ComputeHash().Total);
    }

    // Until the command carries them, a new ditch takes the width and depth of its type and opens nowhere.
    [Fact]
    public void Build_InAGame_GivesTheDitchTheDefaultProfileOfItsType()
    {
        var session = GameSession.Build(SessionFixture.Request());

        Send(session, Command(session, Straight()));

        var ditches = DitchesOf(session);
        var id = Assert.Single(ditches.Ids.ToArray());
        var profile = ditches.DitchOf(id).Profile;
        Assert.True(profile.WidthCm > 0 && profile.DepthUnits > 0, $"{profile}");
        Assert.False(profile.OpensAtStart || profile.OpensAtEnd);
        Assert.All(ditches.FacesOf(id), face =>
        {
            Assert.True(session.Terrain.TryGetChannel(face.Face, out var canal));
            Assert.Equal(profile.WidthCm, canal.WidthCm);
        });
    }

    // In a game every canal is of a ditch: the grid alone admits any.
    [Fact]
    public void Load_WithACanalOfNoDitch_IsRefusedAsDamaged()
    {
        var played = GameSession.Build(SessionFixture.Request());
        Send(played, Command(played, Straight()));
        var loose = new FaceChannelRow(
            played.Terrain.Shape.EastFace(new CellIndex(700)), 50, 90_000, 2_000, 1_000, false);
        new TerrainEditor(played.Terrain).Apply(TerrainEdit.ChannelPlacement(new[] { loose }));
        SessionFixture.Run(played, 1);

        var loaded = Load(played);

        Assert.Equal(LoadStatus.Damaged, loaded.Result.Status);
        Assert.Contains("no ditch", loaded.Result.Detail, System.StringComparison.Ordinal);
    }

    internal static Ditches DitchesOf(GameSession session) =>
        Assert.Single(session.World.SavableStates().OfType<Ditches>());

    // The header the helper writes is that of the fixture, so the map and the seed of the game are put over it.
    internal static SessionLoadResult Load(GameSession played, System.Func<SessionRequest>? request = null) =>
        SessionLoad.Load(
            new MemoryStream(SessionContinuityTests.SaveFile(played, header => header with
            {
                SeedText = played.Seed,
                MapSideCells = played.Terrain.Shape.WidthCells,
                ChunkSideCells = played.Terrain.Shape.ChunkSideCells,
            })),
            _ => request?.Invoke() ?? SessionFixture.Request(),
            new ContentAliasTable([]));

    // What the tool sends for a stroke it has resolved.
    internal static BuildDitchCommand Command(GameSession session, Stroke stroke)
    {
        var chain = ChainOf(session, stroke);

        return BuildDitches.CommandOf(stroke, Earth, Slope, [], [.. chain.Faces.Select(face => face.Face)]);
    }

    internal static ChannelChain ChainOf(GameSession session, Stroke stroke) => GridResolve.ResolveChannel(
        stroke, session.Terrain.Shape.WidthCells, session.Terrain.Shape.HeightCells, new BareFaces());

    internal static void Send(GameSession session, BuildDitchCommand command)
    {
        session.PlayerInbox.Submit(command);
        SessionFixture.Run(session, 1);
    }

    internal static Stroke Line(Mm2 start, Mm2 end) => new([new(start), new(end)], [default(Primitive)]);

    private static Stroke Straight() => Line(new(11_000, 25_000), new(41_000, 25_000));

    private sealed class BareFaces : IFaceReader
    {
        public FaceUse UseOf(FaceIndex face) => FaceUse.Free;
    }
}
