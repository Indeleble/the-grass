using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>Story tools 157: a wall taken down in the game as the player asks for it, without settlers.</summary>
public sealed class WallDemolitionSessionTests
{
    private const int Side = 32;

    // CA-157: what the player points at is told by the published section, and the command takes the wall down.
    [Fact]
    public void DemolishingThePublishedWall_TakesItDownInTheNextStep_WithTheGroundAndTheStockpilesAsTheyWere()
    {
        var session = WithAFreeWall();
        var published = Assert.Single(PublishedWalls(session).Select(wall => wall.Wall).Distinct());
        var ground = Heights(session);

        session.Commands.PlayerInbox.Submit(new DemolishWallCommand(published));
        SessionFixture.Run(session, 2);

        Assert.Empty(PublishedWalls(session));
        Assert.Equal(ground, Heights(session));
        Assert.Equal(0, session.Terraforming.Stockpiles.Ids.Sum(session.Terraforming.Stockpiles.ContentOf));
        Assert.Empty(session.ConservationViolations);
    }

    // CA-157: two walls of one order are told apart.
    [Fact]
    public void ThePublishedSections_SayWhichWallTheyAreOf()
    {
        var session = Built(new WallLine(Column(10), StepDirection.East, 0, 1_000), new WallLine(
            Column(20), StepDirection.East, 0, 1_000));

        var walls = PublishedWalls(session);

        var west = Assert.Single(walls.Where(wall => Column(10).Contains(wall.Cell)).Select(wall => wall.Wall).Distinct());
        var east = Assert.Single(walls.Where(wall => Column(20).Contains(wall.Cell)).Select(wall => wall.Wall).Distinct());
        Assert.NotEqual(west, east);
        Assert.All([west, east], id => Assert.True(session.Terraforming.Orders.Walls.TryGet(id, out _)));
    }

    // CA-157: saved with the demolition on its way, loaded and continued.
    [Fact]
    public void ADemolition_SavedLoadedAndContinued_GivesTheSameHash()
    {
        var played = WithAFreeWall();
        var wall = PublishedWalls(played)[0].Wall;
        played.Commands.PlayerInbox.Submit(new DemolishWallCommand(wall));
        SessionFixture.Run(played, 1);

        var loaded = Loaded(played);
        SessionFixture.Run(played, 10);
        SessionFixture.Run(loaded, 10);

        Assert.False(loaded.Terraforming.Orders.Walls.TryGet(wall, out _));
        Assert.Equal(played.World.ComputeHash().Total, loaded.World.ComputeHash().Total);
    }

    private static CellIndex[] Cells(int x) => [.. Enumerable.Range(8, 4).Select(z => new CellIndex((z * Side) + x))];

    private static ImmutableArray<CellIndex> Column(int x) => [.. Cells(x)];

    private static GameSession WithAFreeWall() => Built(new WallLine(Column(10), StepDirection.East, 0, 1_000));

    private static GameSession Built(params WallLine[] walls)
    {
        var session = GameSession.Build(SessionFixture.Request());
        session.Commands.PlayerInbox.Submit(new ConfirmWorkOrderCommand([], [.. walls]));
        SessionFixture.Run(session, 4);
        return session;
    }

    private static int[] Heights(GameSession session) =>
        [.. Enumerable.Range(0, session.Terrain.Shape.CellCount)
            .Select(cell => session.Terrain.Surface(new(cell)).Units)];

    // The walls of the latest publication that carried the earthworks.
    private static ImmutableArray<StandingWall> PublishedWalls(GameSession session)
    {
        var walls = ImmutableArray<StandingWall>.Empty;
        var seen = false;
        SessionFixture.Run(session, 1);
        while (session.View.TryTakeNext(out var publication))
        {
            var earthworks = publication.Shared<PublishedEarthworks>();
            if (earthworks.Length > 0)
            {
                (walls, seen) = (earthworks[^1].Walls, true);
            }

            session.View.Release(publication);
        }

        Assert.True(seen);
        return walls;
    }

    private static GameSession Loaded(GameSession played)
    {
        var sections = played.Saves.RequestSave(SaveMode.Frozen).Sections!;
        var loaded = GameSession.Build(SessionFixture.Request() with
        {
            LoadsASave = true,
            CompletedSteps = played.World.StepCount,
        });
        SaveCoordinator.Restore(sections, loaded.World, new SameContent());
        return loaded;
    }

    private sealed class SameContent : ILoadContext
    {
        public SaveHeader Header => throw new NotSupportedException();

        public int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds)
        {
            var resources = SessionBase.TableOf<ResourceDefinition>(SessionFixture.Content);
            return table == "resources"
                ? [.. savedTextIds.Select(resources.IdOf)]
                : [.. Enumerable.Range(0, savedTextIds.Count)];
        }
    }
}
