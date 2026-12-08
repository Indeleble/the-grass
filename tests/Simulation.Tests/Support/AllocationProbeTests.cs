using Xunit;

namespace TheGrass.Simulation.Tests.Support;

public sealed class AllocationProbeTests
{
    private const int MeasuredPasses = 100;

    private byte[]? _sink;

    [Fact]
    public void AllocationsThatStopAfterWarmingUp_AreNotCounted()
    {
        var bytes = AllocationProbe.SteadyStateBytes(MeasuredPasses, pass => AllocateIf(pass < 150));

        Assert.Equal(0, bytes);
    }

    // What a recompilation in the middle of a measurement looks like: a burst that never comes back.
    [Fact]
    public void ABurstThatHitsOnlyOneMeasurement_IsNotCounted()
    {
        var bytes = AllocationProbe.SteadyStateBytes(MeasuredPasses, pass => AllocateIf(pass is >= 200 and < 300));

        Assert.Equal(0, bytes);
    }

    [Fact]
    public void AnAllocationInEveryPass_IsCounted()
    {
        var bytes = AllocationProbe.SteadyStateBytes(MeasuredPasses, _ => AllocateIf(true));

        Assert.True(bytes > 0);
    }

    [Fact]
    public void AnAllocationEveryFewPasses_IsCounted()
    {
        var bytes = AllocationProbe.SteadyStateBytes(MeasuredPasses, pass => AllocateIf(pass % 50 == 0));

        Assert.True(bytes > 0);
    }

    private void AllocateIf(bool condition)
    {
        if (condition)
        {
            _sink = new byte[16];
        }
    }
}
