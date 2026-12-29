#if DEBUG
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.View;

/// <summary>
/// The made-up shapes of the trial scene of the carved trench (suavizado 006): straight, bent, curved and crossing
/// trenches, two crossings of trenches with different bottoms, one deeper than the margin of the field and some blocks
/// left filled. No simulation is behind them, and their sizes are those of the trial, not of the game. It needs a map of
/// at least 256 cells a side. Debug builds only, as the scene.
/// </summary>
public static class DugTrialShapes
{
    // No shape has its bottom there.
    private const int UndugUnits = int.MaxValue;
    private const int Bottom = 0;
    // A metre further down.
    private const int DeeperBottom = -10_000;

    /// <summary>The field with those shapes taken, over a relief dug by them in their order.</summary>
    public static DugField Field(DugFieldSettings settings, TerrainHeightLayout layout)
    {
        var shape = new GridShape(layout.WidthCells, layout.HeightCells, layout.ChunkSideCells);
        var ground = new int[shape.WidthCells * shape.HeightCells];
        Array.Fill(ground, UndugUnits);
        var excavations = Excavations(shape, ground);
        var field = new DugField(settings, layout, ReliefOf(ground, layout, shape.ChunkCount));
        field.Take(excavations);
        return field;
    }

    /// <summary>
    /// The made-up irrigation ditches of the trial (story obras-hidraulicas 017e), of 0.5 and 1 m: straight at 0, 20 and
    /// 45 degrees, arcs of 2, 5 and 20 m of radius, a T, a Y and a cross, two into the trench of 2 m that runs from
    /// (40, 100) to (80, 120), and some over a slope and over broken ground.
    /// </summary>
    /// <param name="heightOfCell">The height of the ground at the centre of a cell (column, row), which the beds follow.</param>
    public static IReadOnlyList<PublishedDitch> Ditches(Func<int, int, int> heightOfCell)
    {
        (int Width, Mm2[] Trace)[] drawn =
        [
            (500, Line(280_000, 30_000, 310_000, 30_000)),
            (1_000, Line(280_000, 34_000, 310_000, 34_000)),
            (500, Line(280_000, 40_000, 308_200, 50_260)),
            (1_000, Line(280_000, 44_000, 308_200, 54_260)),
            (500, Line(280_000, 58_000, 300_000, 78_000)),
            (1_000, Line(284_000, 58_000, 304_000, 78_000)),
            (500, Arc(320_000, 30_000, 2_000, 180, 180)),
            (1_000, Arc(327_000, 30_000, 2_000, 180, 180)),
            (500, Arc(339_000, 32_000, 5_000, 180, 180)),
            (1_000, Arc(353_000, 32_000, 5_000, 180, 180)),
            (500, Arc(318_000, 70_000, 20_000, 270, 90)),
            (1_000, Arc(312_000, 76_000, 20_000, 270, 90)),
            // A T: the branch ends on the trace of the other one.
            (1_000, Line(350_000, 60_000, 370_000, 60_000)),
            (500, Line(360_000, 60_000, 360_000, 70_000)),
            // A Y: three ends at one point.
            (500, Line(352_000, 80_000, 360_000, 88_000)),
            (1_000, Line(368_000, 80_000, 360_000, 88_000)),
            (1_000, Line(360_000, 88_000, 360_000, 100_000)),
            (1_000, Line(376_000, 70_000, 396_000, 70_000)),
            (500, Line(386_000, 60_000, 386_000, 80_000)),
            // Into the trench of 2 m, ending on its axis.
            (500, Line(50_000, 90_000, 50_000, 105_550)),
            (1_000, Line(62_000, 90_000, 62_000, 111_550)),
            // Along the hillside and up it.
            (500, Line(270_000, 142_000, 330_000, 142_000)),
            (1_000, Line(270_000, 137_000, 330_000, 137_000)),
            (1_000, Line(350_000, 122_000, 360_000, 160_000)),
            (500, Line(366_000, 122_000, 376_000, 160_000)),
            // Over the broken ground of the scene.
            (1_000, Line(275_000, 175_000, 325_000, 188_000)),
            (500, Line(275_000, 190_000, 325_000, 176_000)),
        ];

        return [.. drawn.Select((ditch, at) => Ditch(at + 1, ditch.Width, ditch.Trace, heightOfCell))];
    }

