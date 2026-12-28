using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// The pieces to draw of what Edit points at (story tools 141): the band of each section, as wide as its road and cut to
/// the map of <paramref name="shape"/>, and a disc for a node.
/// </summary>
public sealed class RoadShapePieces(GridShape shape)
{
    // Technical values: the sides of the disc of a node, and how much wider than its road it is, to stand out on it.
    private const int DiscSides = 32;
    private const double DiscOverRoad = 1.6;

    /// <summary>The border goes round each piece, but not where two sections meet side to side.</summary>
    public PlanPieceSet Of(IReadOnlyList<RoadShape> shapes)
    {
        ArgumentNullException.ThrowIfNull(shapes);
        var builder = new PieceSetBuilder();
        foreach (var road in shapes)
        {
            builder.Add(RingsOf(road), PlanMarkClass.Unknown);
        }

        return builder.ToSet();
    }

    /// <summary>The shapes that are drawn as one mesh: all those on the ground, which share their border where they
    /// meet, and each deck on its own, with heights of its own.</summary>
    public static IReadOnlyList<IReadOnlyList<RoadShape>> BySurface(IReadOnlyList<RoadShape> shapes)
    {
        ArgumentNullException.ThrowIfNull(shapes);
        RoadShape[] ground = [.. shapes.Where(shape => shape.Deck is null)];
        IEnumerable<IReadOnlyList<RoadShape>> decks = shapes
            .Where(shape => shape.Deck is not null)
            .Select(shape => new[] { shape });

        return ground.Length == 0 ? [.. decks] : [ground, .. decks];
    }

    /// <summary>Where the text of a shape goes: the middle of its axis, in metres of the map.</summary>
    public static Vector2 MiddleOf(RoadShape shape)
    {
        ArgumentNullException.ThrowIfNull(shape);
        var axis = shape.Axis.Span;

        return Vector2.Lerp(PlanCut.MetresOf(axis[(axis.Length - 1) / 2]), PlanCut.MetresOf(axis[axis.Length / 2]), 0.5f);
    }

    /// <summary>How far the disc of a node reaches from it.</summary>
    internal static double DiscRadiusMm(int widthMm) => DiscOverRoad * widthMm / 2;

    private Mm2[][] RingsOf(RoadShape road) => road.Axis.Length == 1
        ? [DiscOf(road.Axis.Span[0], DiscRadiusMm(road.WidthMm))]
        : StrokeBand.Outline(road.Axis, road.WidthMm, shape);

    private static Mm2[] DiscOf(Mm2 centre, double radiusMm) =>
        [.. Enumerable.Range(0, DiscSides).Select(side => Math.Tau * side / DiscSides).Select(angle => new Mm2(
            centre.X + (int)Math.Round(radiusMm * Math.Cos(angle)), centre.Z + (int)Math.Round(radiusMm * Math.Sin(angle))))];
}
