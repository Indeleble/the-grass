using TheGrass.Simulation.Session;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>What the root gives a view to evaluate a roads plan (story herramientas 025), with the data of data/.</summary>
public sealed class SessionRoadPlanningTests
{
    // CA-H025-1
    [Fact]
    public void TheGame_ExposesTheVeryRulesTheHandlersEvaluateWith()
    {
        var session = GameSession.Build(SessionFixture.Request());

        Assert.Same(session.Roads.Rules, session.RoadPlanning.Rules);
    }

    // CA-H025-1
    [Fact]
    public void TheGame_ExposesTheShapeOfItsMap()
    {
        var session = GameSession.Build(SessionFixture.Request());

        Assert.Equal(session.Terrain.Shape.ChunkCount, session.RoadPlanning.Shape.ChunkCount);
    }
}
