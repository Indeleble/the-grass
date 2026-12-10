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

/// <summary>The inclined plane of a platform (ADR-0016 D4).</summary>
public readonly record struct PlatformPlane(Mm2 Origin, int HeightTenthMm, int RiseEastPpm, int RiseSouthPpm)
{
    public int HeightAt(Mm2 point) => throw new NotImplementedException();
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

    public PlatformPlane Platform => throw new NotImplementedException();

    public string? Reason => throw new NotImplementedException();

    /// <summary>One for each vertex of the pieces, in tenths of a millimetre.</summary>
    public ReadOnlySpan<int> VertexHeights => throw new NotImplementedException();

    /// <exception cref="ArgumentOutOfRangeException">
    /// A ramp that is not positive or a negative maximum rise.
    /// </exception>
    public static JunctionElevation Of(
        JunctionPieces pieces, JunctionSite site, JunctionGrade grade, IBranchProfile profile) =>
        throw new NotImplementedException();

    /// <summary>The distance from the node at which the ramp of a branch leaves the platform.</summary>
    public long RampStartMm(long segmentId) => throw new NotImplementedException();

    /// <summary>The height of a point of the surface of a strip, at that distance along its axis.</summary>
    public int HeightOnStrip(long segmentId, long distanceMm, Mm2 point) => throw new NotImplementedException();
}
