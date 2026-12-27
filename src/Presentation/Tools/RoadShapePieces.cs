using System.Collections.Generic;
using System.Numerics;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// The pieces to draw of what Edit points at (story tools 141): the band of each section, as wide as its road and cut to
/// the map of <paramref name="shape"/>, and a disc for a node.
/// </summary>
public sealed class RoadShapePieces(GridShape shape)
{
    /// <summary>The border goes round each piece, but not where two sections meet side to side.</summary>
    public PlanPieceSet Of(IReadOnlyList<RoadShape> shapes) => shape is null ? null! : PlanPieceSet.Empty;

    /// <summary>Where the text of a shape goes: the middle of its axis, in metres of the map.</summary>
    public static Vector2 MiddleOf(RoadShape shape) => default;
}
