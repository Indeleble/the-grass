using System;
using System.Linq;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>The channel flows of a state cross to the GPU and back in buffers (obras hidráulicas 011).</summary>
public sealed class WaterStateChannelBufferTests
{
    private static readonly GridShape Shape = new(8, 8, 4);

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(50)]
    public void RoundTrip_KeepsFacesFlowsAndRemainders(int count)
    {
        var (faces, bits, remainders) = Sample(count);
        var state = new WaterState(Shape);
        state.LoadChannelsFrom(faces, bits, remainders);

        var copies = (Faces: new int[count], Bits: new uint[count], Remainders: new int[count]);
        state.CopyChannelsTo(copies.Faces, copies.Bits, copies.Remainders);

        Assert.Equal(count, state.ChannelCount);
        Assert.Equal(faces, copies.Faces);
        Assert.Equal(bits, copies.Bits);
        Assert.Equal(remainders, copies.Remainders);
    }

    public static TheoryData<int, uint, int> Rejected => new()
    {
        { 9, 0x7F80_0000, 0 },
        { 9, 0x7FC0_0000, 0 },
        { 9, 0, 1 << 30 },
        { 9, 0, -(1 << 30) },
        { 3, 0, 0 },
        { 2, 0, 0 },
        { 128, 0, 0 },
    };

    // The second face is the bad one: not finite, a whole unit, repeated, out of order or beyond the map.
    [Theory]
    [MemberData(nameof(Rejected))]
    public void ARejectedBuffer_ChangesNothing(int face, uint bits, int remainder)
    {
        var state = new WaterState(Shape);
        state.LoadChannelsFrom([1], [0x3F80_0000], [7]);

        Assert.ThrowsAny<ArgumentException>(
            () => state.LoadChannelsFrom([3, face], [0, bits], [0, remainder]));

        var kept = (Faces: new int[1], Bits: new uint[1], Remainders: new int[1]);
        state.CopyChannelsTo(kept.Faces, kept.Bits, kept.Remainders);
        Assert.Equal((1, 0x3F80_0000u, 7), (kept.Faces[0], kept.Bits[0], kept.Remainders[0]));
    }

    [Fact]
    public void BuffersOfAnotherLength_AreRejected()
    {
        var state = new WaterState(Shape);
        state.LoadChannelsFrom([1], [0], [0]);

        Assert.Throws<ArgumentException>(() => state.CopyChannelsTo([], [], []));
        Assert.Throws<ArgumentException>(() => state.LoadChannelsFrom([1, 2], [0], [0]));
    }

    // A still channel has one form in the hash and the save.
    [Fact]
    public void MinusZero_IsKeptAsZero()
    {
        var state = new WaterState(Shape);
        state.LoadChannelsFrom([1], [0x8000_0000], [0]);

        var bits = new uint[1];
        state.CopyChannelsTo(new int[1], bits, new int[1]);

        Assert.Equal(0u, bits[0]);
    }

    private static (int[] Faces, uint[] Bits, int[] Remainders) Sample(int count) => (
        [.. Enumerable.Range(0, count).Select(i => (i * 2) + 1)],
        [.. Enumerable.Range(0, count).Select(i => BitConverter.SingleToUInt32Bits((i - 20) * 0.01f))],
        [.. Enumerable.Range(0, count).Select(i => (i - 25) * 1_000)]);
}
