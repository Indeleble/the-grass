using System;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// What the shortest length of a face costs the water (obras hidráulicas 048; ADR-0020, note of 2026-12-29): a pond
/// drains through a ditch with a face of 10 cm and another of 1 cm, both raised to the minimum. It is held against a
/// ditch as long, shared evenly among its faces, which takes about the same substeps: a regression check, not the
/// error of raising the faces. The same faces with their real length are no reference at the θ of the game, because
/// the diffusion of θ is applied once per substep and they ask for so many that it brakes the water; the error
/// against them with θ = 1 is in the story.
/// </summary>
public sealed class ChannelShortFaceTests(ITestOutputHelper output)
{
    private const int MinLengthCm = 100;
    private const int PondColumns = 8;
    private const int Row = 16;
    private const int WidthCm = 50;
    private const int FallPerCell = 20;
    private const double Ground = 10;
    private const double PondBed = 9.6;
    private const double PondDepth = 0.15;
    // The 5 % of the story and what its raised faces already took with 4 times the substeps (-5.3 % with 10 of them): the
    // quarter of the donor hid it with fewer (054).
    private const double MostDifference = 0.055;
    private const int SettlingSteps = 10;
    private const int MeasuredSteps = 10;

    private static readonly GridShape Shape = new(48, 32, 16);

    [Theory]
    [Trait("Category", "Slow")]
    [InlineData(30)]
    [InlineData(10)]
    public void ADitchWithShortFaces_KeepsTheCourantNumberAndTheMass(int faceCount)
    {
        var real = Enumerable.Range(0, faceCount).Select(face => RealLengthCm(face, faceCount)).ToArray();
        var raised = Drain(real, MinLengthCm);
        var even = Drain([.. real.Select(_ => (int)Math.Round(real.Average()))], minLengthCm: 0);
        var difference = (raised.Outflow - even.Outflow) / (double)even.Outflow;
        output.WriteLine(
            $"{faceCount} faces: outflow {raised.Outflow} against {even.Outflow} ({difference:P2}), "
            + $"Courant {raised.WorstCourant:F3}, most substeps {raised.MostSubsteps}");

        Assert.InRange(raised.WorstCourant, 0.5, 1.0);
        Assert.Equal(0, raised.MassError);
        Assert.InRange(difference, -MostDifference, MostDifference);
    }

    // 0.5 m wide, between a face of 1.41 m and the one of 1 cm, between those of 10 cm and 1 cm, and by the one
    // of 1 cm alone: the worst case, as a single face is not halved between two.
    [Theory]
    [InlineData(141, 3_550, 6_025)]
    [InlineData(10, 275, 5_000)]
    [InlineData(null, 50, 5_000)]
    public void TheDitchOfACellByAFaceOfOneCentimetre_GrowsToTheMinimum(int? otherCm, int realCm2, int clippedCm2)
    {
        Assert.Equal(realCm2, AreaBetween(otherCm, 1, minLengthCm: 0));
        Assert.Equal(clippedCm2, AreaBetween(otherCm, 1, MinLengthCm));
    }

    private static long AreaBetween(int? westCm, int eastCm, int minLengthCm)
    {
        using var canal = new ChannelTestSolver(new GridShape(8, 8, 4), (_, _) => Ground);
        var east = Quantised(canal, canal.East(2, 1), PondBed, eastCm, minLengthCm);
        canal.Step(1, ChannelTestSolver.Edits(westCm is { } west
            ? [Quantised(canal, canal.East(1, 1), PondBed, west, minLengthCm), east]
            : [east]));
        Assert.True(canal.Solver.Ditches.TryGet(canal.Shape.IndexOf(new GridCell(2, 1)), out var ditch));

        return ditch.AreaCm2;
    }

