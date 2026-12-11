using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>
/// The cells of each form of the ground meant for water, which never change after the generation (rule 7): the
/// beds and the hollows, never the water, whose state belongs to hydrology. Every list is by cell index.
/// </summary>
/// <param name="Pond">The hollow of the start pond with its connection to the channel.</param>
/// <param name="Entries">The cells of the edge of the map where the channel comes in.</param>
/// <param name="Exits">The cells of the edge of the map where it goes out.</param>
internal sealed record StaticWaterMap(
    int[] Channel, int[] Wadis, int[] Meanders, int[] Pond, int[] Entries, int[] Exits)
{
    private const double CellM = GridResolve.CellSizeMm / 1000.0;

    public static StaticWaterMap Of(MapSkeleton skeleton, MapRelief relief)
    {
        var channel = new List<int>();
        var wadis = new List<int>();
        var meanders = new List<int>();
        var pond = new List<int>();
        for (var cell = 0; cell < relief.Forms.Length; cell++)
        {
            var list = relief.Forms[cell] switch
            {
                ValleyForm.Channel => channel,
                ValleyForm.Wadi => wadis,
                ValleyForm.AbandonedMeander => meanders,
                ValleyForm.Pond or ValleyForm.PondConnection => pond,
                _ => null,
            };
            list?.Add(cell);
        }

        // The channel comes in where its axis begins: each cell of the edge goes with the nearer of its two ends.
        var line = skeleton.Channel.Line;
        var side = relief.SideCells;
        var edge = channel.Where(cell => OnEdge(cell, side))
            .ToLookup(cell => IsUpstream(cell, side, line[0], line[line.Count - 1]));
        return new StaticWaterMap(
            [.. channel], [.. wadis], [.. meanders], [.. pond], [.. edge[true]], [.. edge[false]]);
    }

    private static bool OnEdge(int cell, int side) =>
        cell % side == 0 || cell % side == side - 1 || cell / side == 0 || cell / side == side - 1;

    private static bool IsUpstream(int cell, int side, MapPoint head, MapPoint mouth)
    {
        var at = new MapPoint(((cell % side) + 0.5) * CellM, ((cell / side) + 0.5) * CellM);
        return at.DistanceTo(head) < at.DistanceTo(mouth);
    }
}

internal sealed class StaticWaterStep : IMapGenerationStep
{
    public MapGenerationPhase Phase => MapGenerationPhase.StrataAndVegetation;

    public void Run(MapDraft draft, CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        draft.Water = StaticWaterMap.Of(draft.Skeleton!, draft.Relief!);
    }
}
