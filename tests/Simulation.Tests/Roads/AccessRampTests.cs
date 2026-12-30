using System.Linq;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story caminos 042: the ramp a road leaves a deck with, over samples every 500 mm. Heights are in the fine units
// of the ground: 10 000 000 to the metre.
public sealed class AccessRampTests
{
    private const long Metre = 10_000_000;

    // A rise of a quarter of the run: 125 mm between two samples.
    private const int QuarterPpm = 250_000;
    private const long Step = 125 * 10_000;

    private static readonly long[] Distances = [.. Enumerable.Range(0, 11).Select(i => i * 500L)];

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void Ramp_LeavesTheEndAtTheLimit_UntilItReachesTheProfile(int sign)
    {
        var heights = new long[Distances.Length];

        var foot = AccessRamp.Lay(heights, Distances, new(0, 10, sign * 4 * Step), QuarterPpm);

        Assert.Equal(4, foot);
        Assert.Equal([4, 3, 2, 1, 0, 0, 0, 0, 0, 0, 0], heights.Select(height => (int)(sign * height / Step)));
    }

    [Fact]
    public void Ramp_FromTheOtherEnd_RunsBackwards()
    {
        var heights = new long[Distances.Length];

        var foot = AccessRamp.Lay(heights, Distances, new(10, 0, 2 * Step), QuarterPpm);

        Assert.Equal(8, foot);
        Assert.Equal([0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 2], heights.Select(height => (int)(height / Step)));
    }

    // Within one step of the profile there is nothing to ramp.
    [Theory]
    [InlineData(0L, 1)]
    [InlineData(Step, 1)]
    [InlineData(Step + 1, 2)]
    public void Ramp_OfAnEndWithinOneStep_IsNone(long end, int expectedFoot)
    {
        var heights = new long[Distances.Length];

        var foot = AccessRamp.Lay(heights, Distances, new(0, 10, end), QuarterPpm);

        Assert.Equal(expectedFoot, foot);
        Assert.Equal(end, heights[0]);
    }

    // The far sample is a node: it is never moved, so what the ramp cannot reach is a step over the limit.
    [Fact]
    public void Ramp_ThatDoesNotReachTheProfile_LeavesTheFarSampleWhereItWas()
    {
        var heights = new long[Distances.Length];

        var foot = AccessRamp.Lay(heights, Distances, new(0, 10, 2 * Metre), QuarterPpm);

        Assert.Null(foot);
        Assert.Equal(0, heights[10]);
        Assert.Equal((2 * Metre) - (9 * Step), heights[9]);
    }
}
