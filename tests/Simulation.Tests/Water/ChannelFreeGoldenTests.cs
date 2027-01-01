using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// A map without channels keeps, bit for bit, the state of the twin before channels carried water (obras
/// hidráulicas 009; ADR-0020 D3): the hash was taken with that code.
/// </summary>
public sealed class ChannelFreeGoldenTests
{
    private const ulong ExpectedHash = 12957556467483137769UL;
    private const int Side = 32;
    private const int Steps = 1_000;
    private const int Substeps = 8;

    [Fact]
    public void WithoutChannels_TheStateAfter1000StepsIsThatOfTheTwinBeforeThem()
    {
        var shape = new GridShape(Side, Side, 16);
        using var canal = new ChannelTestSolver(
            shape,
            (x, z) => 10 + ((Side - x) * 0.01) + (z is >= 12 and < 20 ? 0 : 0.5 + (((x * 7) + (z * 5)) % 4 * 0.05)),
            (x, z) => x < 6 ? 0.8 : 0,
            WaterTestValley.Parameters with { StepSeconds = 4 });
        var river = new WaterStepInput
        {
            RiverInflows = [new WaterDeposit(shape.IndexOf(new GridCell(0, 15)), 2_000)],
            Outlets = [shape.IndexOf(new GridCell(Side - 1, 15))],
        };

        for (var step = 0; step < Steps; step++)
        {
            canal.Step(Substeps, river);
        }

        Assert.Equal(ExpectedHash, Hash(canal.State));
    }

    // FNV-1a over the water, the bits of every flow and every remainder.
    private static ulong Hash(WaterState state)
    {
        var water = new int[state.Shape.CellCount];
        var flows = new uint[state.Shape.FaceCount];
        var remainders = new int[state.Shape.FaceCount];
        state.CopyTo(water, flows, remainders);

        return water.Select(value => (uint)value)
            .Concat(flows)
            .Concat(remainders.Select(value => (uint)value))
            .Aggregate(14695981039346656037UL, (hash, value) => (hash ^ value) * 1099511628211UL);
    }
}
