#if DEBUG
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Loop;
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
    private static readonly LayerId Relief = new(1);

    /// <summary>The field with those shapes taken, over a relief dug by them in their order.</summary>
    public static DugField Field(DugFieldSettings settings, TerrainHeightLayout layout)
    {
        var shape = new GridShape(layout.WidthCells, layout.HeightCells, layout.ChunkSideCells);
        var ground = new int[shape.WidthCells * shape.HeightCells];
        Array.Fill(ground, UndugUnits);
        var excavations = Excavations(shape, ground);
        var field = new DugField(settings, layout, Published(ground, layout, shape.ChunkCount));
        field.Take(excavations);
        return field;
    }

    // The replica of a relief is only filled by a publication.
    private static MirrorLayer<int> Published(int[] ground, TerrainHeightLayout layout, int chunkCount)
    {
        var relief = new MirrorLayer<int>(Relief, chunkCount);
        var mirror = new ViewMirror(relief);
        var registry = new PublisherRegistry();
        registry.Register(new ReliefPublisher(ground, layout, chunkCount));
        registry.Publish(new StepContext(1, 1, default, default, 0, default, ClosesDay: false));
        while (registry.View.TryTakeNext(out var publication))
        {
            mirror.Apply(publication);
            registry.View.Release(publication);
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

        entries.Add(new PublishedExcavation(drawn.Length + 1, [], Filled(shape.WidthCells, ground)));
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

    private sealed class ReliefPublisher(int[] ground, TerrainHeightLayout layout, int chunkCount) : IStatePublisher
    {
        public string PublisherId => "trial.relief";

        public void Publish(in PublishContext context, PublicationWriter writer)
        {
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

                writer.AddChunk<int>(Relief, chunk, context.StepContext.Step, values);
            }
        }
    }
}
#endif
