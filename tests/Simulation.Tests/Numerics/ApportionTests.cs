using System;
using System.Linq;
using System.Numerics;
using TheGrass.Simulation.Numerics;
using Xunit;

namespace TheGrass.Simulation.Tests.Numerics;

public class ApportionTests
{
    private const int CaseSeed = 20261204;
    private const int GeneratedCases = 20_000;
    private const int MaxParts = 12;

    // CA-N004-1
    [Fact]
    public void Split_HundredIntoThreeEqualWeights_SumsToHundredWithPartsWithinOne()
    {
        long[] parts = Split(100, 1, 1, 1);

        Assert.Equal(100, parts.Sum());
        Assert.True(parts.Max() - parts.Min() <= 1);
    }

    // CA-N004-1 and the implementation note: where the remainder goes changes saved games, so it is pinned.
    [Theory]
    [InlineData(100, new long[] { 1, 1, 1 }, new long[] { 33, 33, 34 })]
    [InlineData(101, new long[] { 1, 1, 1 }, new long[] { 33, 34, 34 })]
    [InlineData(2, new long[] { 1, 1, 1 }, new long[] { 0, 1, 1 })]
    [InlineData(10, new long[] { 3, 0, 3, 1 }, new long[] { 4, 0, 4, 2 })]
    public void Split_UnevenDivision_PlacesTheRemainderInTheDocumentedParts(long total, long[] weights, long[] expected)
    {
        Assert.Equal(expected, Split(total, weights));
    }

    // CA-N004-2. The seed fixes the sequence of cases; only the first failing one is reported.
    [Fact]
    public void Split_GeneratedCases_SumsToTotalAndStaysWithinOneOfTheExactShare()
    {
        var random = new Random(CaseSeed);
        string? firstFailure = null;

        for (int index = 0; index < GeneratedCases && firstFailure is null; index++)
        {
            long[] weights = NextWeights(random);
            long total = NextTotal(random);

            long[] parts = Split(total, weights);

            if (!IsValidSplit(total, weights, parts))
            {
                firstFailure = $"total {total}, weights [{string.Join(", ", weights)}], parts [{string.Join(", ", parts)}]";
            }
        }

        Assert.Null(firstFailure);
    }

    // CA-N004-2
    [Theory]
    [InlineData(0, new long[] { 1, 2, 3 }, new long[] { 0, 0, 0 })]
    [InlineData(7, new long[] { 0, 1, 0 }, new long[] { 0, 7, 0 })]
    [InlineData(long.MaxValue, new long[] { 1 }, new long[] { long.MaxValue })]
    [InlineData(long.MaxValue, new long[] { long.MaxValue }, new long[] { long.MaxValue })]
    [InlineData(long.MaxValue, new long[] { long.MaxValue - 1, 0, 1 }, new long[] { long.MaxValue - 1, 0, 1 })]
    [InlineData(long.MaxValue - 1, new long[] { 0, 1, 0, 1 }, new long[] { 0, (long.MaxValue - 1) / 2, 0, (long.MaxValue - 1) / 2 })]
    public void Split_BoundaryValues_GivesTheExactParts(long total, long[] weights, long[] expected)
    {
        Assert.Equal(expected, Split(total, weights));
    }

    // CA-N004-3: with total 0 there is nothing to hand out, so no weight is needed.
    [Theory]
    [InlineData(new long[0])]
    [InlineData(new long[] { 0, 0, 0 })]
    public void Split_ZeroTotalWithoutPositiveWeights_GivesZeroParts(long[] weights)
    {
        Assert.Equal(new long[weights.Length], Split(0, weights));
    }

    // CA-N004-3
    [Theory]
    [InlineData(1, new long[0])]
    [InlineData(1, new long[] { 0, 0, 0 })]
    public void Split_TotalWithoutPositiveWeights_ThrowsArgumentException(long total, long[] weights)
    {
        Assert.Throws<ArgumentException>(nameof(weights), () => Split(total, weights));
    }

    // CA-N004-3. A negative weight is invalid input whatever the total.
    [Theory]
    [InlineData(10, new long[] { -1 })]
    [InlineData(10, new long[] { 5, -1, 5 })]
    [InlineData(1, new long[] { 1, long.MinValue })]
    [InlineData(0, new long[] { 1, -1 })]
    public void Split_NegativeWeight_ThrowsArgumentOutOfRangeException(long total, long[] weights)
    {
        Assert.Throws<ArgumentOutOfRangeException>(nameof(weights), () => Split(total, weights));
    }

