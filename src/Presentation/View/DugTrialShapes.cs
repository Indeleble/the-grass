using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.View;

/// <summary>
/// The made-up shapes of the trial scene of the carved trench (suavizado 006): straight, bent, curved and crossing
/// trenches, one deeper than the margin of the field and a block left filled. No simulation is behind them, and their
/// sizes are those of the trial, not of the game. It needs a map of at least 256 cells a side.
/// </summary>
public static class DugTrialShapes
{
    /// <summary>The field with those shapes taken, over a relief left at height zero so that all of them hold.</summary>
    public static DugField Field(DugFieldSettings settings, TerrainHeightLayout layout, MirrorLayer<int> relief)
    {
        var field = new DugField(settings, layout, relief);
        field.Take(Excavations(layout));
        return field;
    }

    private static ImmutableArray<PublishedExcavation> Excavations(TerrainHeightLayout layout)
    {
        (int Width, int SagittaMm, (int X, int Z)[] Axis)[] drawn =
        [
            (2_000, 0, [(40_300, 40_700), (80_300, 80_700)]),
            (4_000, 0, [(70_300, 40_700), (110_300, 80_700)]),
            (8_000, 0, [(110_300, 40_700), (150_300, 80_700)]),
            (2_000, 0, [(40_300, 100_700), (80_300, 120_700)]),
            (4_000, 0, [(90_300, 95_700), (130_300, 115_700)]),
            (4_000, 10_000, [(150_000, 100_000), (186_000, 100_000)]),
            (2_000, 0, [(150_000, 40_000), (170_000, 70_000), (210_000, 63_000)]),
            (4_000, 0, [(20_000, 62_000), (78_000, 62_000)]),
            (6_000, 0, [(40_000, 180_000), (180_000, 170_000)]),
            (10_000, 0, [(205_000, 228_000), (250_000, 228_000)]),
        ];

        var shape = new GridShape(layout.WidthCells, layout.HeightCells, layout.ChunkSideCells);
        var entries = ImmutableArray.CreateBuilder<PublishedExcavation>(drawn.Length + 1);
        for (var order = 0; order < drawn.Length; order++)
        {
            var (width, sagitta, points) = drawn[order];
            ImmutableArray<Mm2> axis = [.. Array.ConvertAll(points, point => new Mm2(point.X, point.Z))];
            var excavation = new ExcavationShape(axis, width, new Elevation(0));
            Mm2[] sampled = [.. axis];
            if (sagitta != 0)
            {
                excavation = excavation with { Pieces = [new Primitive(sagitta)] };
                sampled = new Mm2[ArcSampling.ChordCount(axis[0], axis[1], sagitta) + 1];
                ArcSampling.WriteVertices(axis[0], axis[1], sagitta, sampled);
            }

            entries.Add(new PublishedExcavation(order + 1, [excavation], [.. StrokeBand.Cells(sampled, width, shape)]));
        }

        entries.Add(Filled(drawn.Length + 1, shape.WidthCells));
        return entries.ToImmutable();
    }

    // A later order with no shape, over a block across the widest southern trench: the earlier shape stops holding
    // there, as where the ground is filled back.
    private static PublishedExcavation Filled(long order, int widthCells)
    {
        var cells = new List<CellIndex>();
        for (var row = 82; row < 94; row++)
        {
            for (var column = 55; column < 62; column++)
            {
                cells.Add(new CellIndex((row * widthCells) + column));
            }
        }

        return new PublishedExcavation(order, [], [.. cells]);
    }
}
