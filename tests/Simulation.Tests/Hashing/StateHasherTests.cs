using System;
using System.Globalization;
using System.Linq;
using TheGrass.Simulation.Hashing;
using Xunit;

namespace TheGrass.Simulation.Tests.Hashing;

public class StateHasherTests
{
    // Golden vectors from the same independent xxHash64 as CanonicalWriterTests.
    private const ulong WaterHash = 0x89BE0B2DD5C2593DUL; // long 5
    private const ulong SoilHash = 0xB7CA480E9B960D0EUL; // int 7
    private const ulong TotalHash = 0xC6575FFE29D11B2BUL; // count 2, then (id, hash) in order
    private const ulong NoSystemsHash = 0x3AEFA6FD5CF2DEB4UL; // count 0

    [Fact]
    public void Compute_TwoSystems_MatchesGoldenHashes()
    {
        var result = new StateHasher([Soil(7), Water(5)]).Compute();

        Assert.Equal([new SystemHash("agua", WaterHash), new SystemHash("suelo", SoilHash)], result.Systems);
        Assert.Equal(TotalHash, result.Total);
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("tr-TR")]
    public void Compute_AnyRegistrationOrder_CombinesInOrdinalOrder(string cultureName)
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);
            // Ordinal order differs from linguistic order for these ids.
            IHashableState[] systems =
                [new FakeSystem("a", 1), new FakeSystem("I", 2), new FakeSystem("B", 3), new FakeSystem("i", 4)];

            var forward = new StateHasher(systems).Compute();
            var backward = new StateHasher(systems.Reverse()).Compute();

            Assert.Equal(["B", "I", "a", "i"], forward.Systems.Select(system => system.SystemId));
            Assert.Equal(forward.Systems, backward.Systems);
            Assert.Equal(forward.Total, backward.Total);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Compute_OneValueChanged_ChangesOnlyThatSystemAndTheTotal()
    {
        var water = Water(5);
        var hasher = new StateHasher([water, Soil(7)]);
        var before = hasher.Compute();

        water.Value = 6;
        var after = hasher.Compute();

        Assert.NotEqual(before.Systems[0].Hash, after.Systems[0].Hash);
        Assert.Equal(before.Systems[1], after.Systems[1]);
        Assert.NotEqual(before.Total, after.Total);
    }

    [Fact]
    public void Compute_SameStateWithAnotherId_ChangesTheTotal()
    {
        var one = new StateHasher([new FakeSystem("agua", 5)]).Compute();
        var other = new StateHasher([new FakeSystem("suelo", 5)]).Compute();

        Assert.Equal(one.Systems[0].Hash, other.Systems[0].Hash);
        Assert.NotEqual(one.Total, other.Total);
    }

    [Fact]
    public void Compute_RunTwice_GivesTheSameHashes()
    {
        var hasher = new StateHasher([Water(5), Soil(7)]);

        hasher.Compute();
        var second = hasher.Compute();

        Assert.Equal(TotalHash, second.Total);
    }

    [Fact]
    public void Compute_EarlierResult_IsNotChangedByALaterOne()
    {
        var water = Water(5);
        var hasher = new StateHasher([water]);
        var first = hasher.Compute();

        water.Value = 6;
        hasher.Compute();

        Assert.Equal(WaterHash, first.Systems[0].Hash);
    }

    [Fact]
    public void Compute_NoSystems_HashesAnEmptyCollection()
    {
        var result = new StateHasher([]).Compute();

        Assert.Empty(result.Systems);
        Assert.Equal(NoSystemsHash, result.Total);
    }

    [Fact]
    public void Constructor_RepeatedId_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => new StateHasher([Water(5), Soil(7), Water(6)]));
    }

    [Fact]
    public void Constructor_EmptyId_Throws()
    {
        Assert.Throws<ArgumentException>(() => new StateHasher([new FakeSystem(string.Empty, 1)]));
    }

    [Fact]
    public void Constructor_NullId_Throws()
    {
        Assert.ThrowsAny<ArgumentException>(() => new StateHasher([new FakeSystem(null!, 1)]));
    }

    private static FakeSystem Water(long value) => new("agua", value);

    private static FakeSystem Soil(int value) => new("suelo", value, narrow: true);

    private sealed class FakeSystem(string systemId, long value, bool narrow = false) : IHashableState
    {
        public string SystemId { get; } = systemId;

        public long Value { get; set; } = value;

        public void WriteState(ICanonicalWriter writer)
        {
            if (narrow)
            {
                writer.Write(checked((int)Value));
            }
            else
            {
                writer.Write(Value);
            }
        }
    }
}
