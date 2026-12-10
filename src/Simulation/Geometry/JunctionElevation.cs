using System;

namespace TheGrass.Simulation.Geometry;

/// <summary>The ground at a node, as a plane given by three whole numbers.</summary>
/// <param name="HeightTenthMm">At the node, in tenths of a millimetre.</param>
/// <param name="RiseEastPpm">How much it rises towards +X, in millionths of the distance.</param>
/// <param name="RiseSouthPpm">How much it rises towards +Z, in millionths of the distance.</param>
public readonly record struct TerrainAtNode(int HeightTenthMm, int RiseEastPpm, int RiseSouthPpm);

/// <summary>Where a junction stands and what fixes its height.</summary>
/// <param name="ExistingRoadHeightTenthMm">Of the road already built there, if any: it prevails.</param>
/// <param name="WrittenHeightTenthMm">Typed by the player, if any: it prevails over the ground.</param>
public readonly record struct JunctionSite(
    Mm2 Node,
    TerrainAtNode Terrain,
    int? ExistingRoadHeightTenthMm = null,
    int? WrittenHeightTenthMm = null);

/// <summary>The limits of the heights of a junction, taken from data/ and converted by the caller.</summary>
/// <param name="RampMm">How long a branch takes from the platform to its own profile.</param>
/// <param name="MaxRisePpm">The steepest slope of the road type, in millionths.</param>
public readonly record struct JunctionGrade(int RampMm, int MaxRisePpm);

/// <summary>
/// The inclined plane of a platform (ADR-0016 D4): level across the slope and ramped along it.
/// </summary>
public readonly record struct PlatformPlane(Mm2 Origin, int HeightTenthMm, int RiseEastPpm, int RiseSouthPpm)
{
    // Unit conversion: millionths of a distance in millimetres, in tenths of a millimetre.
    private const int MillionthsOfMmPerTenthMm = 100_000;

    public int HeightAt(Mm2 point)
    {
        var rise = ((Int128)RiseEastPpm * ((long)point.X - Origin.X))
            + ((Int128)RiseSouthPpm * ((long)point.Z - Origin.Z));

        return Exact.ToGrid(HeightTenthMm + Exact.Rounded(rise, MillionthsOfMmPerTenthMm));
    }
}

/// <summary>The heights a branch would have on its own, away from any junction.</summary>
public interface IBranchProfile
{
    /// <summary>In tenths of a millimetre, at a distance along the axis from the node.</summary>
    int HeightAt(long segmentId, long distanceMm);
}

/// <summary>The heights of a junction. Immutable.</summary>
public sealed class JunctionElevation
{
    public const string ExistingRoadReason = "existing_road_prevails";

    private readonly BranchCut[] _branches;
    private readonly int _rampMm;
    private readonly IBranchProfile _profile;
    private readonly int[] _vertexHeights;

    private JunctionElevation(
        JunctionPieces pieces, PlatformPlane platform, int rampMm, IBranchProfile profile)
    {
        Platform = platform;
        _branches = pieces.Branches.ToArray();
        _rampMm = rampMm;
        _profile = profile;
        _vertexHeights = HeightsOf(pieces);
    }

    public PlatformPlane Platform { get; }

    /// <summary><see cref="ExistingRoadReason"/> when the road already built fixes the height.</summary>
    public string? Reason { get; private init; }

    /// <summary>One for each vertex of the pieces, in tenths of a millimetre.</summary>
    public ReadOnlySpan<int> VertexHeights => _vertexHeights;

    /// <exception cref="ArgumentOutOfRangeException">
    /// A ramp that is not positive or a negative maximum rise.
    /// </exception>
    public static JunctionElevation Of(
        JunctionPieces pieces, JunctionSite site, JunctionGrade grade, IBranchProfile profile)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(grade.RampMm);
        ArgumentOutOfRangeException.ThrowIfNegative(grade.MaxRisePpm);

        return new(pieces, PlaneOf(site, grade.MaxRisePpm), grade.RampMm, profile)
        {
            Reason = site.ExistingRoadHeightTenthMm is null ? null : ExistingRoadReason,
        };
    }

    /// <summary>The distance from the node at which the ramp of a branch leaves the platform.</summary>
    /// <exception cref="ArgumentException">The junction has no such branch.</exception>
    public long RampStartMm(long segmentId) => BranchOf(segmentId).Cut;

    /// <summary>
    /// The height of a point of the surface of a strip, at that distance along its axis: on the platform
    /// plane up to the start of the ramp and on the profile of the branch once the ramp is over. A branch
    /// shorter than the ramp reaches its profile at its end.
    /// </summary>
    /// <exception cref="ArgumentException">The junction has no such branch.</exception>
    public int HeightOnStrip(long segmentId, long distanceMm, Mm2 point)
    {
        var (axis, cut) = BranchOf(segmentId);
        var onPlane = Platform.HeightAt(point);
        if (distanceMm <= cut)
        {
            return onPlane;
        }

        var own = _profile.HeightAt(segmentId, distanceMm);
        var ramp = Math.Min(_rampMm, axis.Length - cut);

        return distanceMm >= cut + ramp
            ? own
            : Exact.ToGrid(onPlane + Exact.Rounded((Int128)((long)own - onPlane) * (distanceMm - cut), ramp));
    }

    private static PlatformPlane PlaneOf(JunctionSite site, int maxRisePpm)
    {
        var ground = site.Terrain;
        var height = site.ExistingRoadHeightTenthMm ?? site.WrittenHeightTenthMm ?? ground.HeightTenthMm;
        var squared = ((Int128)ground.RiseEastPpm * ground.RiseEastPpm)
            + ((Int128)ground.RiseSouthPpm * ground.RiseSouthPpm);
        if (squared <= (Int128)maxRisePpm * maxRisePpm)
        {
            return new(site.Node, height, ground.RiseEastPpm, ground.RiseSouthPpm);
        }

        // Too steep: the same way up, shortened. The root is rounded up so that the limit is never passed.
        var slope = Exact.Root((UInt128)squared);
        if (slope * slope < squared)
        {
            slope++;
        }

        return new(
            site.Node,
            height,
            (int)((Int128)ground.RiseEastPpm * maxRisePpm / slope),
            (int)((Int128)ground.RiseSouthPpm * maxRisePpm / slope));
    }

    // The platform first: a vertex it shares with a strip lies on its plane. One that two strips share, off
    // the platform, takes its height from the first of them, so that every vertex has one height.
    private int[] HeightsOf(JunctionPieces pieces)
    {
        var heights = new int?[pieces.Vertices.Length];
        foreach (var piece in pieces.Pieces)
        {
            if (piece.Kind == JunctionPieceKind.Platform)
            {
                foreach (var i in piece.Contour)
                {
                    heights[i] = Platform.HeightAt(pieces.Vertices[i]);
                }
            }
        }

        foreach (var piece in pieces.Pieces)
        {
            if (piece.Kind == JunctionPieceKind.Strip)
            {
                var axis = BranchOf(piece.Id).Axis;
                foreach (var i in piece.Contour)
                {
                    var vertex = pieces.Vertices[i];
                    heights[i] ??= HeightOnStrip(piece.Id, axis.DistanceAlong(vertex), vertex);
                }
            }
        }

        return Array.ConvertAll(heights, height => height!.Value);
    }

    private BranchCut BranchOf(long segmentId)
    {
        var found = Array.FindIndex(_branches, branch => branch.Axis.SegmentId == segmentId);

        return found >= 0
            ? _branches[found]
            : throw new ArgumentException("The junction has no such branch.", nameof(segmentId));
    }
}
