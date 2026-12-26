using System;

namespace TheGrass.Simulation.Geometry;

/// <summary>A road that leaves a node: the line or arc from the node to its other end.</summary>
/// <param name="SegmentId">
/// The road that leaves the node. When its continuation reaches the junction at the other end it names the whole
/// chain, not its first line or arc: both junctions give the chain the same identifier, or neither learns where the
/// other one cuts it.
/// </param>
/// <param name="SagittaMm">Of the arc walked from the node to the end, positive to the left; 0 = line.</param>
public readonly record struct JunctionBranch(long SegmentId, Mm2 End, int WidthMm, int SagittaMm = 0)
{
    /// <summary>
    /// The lines and arcs the road goes on through after <see cref="End"/>, in order; empty when it ends there. The way
    /// it leaves the node, and so its corners, are read from the first line or arc alone.
    /// </summary>
    public ReadOnlyMemory<JunctionStretch> Continuation { get; init; }

    /// <summary>
    /// Whether the road ends there with no other one: when its corners need more than its length the platform takes it
    /// whole, up to its end, instead of leaving the junction without one.
    /// </summary>
    public bool EndsLoose { get; init; }
}

/// <summary>A line or arc that goes on from where the one before it ends.</summary>
/// <param name="SagittaMm">Of the arc walked away from the node, positive to the left; 0 = line.</param>
public readonly record struct JunctionStretch(Mm2 End, int SagittaMm = 0);

/// <summary>The shape of the corners, taken from data/ and converted to millimetres by the caller.</summary>
/// <param name="ToleranceMm">The geometric tolerance: what is closer than this is one point or one line.</param>
public readonly record struct JunctionShape(int CornerRadiusMm, int MaxTangentMm, int ToleranceMm);

/// <summary>The angle limits of a junction, taken from data/ and converted by the caller.</summary>
/// <param name="NarrowRoadMinimum">Applies when both branches are at most the narrow road width.</param>
/// <param name="ToleranceMm">The geometric tolerance: how far the end of a branch may be off.</param>
public readonly record struct JunctionAngleLimits(
    IntegerAngle Minimum, IntegerAngle NarrowRoadMinimum, int NarrowRoadMaxWidthMm, int ToleranceMm);

/// <summary>The platform of a node, or the strip of one of its branches. Listed in this order.</summary>
public enum JunctionPieceKind
{
    Platform,
    Strip,
}

/// <summary>A branch and how far from its node its strip starts.</summary>
internal readonly record struct BranchCut(BranchAxis Axis, long Cut);

/// <summary>One polygon of a junction.</summary>
public sealed class JunctionPiece
{
    private readonly int[] _contour;

    internal JunctionPiece(long id, JunctionPieceKind kind, int[] contour)
    {
        Id = id;
        Kind = kind;
        _contour = contour;
    }

    /// <summary>The node for a platform, the segment for a strip.</summary>
    public long Id { get; }

    public JunctionPieceKind Kind { get; }

    /// <summary>Indices of the shared vertices, anticlockwise from the lowest one by (z, x).</summary>
    public ReadOnlySpan<int> Contour => _contour;
}

/// <summary>
/// A junction as a partition: pieces that refer by index to one list of vertices, so neighbours share their
/// common border by construction (ADR-0016 D4). Immutable.
/// </summary>
public sealed class JunctionPieces
{
    private readonly Mm2[] _vertices;
    private readonly JunctionPiece[] _pieces;
    private readonly int[] _outline;

    private readonly BranchCut[] _branches;

    internal JunctionPieces(Mm2[] vertices, JunctionPiece[] pieces, int[] outline, BranchCut[] branches)
    {
        _vertices = vertices;
        _pieces = pieces;
        _outline = outline;
        _branches = branches;
    }

    /// <summary>The branches the strips were cut from, for what is worked out along their axes.</summary>
    internal ReadOnlySpan<BranchCut> Branches => _branches;

    public ReadOnlySpan<Mm2> Vertices => _vertices;

    /// <summary>Sorted by identifier and then by kind.</summary>
    public ReadOnlySpan<JunctionPiece> Pieces => _pieces;

    /// <summary>The border of all the pieces together, written like a contour.</summary>
    public ReadOnlySpan<int> Outline => _outline;
}