    private static Drained Drain(int[] realCm, int minLengthCm)
    {
        var faceCount = realCm.Length;
        using var canal = new ChannelTestSolver(
            Shape, (x, _) => x < PondColumns ? PondBed : Ground, (x, _) => x < PondColumns ? PondDepth : 0);
        var faces = Enumerable.Range(PondColumns - 1, faceCount).Select(x => canal.East(x, Row)).ToArray();
        var edits = faces.Select((face, k) => Quantised(
            canal, face, PondBed - (FallPerCell * k / (double)ChannelTestSolver.ElevationPerMetre),
            realCm[k], minLengthCm)).ToArray();
        var lengths = edits.Select(edit => (int)edit.Channel!.Value.LengthCm).ToArray();
        var outlet = new WaterStepInput
        {
            Outlets = [Shape.IndexOf(new GridCell(PondColumns - 1 + faceCount, Row))],
        };
        var summary = canal.Step(200, ChannelTestSolver.Edits(edits));
        var gone = summary.OutflowUnits;
        var measured = 0L;
        var worst = 0.0;
        var most = 0;
        for (var step = 0; step < SettlingSteps + MeasuredSteps; step++)
        {
            var substeps = WaterSubstepPlanner.Plan(summary, canal.Parameters, lengths.Min());
            most = Math.Max(most, substeps);
            canal.Solver.BeginStep(1_000 + step, outlet, substeps);
            for (var i = 0; i < substeps; i++)
            {
                worst = Math.Max(worst, WorstCourant(canal, faces, lengths, substeps));
                canal.Solver.Advance(1);
            }

            summary = canal.Solver.WaitSummary(1_000 + step);
            gone += summary.OutflowUnits;
            measured += step >= SettlingSteps ? summary.OutflowUnits : 0;
        }

        return new Drained(measured, worst, most, canal.InitialTotal - gone - canal.Total);
    }

    // The two short ones in the middle, side by side.
    private static int RealLengthCm(int face, int faceCount) =>
        face == faceCount / 2 ? 10 : face == (faceCount / 2) + 1 ? 1 : 141;

    private static ChannelEdit Quantised(
        ChannelTestSolver canal, FaceIndex face, double bedMetres, int lengthCm, int minLengthCm)
    {
        var channel = canal.Channel(face, bedMetres, WidthCm).Channel!.Value;
        var row = new FaceChannelRow(
            face, channel.WidthCm, channel.BedUnits, (ushort)(lengthCm * 10), channel.OpeningPermille, false);

        return new ChannelEdit(face, ChannelQuantisation.Of(row, minLengthCm));
    }

    // (|u| + √(g h)) · dt / L, on the water over the floor of the face.
    private static double WorstCourant(ChannelTestSolver canal, FaceIndex[] faces, int[] lengths, int substeps)
    {
        var worst = 0.0;
        for (var k = 0; k < faces.Length; k++)
        {
            Assert.True(canal.Solver.TryGetChannel(faces[k], out var channel));
            var cell = faces[k].Value / 2;
            var floor = (long)(canal.FaceGround(faces[k]) - channel.BedUnits)
                * WaterKernelCoefficients.UnitsPerElevationUnit;
            var depth = (Math.Max(Surface(canal, cell), Surface(canal, cell + 1)) - floor)
                * WaterKernelCoefficients.UnitDepthMetres;
            if (depth > 0.001)
            {
                var speed = Math.Abs(canal.Solver.Current.ChannelFlowAt(faces[k])) / depth;
                worst = Math.Max(worst, (speed + Math.Sqrt(9.81 * depth)) * 60 / substeps / (lengths[k] / 100.0));
            }
        }

        return worst;
    }

    private static long Surface(ChannelTestSolver canal, int cell)
    {
        var metres = cell % Shape.WidthCells < PondColumns ? PondBed : Ground;
        var bed = (long)Math.Round(metres * ChannelTestSolver.ElevationPerMetre)
            * WaterKernelCoefficients.UnitsPerElevationUnit;
        var water = canal.Solver.Current.WaterAt(new CellIndex(cell));

        return canal.Solver.Ditches.TryGet(new CellIndex(cell), out var ditch)
            ? DitchLevel.Surface(bed, water, ditch)
            : bed + water;
    }

    private sealed record Drained(long Outflow, double WorstCourant, int MostSubsteps, long MassError);
}
