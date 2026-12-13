using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Numerics;
using Xunit;

namespace TheGrass.Simulation.Tests.Loop;

public class PartitionRunnerTests
{
    private const int ItemCount = 10_000;
    private const int PartitionSize = 64;

    // Only so that a broken runner fails the test instead of hanging it.
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private static readonly int PartitionCount = PartitionedSum.PartitionCount(ItemCount, PartitionSize);

    public static TheoryData<int> ThreadCounts => [1, 4, 24];

    // CA-B010-1
    [Theory]
    [MemberData(nameof(ThreadCounts))]
    public void Run_AnyThreadCount_RunsEveryPartitionExactlyOnce(int threadCount)
    {
        using var runner = new PartitionRunner(threadCount);
        var runs = new int[PartitionCount];

        runner.Run(PartitionCount, partition => Interlocked.Increment(ref runs[partition]));

        Assert.All(runs, count => Assert.Equal(1, count));
    }

    // CA-B010-1
    [Trait("Category", "Slow")]
    [Theory]
    [MemberData(nameof(ThreadCounts))]
    public void Run_AnyThreadCount_GivesTheSameSumAndCombinedBufferBitForBit(int threadCount)
    {
        var expected = SumAndCollect(threadCount: 1);

        // Repeated, because a wrong order only shows when the threads happen to overlap.
        for (var repetition = 0; repetition < 20; repetition++)
        {
            var actual = SumAndCollect(threadCount);

            Assert.Equal(BitConverter.DoubleToInt64Bits(expected.Sum), BitConverter.DoubleToInt64Bits(actual.Sum));
            Assert.Equal(expected.Combined, actual.Combined);
        }
    }

    // CA-B010-1: the threads are really used, so the comparisons above are not between serial runs.
    [Fact]
    public void Run_FourThreads_RunsFourPartitionsAtTheSameTime()
    {
        using var runner = new PartitionRunner(4);
        using var barrier = new Barrier(4);
        var met = 0;

        runner.Run(4, _ =>
        {
            if (barrier.SignalAndWait(Patience))
            {
                Interlocked.Increment(ref met);
            }
        });

        Assert.Equal(4, met);
    }

    // CA-B010-1: the same runner serves one section after another.
    [Theory]
    [MemberData(nameof(ThreadCounts))]
    public void Run_ManySectionsOnOneRunner_RunsEveryPartitionOfEach(int threadCount)
    {
        using var runner = new PartitionRunner(threadCount);

        for (var section = 0; section < 200; section++)
        {
            var runs = new int[section % 7];
            runner.Run(runs.Length, partition => Interlocked.Increment(ref runs[partition]));
            Assert.All(runs, count => Assert.Equal(1, count));
        }
    }

    // CA-B010-2
    [Theory]
    [MemberData(nameof(ThreadCounts))]
    public void Combine_CommandsGatheredPerPartition_AreNumberedInPartitionOrder(int threadCount)
    {
        var applied = EmitFromPartitions(threadCount);

        var expectedValues = Enumerable.Range(0, 32).SelectMany(partition => new[] { partition * 10, (partition * 10) + 1 });
        Assert.Equal(expectedValues, applied.Select(command => command.Value));
        Assert.Equal(Enumerable.Range(1, 64).Select(sequence => (long)sequence), applied.Select(command => command.Sequence));
    }

    // CA-B010-3
    [Theory]
    [InlineData(9, 3)]
    [InlineData(3, 9)]
    public void LowestKeyPerTarget_TwoPartitionsClaimOneTarget_TheLowerKeyWins(int firstKey, int secondKey)
    {
        var claims = new PartitionBuffers<Claim>(2);
        claims.Add(1, new Claim("well", secondKey));
        claims.Add(0, new Claim("well", firstKey));

        var winners = claims.LowestKeyPerTarget(claim => claim.Target, claim => claim.Key);

        Assert.Equal([new Claim("well", 3)], winners);
    }

    // CA-B010-3
    [Fact]
    public void LowestKeyPerTarget_SeveralTargets_GivesOneWinnerEachInKeyOrder()
    {
        var claims = new PartitionBuffers<Claim>(3);
        claims.Add(0, new Claim("well", 8));
        claims.Add(0, new Claim("tree", 5));
        claims.Add(1, new Claim("well", 2));
        claims.Add(2, new Claim("tree", 7));
        claims.Add(2, new Claim("rock", 1));

        var winners = claims.LowestKeyPerTarget(claim => claim.Target, claim => claim.Key);

        Assert.Equal([new Claim("rock", 1), new Claim("well", 2), new Claim("tree", 5)], winners);
    }

    // CA-B010-3
    [Fact]
    public void LowestKeyPerTarget_EqualKeys_TheEarlierPartitionWins()
    {
        var claims = new PartitionBuffers<(string Target, int Key, int Partition)>(2);
        claims.Add(1, ("well", 4, 1));
        claims.Add(0, ("well", 4, 0));

        var winners = claims.LowestKeyPerTarget(claim => claim.Target, claim => claim.Key);

        Assert.Equal([("well", 4, 0)], winners);
    }

    [Theory]
    [MemberData(nameof(ThreadCounts))]
    public void Run_NoPartitions_RunsNothing(int threadCount)
    {
        using var runner = new PartitionRunner(threadCount);
        var runs = 0;

        runner.Run(0, _ => Interlocked.Increment(ref runs));

        Assert.Equal(0, runs);
        Assert.Empty(new PartitionBuffers<int>(0).Combine());
    }

