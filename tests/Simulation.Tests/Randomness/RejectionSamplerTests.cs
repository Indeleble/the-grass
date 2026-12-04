using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Randomness;
using Xunit;

namespace TheGrass.Simulation.Tests.Randomness;

public class RejectionSamplerTests
{
    private const string Seed = "the-grass";

    [Theory]
    [InlineData(1u)]
    [InlineData(2u)]
    [InlineData(7u)]
    public void FirstAccepted_WhenNothingIsAccepted_ConsumesEveryIndexAndIsExhausted(uint maxAttempts)
    {
        List<uint> consumed = [];

        var accepted = RejectionSampler.FirstAccepted(maxAttempts, Recording(consumed, _ => false));

        Assert.Null(accepted);
        Assert.Equal(Indices(maxAttempts), consumed);
    }

    [Theory]
    [InlineData(0u)]
    [InlineData(3u)]
    [InlineData(6u)]
    public void FirstAccepted_StopsAtTheAcceptedAttempt(uint winner)
    {
        List<uint> consumed = [];

        var accepted = RejectionSampler.FirstAccepted(7, Recording(consumed, index => index >= winner));

        Assert.Equal(winner, accepted);
        Assert.Equal(Indices(winner + 1), consumed);
    }

    [Fact]
    public void FirstAccepted_WithoutAttempts_Throws()
    {
        Assert.ThrowsAny<ArgumentException>(() => RejectionSampler.FirstAccepted(0, _ => true));
    }

    [Fact]
    public void FirstAccepted_OverTheRollsOfOneKey_IsTheSameInTwoRuns()
    {
        const uint MaxAttempts = 16;
        var key = new RollKey(new RollPurpose(StableHash.OfText("test.rejection")), 17);

        uint? Run()
        {
            var random = new KeyedRandom(WorldSeed.FromText(Seed));
            return RejectionSampler.FirstAccepted(MaxAttempts, index => random.Chance(key, 1, 4, index));
        }

        Assert.Equal(Run(), Run());
    }

    private static Func<uint, bool> Recording(List<uint> consumed, Func<uint, bool> accepts) =>
        index =>
        {
            consumed.Add(index);
            return accepts(index);
        };

    private static IEnumerable<uint> Indices(uint count) => Enumerable.Range(0, (int)count).Select(i => (uint)i);
}
