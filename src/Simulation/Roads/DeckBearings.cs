using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.World.Terraforming;

namespace TheGrass.Simulation.Roads;

/// <summary>A piece of a plan over the earth that bears the decks it leaves (roads rule 9). Pure.</summary>
internal static class DeckBearings
{
    /// <summary>The piece between a stop of a section and the next one, its earth not yet laid.</summary>
    public static PlannedPiece BarePiece(
        RoadSectionTopology topology, int stop, StripSource source, (long[] Lengths, Func<long, int> At) heights) => new(
        topology.Stops[stop],
        topology.Stops[stop + 1],
        source.Pieces[0],
        heights.At(heights.Lengths[topology.StopVertices[stop]]),
        heights.At(heights.Lengths[topology.StopVertices[stop + 1]]),
        new([], []),
        source.BuiltLengthMm * source.WidthMm,
        []);

    /// <summary>The piece with its earth, and the platforms it reaches.</summary>
    public static PlannedPiece WithEarth(
        PlannedPiece bare, ImmutableArray<TargetCell> strip, IReadOnlyList<PlatformOverNodes> platforms)
    {
        var cells = strip.Select(cell => cell.Cell).ToHashSet();
        var reached = platforms.Where(over => over.Platform.Cells.Any(cells.Contains)).ToList();

        return bare with
        {
            Surface = new(strip, [.. reached.Select(over => over.Platform)]),
            Under = [.. reached.SelectMany(over => over.Nodes)],
        };
    }

    /// <summary>The earth all across the width of the decks, unless terraforming cannot do it: then only next to their
    /// nodes, so that no footbridge is left without its road for its borders.</summary>
    public static PlannedPiece AsFarAsItCan(
        DeckEnd[] decks, Func<DeckEnd[], PlannedPiece> over, Func<PlannedPiece, bool> isRefused)
    {
        var across = over(decks);

        return decks.Length == 0 || !isRefused(across)
            ? across
            : over(ByTheirEndOnly(decks)) with { IsBorneByItsEndOnly = true };
    }

    /// <summary>The decks of a section as its pieces bear them, for what is drawn of the whole of it.</summary>
    public static DeckEnd[] AsBorneBy(DeckEnd[] decks, IEnumerable<PlannedPiece> pieces) =>
        decks.Length > 0 && pieces.Any(piece => piece.IsBorneByItsEndOnly) ? ByTheirEndOnly(decks) : decks;

    private static DeckEnd[] ByTheirEndOnly(DeckEnd[] decks) =>
        [.. decks.Select(deck => deck with { IsBorneAcross = false })];
}
