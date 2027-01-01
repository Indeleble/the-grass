using TheGrass.Presentation.Valley;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Publication;
using Xunit;

namespace TheGrass.Presentation.Tests.Valley;

public class ReliefListenerTests
{
    [Fact]
    public void AChunkOfReliefIsPassedOn()
    {
        var times = 0;
        var listener = new ReliefListener(() => times++);

        listener.OnChunkApplied(ValleyTerrainFeed.ReliefLayer, 3);

        Assert.Equal(1, times);
    }

    [Fact]
    public void AChunkOfAnotherLayerIsNot()
    {
        var times = 0;
        var listener = new ReliefListener(() => times++);

        listener.OnChunkApplied(ValleyTerrainFeed.SubstrateLayer, 3);
        listener.OnChunkApplied(new LayerId(8), 3);

        Assert.Equal(0, times);
    }
}
