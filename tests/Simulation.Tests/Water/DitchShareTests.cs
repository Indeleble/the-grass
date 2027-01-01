using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// What the faces of a cell with a ditch may take from it in a substep (obras hidráulicas 054; ADR-0020 D1), from
/// old flows far above what it holds.
/// </summary>
public sealed class DitchShareTests
{
    private const double Fast = 3;
    private const double Land = 10;
    private const double Floor = 9.7;
    private const int Side = 8;
    private static readonly GridShape Shape = new(Side, Side, 4);

    // 2,000 units in a ditch that holds 3,000: 20 cm, 10 cm under the ground. The cells to the north and the south
    // have 5 cm over it, so their faces are no film, and all the old flows leave the cell of the ditch.
    [Fact]
    public void WaterUnderTheGround_LeavesOnlyAlongTheDitch()
    {
        const int inTheDitch = 2_000;
        const int overTheLand = 2_000;
        using var map = new ChannelTestSolver(Shape, (_, _) => Land);
        var (west, east) = (map.East(2, 3), map.East(3, 3));
        var state = new WaterState(Shape);
        state.SetWater(Shape.IndexOf(new(3, 3)), inTheDitch);
        state.SetWater(Shape.IndexOf(new(3, 2)), overTheLand);
        state.SetWater(Shape.IndexOf(new(3, 4)), overTheLand);
        state.SetFlow(map.South(3, 2), -Fast);
        state.SetFlow(map.South(3, 3), Fast);
        SetChannelFlow(state, west, -Fast);
        SetChannelFlow(state, east, Fast);
        map.Solver.Load(state);

        // Only the first substep, of 0.2 s.
        map.Solver.BeginStep(1, ChannelTestSolver.Edits([map.Channel(west, Floor), map.Channel(east, Floor)]), 300);
        map.Solver.Advance(1);

        int WaterOf(int x, int z) => map.Solver.Current.WaterAt(Shape.IndexOf(new(x, z)));
        Assert.Equal(0, map.Solver.Current.FlowAt(map.South(3, 2)));
        Assert.Equal(0, map.Solver.Current.FlowAt(map.South(3, 3)));
        Assert.Equal((inTheDitch / 2, inTheDitch / 2), (WaterOf(2, 3), WaterOf(4, 3)));
    }

    // The same cell between two shut gates: no face carries its water, so not a unit of it leaves.
    [Fact]
    public void WaterUnderTheGround_StaysBetweenShutGates()
    {
        const int inTheDitch = 2_000;
        const int overTheLand = 2_000;
        using var map = new ChannelTestSolver(Shape, (_, _) => Land);
        var state = new WaterState(Shape);
        state.SetWater(Shape.IndexOf(new(3, 3)), inTheDitch);
        state.SetWater(Shape.IndexOf(new(3, 2)), overTheLand);
        state.SetWater(Shape.IndexOf(new(3, 4)), overTheLand);
        state.SetFlow(map.South(3, 2), -Fast);
        state.SetFlow(map.South(3, 3), Fast);
        map.Solver.Load(state);

        // Only the first substep, of 0.2 s.
        map.Solver.BeginStep(
            1,
            ChannelTestSolver.Edits(
                [Shut(map.Channel(map.East(2, 3), Floor)), Shut(map.Channel(map.East(3, 3), Floor))]),
            300);
        map.Solver.Advance(1);

        Assert.Equal(inTheDitch, map.Solver.Current.WaterAt(Shape.IndexOf(new(3, 3))));
    }

    // Any net of ditches, with junctions, ends, shut gates and water over and under the ground.
    [Fact]
    public void NoCellGivesMoreThanItHas()
    {
        for (var seed = 1; seed <= 300; seed++)
        {
            var random = new Random(seed);
            using var map = new ChannelTestSolver(
                Shape, (x, z) => Land - (0.05 * ((x * 3) + z) * (seed % 3)), parameters: Wide);
            var (state, edits) = AnyDitches(map, random);
            var total = Total(state);
            map.Solver.Load(state);
            var substeps = random.Next(3, 9);

            map.Solver.BeginStep(1, ChannelTestSolver.Edits(edits), substeps);
            for (var substep = 1; substep <= substeps; substep++)
            {
                map.Solver.Advance(1);

                var lowest = Enumerable.Range(0, Shape.CellCount)
                    .Min(cell => map.Solver.Current.WaterAt(new CellIndex(cell)));
                Assert.True(lowest >= 0, $"Seed {seed}, substep {substep}: a cell with {lowest} units.");
                Assert.Equal(total, Total(map.Solver.Current));
            }
        }
    }

    private static WaterSolverParameters Wide => WaterTestValley.Parameters with { StepSeconds = 6 };

    private static (WaterState State, List<ChannelEdit> Edits) AnyDitches(ChannelTestSolver map, Random random)
    {
        var state = new WaterState(Shape);
        for (var cell = 0; cell < Shape.CellCount; cell++)
        {
            state.SetWater(new CellIndex(cell), random.Next(3) == 0 ? 0 : random.Next(1, 6_000));
        }

        var edits = new List<ChannelEdit>();
        for (var index = 0; index < Shape.FaceCount; index++)
        {
            var face = new FaceIndex(index);
            var isBorder = index % 2 == 0 ? (index / 2 % Side) + 1 == Side : (index / 2 / Side) + 1 == Side;
            if (isBorder)
            {
                continue;
            }

            state.SetFlow(face, (random.NextDouble() - 0.5) * 2 * Fast);
            if (random.Next(3) != 0)
            {
                continue;
            }

            SetChannelFlow(state, face, (random.NextDouble() - 0.5) * 2 * Fast);
            var bed = (map.FaceGround(face) / (double)ChannelTestSolver.ElevationPerMetre) - 0.3;
            var edit = map.Channel(face, bed, widthCm: random.Next(20, 101));
            edits.Add(random.Next(8) == 0 ? Shut(edit) : edit);
        }

        return (state, edits);
    }

    private static ChannelEdit Shut(ChannelEdit edit) =>
        edit with { Channel = edit.Channel!.Value with { OpeningPermille = 0 } };

    private static void SetChannelFlow(WaterState state, FaceIndex face, double flow)
    {
        state.AddChannel(face);
        state.SetChannelFlow(face, flow);
    }

    private static long Total(WaterState state) =>
        Enumerable.Range(0, Shape.CellCount).Sum(cell => (long)state.WaterAt(new CellIndex(cell)));
}