    // CA-N004-3
    [Theory]
    [InlineData(-1, new long[] { 1 })]
    [InlineData(long.MinValue, new long[] { 1, 1 })]
    [InlineData(-1, new long[0])]
    public void Split_NegativeTotal_ThrowsArgumentOutOfRangeException(long total, long[] weights)
    {
        Assert.Throws<ArgumentOutOfRangeException>(nameof(total), () => Split(total, weights));
    }

    // Boundary: the weights are added up in a long.
    [Fact]
    public void Split_WeightSumBeyondLong_ThrowsOverflowException()
    {
        Assert.Throws<OverflowException>(() => Split(1, long.MaxValue, 1));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void Split_PartsOfAnotherLength_ThrowsArgumentException(int length)
    {
        Assert.Throws<ArgumentException>("parts", () => Apportion.Split(10, [1, 1], new long[length]));
    }

    [Theory]
    [InlineData(-1, new long[] { 1, 1 })]
    [InlineData(10, new long[] { 0, 0 })]
    [InlineData(10, new long[] { 1, -1 })]
    [InlineData(10, new long[] { long.MaxValue, 1 })]
    public void Split_RejectedCall_LeavesThePartsUntouched(long total, long[] weights)
    {
        long[] parts = [7, 7];

        Exception? rejection = Record.Exception(() => Apportion.Split(total, weights, parts));

        Assert.True(rejection is ArgumentException or OverflowException);
        Assert.Equal([7, 7], parts);
    }

    // Determinism: neither a previous call nor the old content of the buffer changes the result.
    [Fact]
    public void Split_ReusedDirtyBuffer_GivesTheSamePartsAsAFreshOne()
    {
        long[] weights = [5, 0, 7, 11];
        long[] fresh = Split(1_000_003, weights);
        long[] reused = [-1, long.MaxValue, 42, long.MinValue];

        Apportion.Split(999, weights, reused);
        Apportion.Split(1_000_003, weights, reused);

        Assert.Equal(fresh, reused);
    }

    // Performance: the parts live in the caller's span.
    [Fact]
    public void Split_RepeatedCalls_AllocatesNothing()
    {
        long[] weights = [5, 0, 7, 11];
        long[] parts = new long[weights.Length];
        Apportion.Split(1, weights, parts);
        long before = GC.GetAllocatedBytesForCurrentThread();

        for (long total = 0; total < 1_000; total++)
        {
            Apportion.Split(total, weights, parts);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    private static long[] Split(long total, params long[] weights)
    {
        long[] parts = new long[weights.Length];
        Apportion.Split(total, weights, parts);
        return parts;
    }

    private static long[] NextWeights(Random random)
    {
        // Small weights exercise ties; large ones push the products past 64 bits.
        long limit = random.Next(2) == 0 ? 10 : long.MaxValue / MaxParts;
        long[] weights = new long[random.Next(1, MaxParts + 1)];
        for (int index = 0; index < weights.Length; index++)
        {
            weights[index] = random.Next(4) == 0 ? 0 : random.NextInt64(limit);
        }

        // At least one positive weight, so that every total can be handed out.
        weights[random.Next(weights.Length)] = random.NextInt64(1, limit);
        return weights;
    }

    private static long NextTotal(Random random) => random.Next(4) switch
    {
        0 => 0,
        1 => random.NextInt64(1_000),
        2 => long.MaxValue - random.NextInt64(1_000),
        _ => random.NextInt64(long.MaxValue),
    };

    // Checked with BigInteger so that the oracle shares no arithmetic with the code under test.
    private static bool IsValidSplit(long total, long[] weights, long[] parts)
    {
        BigInteger weightSum = weights.Aggregate(BigInteger.Zero, (sum, weight) => sum + weight);
        BigInteger partSum = parts.Aggregate(BigInteger.Zero, (sum, part) => sum + part);

        return partSum == total && weights.Zip(parts).All(pair => IsNearShare(total, pair.First, weightSum, pair.Second));
    }

    // A part is the floor or the ceiling of total * weight / sum; a zero weight therefore gets 0.
    private static bool IsNearShare(long total, long weight, BigInteger weightSum, long part)
    {
        BigInteger exact = (BigInteger)total * weight;
        return part >= 0 && BigInteger.Abs((part * weightSum) - exact) < weightSum;
    }
}
