using System;
using System.Collections.Generic;
using System.Linq;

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

/// <summary>
/// What a strip has in common with the roads on top of it: up to where they are one carriageway, and how far
/// that height is from its own there.
/// </summary>
internal readonly record struct SharedStretch(BranchCut[] Roads, long EndMm, int OffsetTenthMm);

/// <summary>The heights of a junction. Immutable.</summary>
public sealed class JunctionElevation
{
    public const string ExistingRoadReason = "existing_road_prevails";

    private readonly BranchCut[] _branches;
    private readonly int _rampMm;
    private readonly IBranchProfile _profile;
    private readonly SharedStretch?[] _shared;
    private readonly int[] _vertexHeights;

    private JunctionElevation(
        JunctionPieces pieces, PlatformPlane platform, int rampMm, IBranchProfile profile)
    {
        Platform = platform;
        _branches = pieces.Branches.ToArray();
        _rampMm = rampMm;
        _profile = profile;
        _shared = SharedStretchesOf(pieces);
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
    /// <remarks>
    /// Where roads run on top of each other they are one carriageway with one height, the mean of what each
    /// would have at that point. A road that goes on returns to its own height over one ramp.
    /// </remarks>
    /// <exception cref="ArgumentException">The junction has no such branch.</exception>
    public int HeightOnStrip(long segmentId, long distanceMm, Mm2 point)
    {
        var index = IndexOf(segmentId);
        var branch = _branches[index];
        if (_shared[index] is not { } shared)
        {
            return OwnHeight(branch, distanceMm, point);
        }

        if (distanceMm <= shared.EndMm)
        {
            return MeanHeight(shared.Roads, point);
        }

        var own = OwnHeight(branch, distanceMm, point);
        var back = Math.Min(_rampMm, branch.Axis.Length - shared.EndMm);
        var left = shared.EndMm + back - distanceMm;

        return left <= 0
            ? own
            : Exact.ToGrid(own + Exact.Rounded((Int128)shared.OffsetTenthMm * left, back));
    }

    // The height the road would have if no other ran on top of it.
    private int OwnHeight(BranchCut branch, long distanceMm, Mm2 point)
    {
        var (axis, cut) = branch;
        var onPlane = Platform.HeightAt(point);
        if (distanceMm <= cut)
        {
            return onPlane;
        }

        var own = _profile.HeightAt(axis.SegmentId, distanceMm);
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

    // An exact mean, so that the order of the roads does not change it.
    private int MeanHeight(BranchCut[] roads, Mm2 point)
    {
        Int128 sum = 0;
        foreach (var road in roads)
        {
            sum += OwnHeight(road, road.Axis.DistanceAlong(point), point);
        }

        return Exact.ToGrid(Exact.Rounded(sum, roads.Length));
    }

    // Strips of roads that run beside each other and share a vertex, directly or through a third one, are one
    // carriageway. Null for a strip on its own.
    private SharedStretch?[] SharedStretchesOf(JunctionPieces pieces)
    {
        var contours = new HashSet<int>[_branches.Length];
        foreach (var piece in pieces.Pieces)
        {
            if (piece.Kind == JunctionPieceKind.Strip)
            {
                contours[IndexOf(piece.Id)] = [.. piece.Contour];
            }
        }

        var group = GroupsOf(contours);
        var stretches = new SharedStretch?[_branches.Length];
        for (var i = 0; i < _branches.Length; i++)
        {
            var members = Array.FindAll(Indices(), j => group[j] == group[i]);
            if (members.Length > 1)
            {
                var roads = Array.ConvertAll(members, j => _branches[j]);
                var others = Array.FindAll(members, j => j != i).SelectMany(j => contours[j]);
                stretches[i] = StretchOf(_branches[i], roads, [.. contours[i].Intersect(others)], pieces);
            }
        }

        return stretches;
    }

    private int[] GroupsOf(HashSet<int>[] contours)
    {
        var group = Indices();
        foreach (var i in Indices())
        {
            foreach (var j in Indices())
            {
                if (_branches[i].Axis.RunsBeside(_branches[j].Axis) && contours[i].Overlaps(contours[j]))
                {
                    var (kept, dropped) = (Math.Min(group[i], group[j]), Math.Max(group[i], group[j]));
                    group = Array.ConvertAll(group, label => label == dropped ? kept : label);
                }
            }
        }

        return group;
    }

    private int[] Indices() => [.. Enumerable.Range(0, _branches.Length)];

    // The carriageway ends at the farthest vertex the strip shares; the offset there is what fades out.
    private SharedStretch StretchOf(BranchCut branch, BranchCut[] roads, int[] shared, JunctionPieces pieces)
    {
        long end = 0;
        foreach (var i in shared)
        {
            end = Math.Max(end, branch.Axis.DistanceAlong(pieces.Vertices[i]));
        }

        Int128 offsets = 0;
        var count = 0;
        foreach (var i in shared)
        {
            var vertex = pieces.Vertices[i];
            if (branch.Axis.DistanceAlong(vertex) == end)
            {
                offsets += (long)MeanHeight(roads, vertex) - OwnHeight(branch, end, vertex);
                count++;
            }
        }

        return new(roads, end, count == 0 ? 0 : (int)Exact.Rounded(offsets, count));
    }

    // The platform first: a vertex it shares with a strip lies on its plane.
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

    private BranchCut BranchOf(long segmentId) => _branches[IndexOf(segmentId)];

    private int IndexOf(long segmentId)
    {
        var found = Array.FindIndex(_branches, branch => branch.Axis.SegmentId == segmentId);

        return found >= 0
            ? found
            : throw new ArgumentException("The junction has no such branch.", nameof(segmentId));
    }
}