    [Fact]
    public void Run_NegativePartitionCount_Throws()
    {
        using var runner = new PartitionRunner(1);

        Assert.Throws<ArgumentOutOfRangeException>(() => runner.Run(-1, _ => { }));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PartitionBuffers<int>(-1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_FewerThanOneThread_Throws(int threadCount) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new PartitionRunner(threadCount));

    [Theory]
    [MemberData(nameof(ThreadCounts))]
    public void Run_SeveralPartitionsThrow_ThrowsThatOfTheLowestAfterRunningThemAll(int threadCount)
    {
        using var runner = new PartitionRunner(threadCount);
        var runs = 0;

        var thrown = Assert.Throws<InvalidOperationException>(() => runner.Run(16, partition =>
        {
            Interlocked.Increment(ref runs);
            if (partition == 3)
            {
                throw new InvalidOperationException("three");
            }

            if (partition == 7)
            {
                throw new FormatException("seven");
            }
        }));

        Assert.Equal("three", thrown.Message);
        Assert.Equal(16, runs);
    }

    [Fact]
    public void Run_AHigherPartitionThrowsFirst_StillThrowsThatOfTheLowest()
    {
        using var runner = new PartitionRunner(2);
        using var higherHasThrown = new ManualResetEventSlim();

        var thrown = Assert.Throws<InvalidOperationException>(() => runner.Run(2, partition =>
        {
            if (partition == 1)
            {
                higherHasThrown.Set();
                throw new FormatException("one");
            }

            higherHasThrown.Wait(Patience);
            throw new InvalidOperationException("zero");
        }));

        Assert.Equal("zero", thrown.Message);
    }

    [Theory]
    [MemberData(nameof(ThreadCounts))]
    public void Run_AfterAFailedSection_RunsTheNextOne(int threadCount)
    {
        using var runner = new PartitionRunner(threadCount);
        Assert.Throws<FormatException>(() => runner.Run(8, _ => throw new FormatException()));
        var runs = 0;

        runner.Run(8, _ => Interlocked.Increment(ref runs));

        Assert.Equal(8, runs);
    }

    [Theory]
    [MemberData(nameof(ThreadCounts))]
    public void Run_FromInsideAPartition_Throws(int threadCount)
    {
        using var runner = new PartitionRunner(threadCount);

        Assert.Throws<InvalidOperationException>(() => runner.Run(2, _ => runner.Run(1, _ => { })));
    }

    [Fact]
    public void Run_AfterDispose_Throws()
    {
        var runner = new PartitionRunner(4);
        runner.Dispose();
        runner.Dispose();

        Assert.Throws<ObjectDisposedException>(() => runner.Run(1, _ => { }));
    }

    private static (double Sum, IReadOnlyList<int> Combined) SumAndCollect(int threadCount)
    {
        using var runner = new PartitionRunner(threadCount);

        // Magnitudes far apart, so that adding in another order changes the last bits.
        var values = Enumerable.Range(0, ItemCount).Select(item => (item % 7 == 0 ? 1e12 : 1e-3) / (item + 1)).ToArray();
        var partials = new double[PartitionCount];
        var buffers = new PartitionBuffers<int>(PartitionCount);

        runner.Run(PartitionCount, partition =>
        {
            partials[partition] = PartitionedSum.Partial(values, PartitionSize, partition);
            var start = partition * PartitionSize;
            for (var item = start; item < Math.Min(start + PartitionSize, ItemCount); item += 3)
            {
                buffers.Add(partition, item);
            }
        });

        return (PartitionedSum.Combine(partials), buffers.Combine());
    }

    private static List<(int Value, long Sequence)> EmitFromPartitions(int threadCount)
    {
        var types = new CommandTypeRegistry();
        types.Register<Mark, FakeOwner>(
            new CommandDeclaration("partitions.mark", 1, ApplyStage.General, [CommandOrigin.System]),
            (in Mark _) => null);
        types.Close();
        var queue = new CommandQueue(types, new EmitterTable(["partitions"], []));
        var owner = new MarkOwner();
        queue.RegisterHandler(owner);
        var sink = queue.SinkForSystem("partitions");
        using var runner = new PartitionRunner(threadCount);
        var marks = new PartitionBuffers<Mark>(32);

        runner.Run(32, partition =>
        {
            marks.Add(partition, new Mark(partition * 10));
            marks.Add(partition, new Mark((partition * 10) + 1));
        });
        foreach (var mark in marks.Combine())
        {
            sink.Emit(mark);
        }

        queue.ApplyPending(1);
        return owner.Applied;
    }

    private sealed record Claim(string Target, int Key);

    private sealed class FakeOwner;

    private readonly record struct Mark(int Value) : ICommand<FakeOwner>;

    private sealed class MarkOwner : ICommandHandler<Mark>
    {
        public List<(int Value, long Sequence)> Applied { get; } = [];

        public CommandResult Validate(in Mark command, in CommandContext context) => new(true, ReasonCode.None);

        public long Apply(in Mark command, in CommandContext context)
        {
            Applied.Add((command.Value, context.Key.Sequence));
            return 0;
        }
    }
}