    /// <summary>Ditches side by side every 4 m, to fill the screen for the GPU meter.</summary>
    /// <param name="heightOfCell">As in <see cref="Ditches"/>.</param>
    public static IReadOnlyList<PublishedDitch> DenseDitches(Func<int, int, int> heightOfCell) =>
    [
        .. Enumerable.Range(0, 25).Select(row => Ditch(
            1_000 + row, row % 2 == 0 ? 500 : 1_000,
            Line(400_000, 20_000 + (row * 4_000), 500_000, 20_000 + (row * 4_000)), heightOfCell)),
    ];

    /// <summary>The ground of the trial as it is drawn: between the heights at the centres of its cells of 2 m.</summary>
    public static int GroundAt(Func<int, int, int> heightOfCell, int xMm, int zMm)
    {
        ArgumentNullException.ThrowIfNull(heightOfCell);
        var (x, z) = ((xMm / 2_000f) - 0.5f, (zMm / 2_000f) - 0.5f);
        var (column, row) = ((int)x, (int)z);
        var north = float.Lerp(heightOfCell(column, row), heightOfCell(column + 1, row), x - column);
        var south = float.Lerp(heightOfCell(column, row + 1), heightOfCell(column + 1, row + 1), x - column);
        return (int)float.Lerp(north, south, z - row);
    }

    private static Mm2[] Line(int fromX, int fromZ, int toX, int toZ) => [new(fromX, fromZ), new(toX, toZ)];

    // Chords of about half a metre; 0 degrees is east and 90 south.
    private static Mm2[] Arc(int x, int z, int radiusMm, int startDegrees, int sweepDegrees)
    {
        var chords = Math.Max(1, (int)Math.Ceiling(radiusMm * sweepDegrees * Math.PI / 180 / 500));
        var trace = new Mm2[chords + 1];
        for (var i = 0; i <= chords; i++)
        {
            var angle = (startDegrees + (sweepDegrees * (double)i / chords)) * Math.PI / 180;
            trace[i] = new Mm2(
                x + (int)Math.Round(radiusMm * Math.Cos(angle)), z + (int)Math.Round(radiusMm * Math.Sin(angle)));
        }

        return trace;
    }

    // Faces of about a cell, each 0.3 m under the ground at its middle, as the types of data/ dig them.
    private static PublishedDitch Ditch(long id, int widthMm, Mm2[] trace, Func<int, int, int> heightOfCell)
    {
        var lengths = trace.Zip(trace.Skip(1), LengthMm).ToArray();
        var total = lengths.Sum();
        var faces = new PublishedDitchFace[Math.Max(1, (int)Math.Round(total / 2_000))];
        var faceMm = total / faces.Length;
        for (var face = 0; face < faces.Length; face++)
        {
            var middle = PointAlong(trace, lengths, (face + 0.5) * faceMm);
            faces[face] = new PublishedDitchFace((int)Math.Round(faceMm), GroundAt(heightOfCell, middle.X, middle.Z) - 3_000);
        }

        return new PublishedDitch(id, 0, widthMm, trace, faces, []);
    }

    private static double LengthMm(Mm2 from, Mm2 to) =>
        Math.Sqrt(Math.Pow(to.X - (double)from.X, 2) + Math.Pow(to.Z - (double)from.Z, 2));

    private static Mm2 PointAlong(Mm2[] trace, double[] lengths, double alongMm)
    {
        var chord = 0;
        while (chord < lengths.Length - 1 && alongMm > lengths[chord])
        {
            alongMm -= lengths[chord];
            chord++;
        }

        var part = alongMm / lengths[chord];
        var (from, to) = (trace[chord], trace[chord + 1]);
        return new Mm2(
            (int)Math.Round(double.Lerp(from.X, to.X, part)), (int)Math.Round(double.Lerp(from.Z, to.Z, part)));
    }

    private static MirrorLayer<int> ReliefOf(int[] ground, TerrainHeightLayout layout, int chunkCount)
    {
        var relief = new MirrorLayer<int>(new LayerId(1), chunkCount);
        var chunksX = layout.WidthCells / layout.ChunkSideCells;
        var values = new int[layout.ChunkSideCells * layout.ChunkSideCells];
        for (var chunk = 0; chunk < chunkCount; chunk++)
        {
            for (var cell = 0; cell < values.Length; cell++)
            {
                var column = ((chunk % chunksX) * layout.ChunkSideCells) + (cell % layout.ChunkSideCells);
                var row = ((chunk / chunksX) * layout.ChunkSideCells) + (cell / layout.ChunkSideCells);
                values[cell] = ground[(row * layout.WidthCells) + column];
            }

            relief.Fill(chunk, values);
        }

        return relief;
    }

