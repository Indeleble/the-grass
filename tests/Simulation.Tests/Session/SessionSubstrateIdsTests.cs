using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Session;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>The order of the substrates a game publishes, for the view to colour (render-del-terreno-y-camara 028a).</summary>
public sealed class SessionSubstrateIdsTests
{
    // Not in alphabetical order, so that a list sorted on the way out is told apart.
    private static readonly string[] Ids = ["substrate.sand", "substrate.earth", "substrate.clay"];

    // CA-H028a-1
    [Fact]
    public void SubstrateIds_OfANewGame_AreThoseOfItsTerrainInOrder()
    {
        var session = GameSession.Build(Request());

        Assert.Equal(Ids, session.SubstrateIds);
    }

    // CA-H028a-1
    [Fact]
    public void SubstrateIds_OfALoadedGame_AreThoseOfItsTerrainInOrder()
    {
        var saved = GameSession.Build(Request());
        var sections = saved.Saves.RequestSave(SaveMode.Frozen).Sections!;
        var loaded = GameSession.Build(Request() with { LoadsASave = true });

        SaveCoordinator.Restore(sections, loaded.World, new SameContent());

        Assert.Equal(Ids, loaded.SubstrateIds);
    }

    // CA-H028a-1: read-only for whoever asks.
    [Fact]
    public void SubstrateIds_CannotBeWrittenThrough()
    {
        var session = GameSession.Build(Request());

        Assert.True(((IList<string>)session.SubstrateIds).IsReadOnly);
        Assert.False(session.SubstrateIds is string[]);
    }

    // CA-H028a-6
    [Fact]
    public void SubstrateIds_ReadingThem_LeavesTheHashOfTheStateAsItWas()
    {
        var session = GameSession.Build(Request());
        var before = session.World.ComputeHash().Total;

        _ = session.SubstrateIds.ToArray();

        Assert.Equal(before, session.World.ComputeHash().Total);
    }

    private static SessionRequest Request()
    {
        var request = SessionFixture.Request();
        return request with { Terrain = request.Terrain with { SubstrateIds = Ids } };
    }

    private sealed class SameContent : ILoadContext
    {
        public SaveHeader Header => throw new System.NotSupportedException();

        public int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds) =>
            [.. Enumerable.Range(0, savedTextIds.Count)];
    }
}
