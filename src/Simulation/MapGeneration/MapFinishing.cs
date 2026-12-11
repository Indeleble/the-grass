using System;
using System.Threading;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>The finishing of rule 5: it corrects the ground outside the pieces.</summary>
internal static class MapFinishing
{
    private const double CellM = GridResolve.CellSizeMm / 1000.0;
    private const double ChunkM = ChunkRelief.ChunkSideCells * CellM;

    /// <summary>
    /// Which cells are pieces, which no correction touches (rules 2 and 3): the channel with its flat bank, the
    /// scarp of the start curve, the start flat, and the pond with its connection.
    /// </summary>
    public static bool[] Pieces(MapSkeleton skeleton, MapGenerationData data, MapRelief relief, double bankFlatWidthM)
    {
        var side = relief.SideCells;
        var pieces = new bool[side * side];
        var chunksPerSide = side / ChunkRelief.ChunkSideCells;
        var halfDiagonal = DetMath.Sqrt(2) * ChunkM / 2;
        var (axis, channel) = (new ValleyProjection(skeleton.Axis.Line), new ValleyProjection(skeleton.Channel.Line));
        var profile = new ValleyProfile(skeleton, data);
        var bank = ChunkRelief.HalfChannelOf(data) + bankFlatWidthM;

        for (var chunk = 0; chunk < chunksPerSide * chunksPerSide; chunk++)
        {
            var centre = new MapPoint(
                ((chunk % chunksPerSide) + 0.5) * ChunkM, ((chunk / chunksPerSide) + 0.5) * ChunkM);
            var (onAxis, onChannel) = (axis.Over(centre, halfDiagonal), channel.Over(centre, halfDiagonal));
            for (var i = 0; i < ChunkRelief.ChunkSideCells * ChunkRelief.ChunkSideCells; i++)
            {
                var cell = ChunkRelief.CellOf(chunk, i, side);
                var at = new MapPoint(((cell % side) + 0.5) * CellM, ((cell / side) + 0.5) * CellM);
                pieces[cell] = skeleton.Bench.Covers(at) || relief.Forms[cell] switch
                {
                    ValleyForm.Channel or ValleyForm.PondConnection or ValleyForm.Pond => true,
                    ValleyForm.DryBed => onChannel.Least <= bank && onChannel.Of(at).Distance <= bank,
                    ValleyForm.Scarp => relief.Levels[cell] == 1 && OnStartCurve(onAxis.Of(at)),
                    _ => false,
                };
            }
        }

        return pieces;

        // The first scarp of the outer bank, where it reaches the bed or nearly so (the start curve).
        bool OnStartCurve(Projection at) =>
            at.Positive == profile.OuterIsPositive && profile.IsNarrowFloodplain(at);
    }
}

/// <param name="bankFlatWidthM">As in <see cref="SkeletonStep"/>.</param>
internal sealed class FinishingStep(MapGenRollPurposes purposes, double bankFlatWidthM) : IMapGenerationStep
{
    public MapGenerationPhase Phase => MapGenerationPhase.Finishing;

    public void Run(MapDraft draft, CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(purposes);
        var (relief, data) = (draft.Relief!, draft.Request.Data);
        var pieces = MapFinishing.Pieces(draft.Skeleton!, data, relief, bankFlatWidthM);
        cancellation.ThrowIfCancellationRequested();

        var heights = (int[])relief.Heights.Clone();
        new Drainage(relief.SideCells, DrainSteps.Of(data.Valley.MinDrainageSlopeDeg))
            .Fill(heights, relief.Forms, pieces, cancellation);

        draft.Relief = relief with
        {
            Heights = heights,
            Corrections = CorrectionLog.Add(relief.Corrections, relief.Heights, heights, CorrectionKind.Drainage),
        };
    }
}
