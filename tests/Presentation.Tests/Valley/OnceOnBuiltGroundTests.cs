using System;
using TheGrass.Presentation.Valley;
using Xunit;

namespace TheGrass.Presentation.Tests.Valley;

public class OnceOnBuiltGroundTests
{
    [Fact]
    public void ItWaitsWhileTheGroundIsNotBuilt()
    {
        var times = 0;
        var wait = new OnceOnBuiltGround(() => times++);

        wait.Frame(groundIsBuilt: false);
        wait.Frame(groundIsBuilt: false);

        Assert.Equal(0, times);
        Assert.True(wait.IsAwaiting);
    }

    [Fact]
    public void ItIsDoneOnTheFirstFrameWithTheGroundAndNeverAgain()
    {
        var times = 0;
        var wait = new OnceOnBuiltGround(() => times++);

        wait.Frame(groundIsBuilt: false);
        wait.Frame(groundIsBuilt: true);
        wait.Frame(groundIsBuilt: true);

        Assert.Equal(1, times);
        Assert.False(wait.IsAwaiting);
    }

    [Fact]
    public void OneThatFailsIsStillAwaiting()
    {
        var wait = new OnceOnBuiltGround(() => throw new InvalidOperationException());

        Assert.Throws<InvalidOperationException>(() => wait.Frame(groundIsBuilt: true));

        Assert.True(wait.IsAwaiting);
    }
}
