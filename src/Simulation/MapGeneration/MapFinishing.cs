using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Randomness;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>The finishing of rule 5: it corrects the ground outside the pieces.</summary>
internal static class MapFinishing
{
    private const double CellM = GridResolve.CellSizeMm / 1000.0;
    private const double ChunkM = ChunkRelief.ChunkSideCells * CellM;

    /// <summary>
    /// Which cells are pieces, which no correction touches (rules 2 and 3): the channel with its talus and flat bank, the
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
        var bank = ChunkRelief.HalfChannelOf(data) + BankSection.Of(data).ReachM + bankFlatWidthM;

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

/// <summary>
/// In this order (ADR-0009 D5): drainage, the outcrops on the drained ground, drainage again, the correction log
/// and the marking of rock.
/// </summary>
/// <param name="bankFlatWidthM">As in <see cref="SkeletonStep"/>.</param>
internal sealed class FinishingStep(MapGenRollPurposes purposes, double bankFlatWidthM) : IMapGenerationStep
{
    public MapGenerationPhase Phase => MapGenerationPhase.Finishing;

    public void Run(MapDraft draft, CancellationToken cancellation)
    {
        var (relief, data, skeleton) = (draft.Relief!, draft.Request.Data, draft.Skeleton!);
        var pieces = MapFinishing.Pieces(skeleton, data, relief, bankFlatWidthM);
        cancellation.ThrowIfCancellationRequested();

        var steps = DrainSteps.Of(data.Valley.MinDrainageSlopeDeg);
        var drainage = new Drainage(relief.SideCells, steps);
        var heights = (int[])relief.Heights.Clone();
        drainage.Fill(heights, relief.Forms, pieces, cancellation);

        var rolls = new Rolls(new KeyedRandom(draft.Seed), purposes.ForOutcrops);
        var domes = Outcrops.Place(skeleton, data, relief, rolls);
        var forms = (ValleyForm[])relief.Forms.Clone();
        var raised = (int[])relief.Heights.Clone();
        foreach (var (cell, rise) in domes.SelectMany(dome => dome))
        {
            heights[cell] += rise;
            raised[cell] += rise;
            forms[cell] = ValleyForm.Outcrop;
        }

        // The domes dam the ground behind them. Filling the pocket may raise a cell under one, even the start one:
        // that raises its base, and the rock over the base stays as it was.
        drainage.Fill(heights, forms, pieces, cancellation);

        var log = CorrectionLog.Add(relief.Corrections, relief.Heights, raised, CorrectionKind.Outcrop);
        log = CorrectionLog.Add(log, raised, heights, CorrectionKind.Drainage);
        var rock = new RockMarking(relief.SideCells, data.Valley.MaxNaturalSlopeDeg).Mark(heights, forms, pieces);

        skeleton.Outcrops = [.. domes.Select(dome => Standing(dome, heights))];
        draft.Relief = relief with { Heights = heights, Forms = forms, Corrections = CorrectionLog.AddMarks(log, rock) };
    }

    private static Outcrop Standing(IReadOnlyList<DomeCell> dome, int[] heights)
    {
        var cells = dome.Select(c => new OutcropCell(c.Cell, heights[c.Cell] - c.Rise)).ToList();
        var rise = dome.Sum(c => (long)c.Rise);
        return new Outcrop(cells, new Volume(rise * Outcrops.CubicCentimetresPerUnit));
    }
}
