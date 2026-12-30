using System;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// The ditch of the review of obras hidráulicas 010 (its «Límite conocido»): 60 faces of 1.41 m, 1 m wide and 1.2 m
/// deep, with 1 m of water and no other water on the map, over steps of 60 s with the substeps of the planner.
/// </summary>
[Trait("Category", "Slow")]
public sealed class ChannelNarrowShutTests(ITestOutputHelper output)
{
    private const int FaceCm = 141;
    private const int Faces = 60;
    private const int Row = 8;
    private const int Steps = 120;

    [Theory]
    [InlineData(0)]
    [InlineData(20)]
    public void AShutDitch_KeepsTheCourantNumberUnderOne_AndItsWaterIn(int fallPerCell)
    {
        var (worst, spilt, imbalance) = Run(fallPerCell, gushUnits: 0);

        output.WriteLine($"shut, fall {fallPerCell / 10.0} mm a face: Courant {worst:0.00}, outside {spilt / 10.0} L");
        Assert.InRange(worst, 0, 1.0);
        Assert.Equal(0, spilt);
        Assert.Equal(0, imbalance);
    }

    // Noted only: 0.06 m3/s that enter the head cell in one gush a step, with a free outlet at the end. No planner
    // with a lagged summary sees it.
    [Theory]
    [InlineData(0)]
    [InlineData(20)]
    public void ABigGushAtTheHead_IsNoted(int fallPerCell)
    {
        var (worst, spilt, imbalance) = Run(fallPerCell, gushUnits: 36_000);

        output.WriteLine($"gush, fall {fallPerCell / 10.0} mm a face: Courant {worst:0.00}, outside {spilt / 10.0} L");
        Assert.Equal(0, imbalance);
    }

    private static (double Courant, long Spilt, long Imbalance) Run(int fallPerCell, int gushUnits)
    {
        var shape = new GridShape(64, 16, 16);
        long BedUnits(int x) => (10 * ChannelTestSolver.ElevationPerMetre) - (fallPerCell * x);
        using var canal = new ChannelTestSolver(
            shape,
            (x, _) => BedUnits(x) / (double)ChannelTestSolver.ElevationPerMetre,
            (x, z) => z == Row && x is >= 1 and <= Faces + 1 ? 1.41 / 4 : 0);
        var faces = Enumerable.Range(1, Faces).Select(x => canal.East(x, Row)).ToArray();
        var summary = canal.Step(200, ChannelTestSolver.Edits(faces.Select(face => canal.Channel(
            face, (canal.FaceGround(face) / (double)ChannelTestSolver.ElevationPerMetre) - 1.2, 100, FaceCm))));
        var input = gushUnits == 0
            ? new WaterStepInput()
            : new WaterStepInput
            {
                RiverInflows = [new WaterDeposit(shape.IndexOf(new GridCell(1, Row)), gushUnits)],
                Outlets = [shape.IndexOf(new GridCell(Faces + 1, Row))],
            };

        // The surface of a cell of the row over the floor of the face that starts in it, in metres.
        double Depth(FaceIndex face)
        {
            long Surface(int cell)
            {
                var bed = BedUnits(cell % shape.WidthCells) * WaterKernelCoefficients.UnitsPerElevationUnit;
                var water = canal.Solver.Current.WaterAt(new CellIndex(cell));

                return canal.Solver.Ditches.TryGet(new CellIndex(cell), out var ditch)
                    ? DitchLevel.Surface(bed, water, ditch)
                    : bed + water;
            }

            Assert.True(canal.Solver.TryGetChannel(face, out var channel));
            var cell = face.Value / 2;
            var floor = (long)(canal.FaceGround(face) - channel.BedUnits)
                * WaterKernelCoefficients.UnitsPerElevationUnit;

            return (Math.Max(Surface(cell), Surface(cell + 1)) - floor) * WaterKernelCoefficients.UnitDepthMetres;
        }

        var (worst, spilt, inflow, outflow) = (0.0, 0L, 0L, 0L);
        for (var step = 0; step < Steps; step++)
        {
            var substeps = WaterSubstepPlanner.Plan(summary, canal.Parameters, FaceCm);
            canal.Solver.BeginStep(1_000 + step, input, substeps);
            for (var i = 0; i < substeps; i++)
            {
                var depths = faces.Select(Depth).ToArray();
                canal.Solver.Advance(1);
                worst = Math.Max(worst, faces.Select((face, k) => depths[k] <= 0.0001 ? 0 :
                    ((Math.Abs(canal.Solver.Current.ChannelFlowAt(face)) / depths[k]) + Math.Sqrt(9.81 * depths[k]))
                    * 60 / substeps / (FaceCm / 100.0)).Max());
            }

            summary = canal.Solver.WaitSummary(1_000 + step);
            inflow += gushUnits;
            outflow += summary.OutflowUnits;
            spilt = Math.Max(spilt, Enumerable.Range(0, shape.CellCount)
                .Select(cell => new CellIndex(cell))
                .Where(cell => !canal.Solver.Ditches.TryGet(cell, out _))
                .Sum(cell => (long)canal.Solver.Current.WaterAt(cell)));
        }

        return (worst, spilt, canal.InitialTotal + inflow - outflow - canal.Total);
    }
}