    private static ImmutableArray<PublishedExcavation> Excavations(GridShape shape, int[] ground)
    {
        (int Width, int SagittaMm, int BottomUnits, (int X, int Z)[] Axis)[] drawn =
        [
            (2_000, 0, Bottom, [(40_300, 40_700), (80_300, 80_700)]),
            (4_000, 0, Bottom, [(70_300, 40_700), (110_300, 80_700)]),
            (8_000, 0, Bottom, [(110_300, 40_700), (150_300, 80_700)]),
            (2_000, 0, Bottom, [(40_300, 100_700), (80_300, 120_700)]),
            (4_000, 0, Bottom, [(90_300, 95_700), (130_300, 115_700)]),
            (4_000, 10_000, Bottom, [(150_000, 100_000), (186_000, 100_000)]),
            (2_000, 0, Bottom, [(150_000, 40_000), (170_000, 70_000), (210_000, 63_000)]),
            (4_000, 0, Bottom, [(20_000, 62_000), (78_000, 62_000)]),
            (6_000, 0, Bottom, [(40_000, 180_000), (180_000, 170_000)]),
            (10_000, 0, Bottom, [(205_000, 228_000), (250_000, 228_000)]),
            // Two trenches with a row of cells left filled across them.
            (10_000, 0, Bottom, [(60_000, 230_000), (140_000, 230_000)]),
            (8_000, 0, Bottom, [(194_000, 174_000), (250_000, 174_000)]),
            // Crossings with different bottoms: the deeper one dug last, and dug first.
            (2_000, 0, Bottom, [(206_000, 126_000), (240_000, 96_000)]),
            (4_000, 0, DeeperBottom, [(204_000, 98_000), (242_000, 124_000)]),
            (4_000, 0, DeeperBottom, [(8_000, 92_000), (34_000, 122_000)]),
            (2_000, 0, Bottom, [(8_000, 120_000), (34_000, 94_000)]),
        ];

        var entries = ImmutableArray.CreateBuilder<PublishedExcavation>(drawn.Length + 1);
        for (var order = 0; order < drawn.Length; order++)
        {
            var (width, sagitta, bottom, points) = drawn[order];
            ImmutableArray<Mm2> axis = [.. Array.ConvertAll(points, point => new Mm2(point.X, point.Z))];
            var excavation = new ExcavationShape(axis, width, new Elevation(bottom));
            Mm2[] sampled = [.. axis];
            if (sagitta != 0)
            {
                excavation = excavation with { Pieces = [new Primitive(sagitta)] };
                sampled = new Mm2[ArcSampling.ChordCount(axis[0], axis[1], sagitta) + 1];
                ArcSampling.WriteVertices(axis[0], axis[1], sagitta, sampled);
            }

            entries.Add(new PublishedExcavation(order + 1, [excavation], Dig(StrokeBand.Cells(sampled, width, shape), bottom, ground)));
        }

        entries.Add(new PublishedExcavation(drawn.Length + 1, [], []) { Filled = Filled(shape.WidthCells, ground) });
        return entries.ToImmutable();
    }

    // As the game does: a cell of the band already at the bottom or below is not dug (ResolvedPlan).
    private static ImmutableArray<CellIndex> Dig(IEnumerable<CellIndex> band, int bottom, int[] ground)
    {
        var dug = ImmutableArray.CreateBuilder<CellIndex>();
        foreach (var cell in band)
        {
            if (ground[cell.Value] > bottom)
            {
                ground[cell.Value] = bottom;
                dug.Add(cell);
            }
        }

        return dug.ToImmutable();
    }

    // The cells of a later order with no shape: the ground is filled back across three trenches, along seven cells of one
    // and a single row of the other two.
    private static ImmutableArray<CellIndex> Filled(int widthCells, int[] ground)
    {
        (int West, int East, int North, int South)[] blocks = [(55, 61, 82, 93), (50, 50, 110, 119), (111, 111, 82, 91)];
        var cells = ImmutableArray.CreateBuilder<CellIndex>();
        foreach (var (west, east, north, south) in blocks)
        {
            for (var row = north; row <= south; row++)
            {
                for (var column = west; column <= east; column++)
                {
                    var cell = (row * widthCells) + column;
                    ground[cell] = UndugUnits;
                    cells.Add(new CellIndex(cell));
                }
            }
        }

        return cells.ToImmutable();
    }
}
#endif
