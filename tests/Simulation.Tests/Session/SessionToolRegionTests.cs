using System.Linq;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>The terrain publisher of the root is built with the data of the terraforming table (story herramientas-031).</summary>
public sealed class SessionToolRegionTests
{
    // CA-H031-2: the root builds the publisher with the cap of data/, and the column of a region reaches the view.
    [Fact]
    public void ARegionOfTheView_GetsItsColumnFromThePublisherOfTheRoot()
    {
        var session = GameSession.Build(SessionFixture.Request());
        session.View.SetInterest(new ViewInterest([], false) { ToolRegionChunks = [0] });

        SessionFixture.Run(session, 1);

        Assert.Contains(0, ChunksOf(session, TerrainViewLayers.ColumnFillCount));
    }

    private static int[] ChunksOf(GameSession session, LayerId layer)
    {
        var chunks = new System.Collections.Generic.List<int>();
        while (session.View.TryTakeNext(out var publication))
        {
            chunks.AddRange(publication.Chunks.Headers.ToArray().Where(header => header.Layer == layer).Select(header => header.ChunkIndex));
            session.View.Release(publication);
        }

        return [.. chunks];
    }
}
