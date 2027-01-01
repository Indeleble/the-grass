using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>A point of a profile: how far along the axis and how high, in tenths of a millimetre.</summary>
public readonly record struct ProfileSample(long DistanceMm, int HeightTenthMm);

/// <summary>A height the profile has to go through: that of a node the plan joins.</summary>
internal readonly record struct ProfilePin(long DistanceMm, int HeightTenthMm);

/// <summary>A part of a section that is not buildable, from and to along its axis.</summary>
internal readonly record struct ProfileFault(string Code, long FromMm, long ToMm);

/// <summary>What the profile of one section is checked against.</summary>
internal readonly record struct ProfileLimits(int WidthMm, int MaxRisePpm, int MaxAdjustmentMm);

/// <summary>
/// The ground between cell centres, bilinear as the view draws it (ADR-0017 D2) and in whole numbers. Heights
/// are in thousandths of a tenth of a millimetre, so that rounding never decides a limit.
/// </summary>
internal sealed class GroundSurface(ITerrainReader terrain)
{
    /// <summary>Fine units in a tenth of a millimetre: a unit conversion.</summary>
    public const int FinePerTenthMm = 1_000;

    /// <summary>A unit conversion.</summary>
    public const int TenthMmPerMm = Elevation.UnitsPerMetre / 1_000;

    private const int CellMm = GridResolve.CellSizeMm;

    // Millionths of the distance, from a rise in fine units over one cell.
    private const int FinePerPpmOverACell = CellMm * TenthMmPerMm * FinePerTenthMm / 1_000_000;

    public static long FineOfMm(long millimetres) => millimetres * TenthMmPerMm * FinePerTenthMm;

    public GridShape Shape => terrain.Shape;

    /// <summary>Outside the cell centres, the height of the nearest edge.</summary>
    public long FineAt(Mm2 point)
    {
        var (column, nextColumn, east) = Between(point.X, terrain.Shape.WidthCells);
        var (row, nextRow, south) = Between(point.Z, terrain.Shape.HeightCells);
        var north = (UnitsAt(column, row) * (CellMm - east)) + (UnitsAt(nextColumn, row) * east);
        var below = (UnitsAt(column, nextRow) * (CellMm - east)) + (UnitsAt(nextColumn, nextRow) * east);
        var sum = ((Int128)north * (CellMm - south)) + ((Int128)below * south);

        return (long)Exact.Rounded(sum * FinePerTenthMm, (Int128)CellMm * CellMm);
    }

    /// <summary>
    /// Where the ground can be farthest from a plane over a polygon: its vertices and the cell centres inside it.
    /// </summary>
    public static List<Mm2> Extremes(ReadOnlySpan<Mm2> vertices, ReadOnlySpan<int> contour)
    {
        var points = new List<Mm2>(contour.Length);
        var (min, max) = (new Mm2(int.MaxValue, int.MaxValue), new Mm2(int.MinValue, int.MinValue));
        foreach (var i in contour)
        {
            points.Add(vertices[i]);
            min = new(Math.Min(min.X, vertices[i].X), Math.Min(min.Z, vertices[i].Z));
            max = new(Math.Max(max.X, vertices[i].X), Math.Max(max.Z, vertices[i].Z));
        }

        for (var z = CentreFrom(min.Z); z <= max.Z; z += CellMm)
        {
            for (var x = CentreFrom(min.X); x <= max.X; x += CellMm)
            {
                if (JunctionOverlap.Contains(vertices, contour, new(x, z)))
                {
                    points.Add(new(x, z));
                }
            }
        }

        return points;
    }

    /// <summary>The height and the slope at a node, measured over one cell around it.</summary>
    public TerrainAtNode AtNode(Mm2 node)
    {
        const int Half = CellMm / 2;
        var east = FineAt(new(node.X + Half, node.Z)) - FineAt(new(node.X - Half, node.Z));
        var south = FineAt(new(node.X, node.Z + Half)) - FineAt(new(node.X, node.Z - Half));

        return new(
            Exact.ToGrid(Exact.Rounded(FineAt(node), FinePerTenthMm)),
            Exact.ToGrid(Exact.Rounded(east, FinePerPpmOverACell)),
            Exact.ToGrid(Exact.Rounded(south, FinePerPpmOverACell)));
    }

    /// <summary>The first cell centre not before a position.</summary>
    public static int CentreFrom(int position) => ((position + (CellMm / 2) - 1) / CellMm * CellMm) + (CellMm / 2);

    private static (int Low, int High, int Part) Between(int position, int cells)
    {
        var fromFirst = Math.Clamp(position - (CellMm / 2), 0, (cells - 1) * CellMm);
        var low = fromFirst / CellMm;

        return (low, Math.Min(low + 1, cells - 1), fromFirst % CellMm);
    }

    private long UnitsAt(int column, int row) => terrain.Surface(terrain.Shape.IndexOf(new(column, row))).Units;
}

/// <summary>
/// The profile of a section that follows the terrain (roads rule 3): the ground along its axis, sampled at equal
/// steps no longer than the spacing and smoothed with a window that shrinks evenly towards the ends, so that a
/// straight ramp stays itself.
/// </summary>
public sealed class TerrainFollowingProfile
{
    private readonly Mm2[] _axis;
    private readonly long[] _lengths;
    private readonly long[] _distances;
    private readonly long[] _heights;
    private bool[]? _isRamp;

    private TerrainFollowingProfile(GroundSurface ground, Mm2[] axis, int spacingMm, int smoothingMm)
    {
        _axis = axis;
        _lengths = LengthsOf(axis);
        var length = _lengths[^1];
        var steps = (int)Math.Max(1, (length + spacingMm - 1) / spacingMm);
        _distances = [.. Enumerable.Range(0, steps + 1).Select(i => (long)Exact.Rounded((Int128)length * i, steps))];
        var window = length == 0 ? 0 : (int)Math.Min(steps, (long)(smoothingMm / 2) * steps / length);
        _heights = Smoothed([.. _distances.Select(distance => ground.FineAt(PointAt(distance).Point))], window);
    }

    public static IReadOnlyList<ProfileSample> Sample(
        ITerrainReader terrain, ReadOnlySpan<Mm2> axis, int spacingMm, int smoothingMm)
    {
        var profile = Of(new GroundSurface(terrain), axis, spacingMm, smoothingMm);

        return [.. profile._distances.Select((distance, i) => new ProfileSample(distance, ToTenthMm(profile._heights[i])))];
    }

    internal static TerrainFollowingProfile Of(
        GroundSurface ground, ReadOnlySpan<Mm2> axis, int spacingMm, int smoothingMm) =>
        new(ground, axis.ToArray(), spacingMm, smoothingMm);

    /// <summary>The distance along the axis of each of its vertices.</summary>
    internal static long[] LengthsOf(ReadOnlySpan<Mm2> axis)
    {
        var lengths = new long[axis.Length];
        for (var i = 1; i < axis.Length; i++)
        {
            var squared = RoadPlanTopology.SquaredDistance(axis[i - 1], axis[i]);
            lengths[i] = lengths[i - 1] + (long)Exact.Root((UInt128)squared);
        }

        return lengths;
    }

    internal int HeightAt(long distanceMm) => ToTenthMm(FineAt(distanceMm));

    /// <summary>
    /// Moves the profile through the pins: what each one is off fades out over the ramp, or up to the next pin.
    /// </summary>
    internal void Pin(IReadOnlyList<ProfilePin> pins, int rampMm)
    {
        var ordered = pins.DistinctBy(pin => pin.DistanceMm).OrderBy(pin => pin.DistanceMm).ToArray();
        var offsets = ordered
            .Select(pin => ((long)pin.HeightTenthMm * GroundSurface.FinePerTenthMm) - FineAt(pin.DistanceMm))
            .ToArray();
        for (var i = 0; i < ordered.Length; i++)
        {
            var at = ordered[i].DistanceMm;
            var before = i == 0 ? rampMm : Math.Min(rampMm, at - ordered[i - 1].DistanceMm);
            var after = i == ordered.Length - 1 ? rampMm : Math.Min(rampMm, ordered[i + 1].DistanceMm - at);
            Fade(at, offsets[i], before, after);
        }
    }

    /// <summary>
    /// Leaves each end of a deck in a ramp that goes no farther than the next pin on its way (rule 9).
    /// </summary>
    /// <param name="decks">The ends of the profile that are those of a deck, at its height.</param>
    /// <param name="pins">The other heights it goes through.</param>
    internal void LeaveDecks(IReadOnlyList<ProfilePin> decks, IReadOnlyList<ProfilePin> pins, int maxRisePpm)
    {
        var starts = decks.OrderBy(deck => deck.DistanceMm)
            .Select(deck => StartOf(deck, pins))
            .ToArray();
        _isRamp = AccessRamp.LayAll(_heights, _distances, starts, maxRisePpm);
    }

    /// <summary>The ramps of the decks it leaves, in order along the axis.</summary>
    internal IReadOnlyList<DeckRamp> DeckRamps()
    {
        var ramps = new List<DeckRamp>();
        for (var i = 0; i < (_isRamp?.Length ?? 0); i++)
        {
            if (!_isRamp![i])
            {
                continue;
            }

            // The foot of a ramp is the sample beside it, which is on the profile.
            var from = Math.Max(0, i - 1);
            while (i < _isRamp.Length && _isRamp[i])
            {
                i++;
            }

            ramps.Add(new(_distances[from], _distances[Math.Min(i, _distances.Length - 1)]));
        }

        return ramps;
    }

    /// <summary>The parts steeper than the limit, and those too far from the ground anywhere across the width, its
    /// ramps left out.</summary>
    internal IEnumerable<ProfileFault> Faults(GroundSurface ground, ProfileLimits limits, int spacingMm)
    {
        var steep = Enumerable.Range(0, _heights.Length - 1).Where(i => IsSteeper(i, limits.MaxRisePpm))
            .Select(i => (From: i, To: i + 1));
        var apart = Enumerable.Range(0, _heights.Length)
            .Where(i => _isRamp?[i] != true && IsApart(ground, i, limits, spacingMm))
            .Select(i => (From: i, To: i));

        return Joined(RoadPlanReasons.SlopeTooSteep, steep).Concat(Joined(RoadPlanReasons.TerrainAdjustment, apart));
    }

    // It goes no farther than the last sample not past the pin, so that the profile still goes through it. The nodes of
    // a plan are never within a sample of each other; the bounds keep one that is refused for it on its way.
    private RampStart StartOf(ProfilePin deck, IReadOnlyList<ProfilePin> pins)
    {
        var last = _distances.Length - 1;
        var height = (long)deck.HeightTenthMm * GroundSurface.FinePerTenthMm;
        if (deck.DistanceMm == 0)
        {
            var ahead = pins.Where(pin => pin.DistanceMm > 0).Select(pin => pin.DistanceMm)
                .DefaultIfEmpty(_distances[last]).Min();

            return new(0, Math.Max(1, Array.FindLastIndex(_distances, distance => distance <= ahead)), height);
        }

        var behind = pins.Where(pin => pin.DistanceMm < deck.DistanceMm).Select(pin => pin.DistanceMm)
            .DefaultIfEmpty(0).Max();

        return new(last, Math.Min(last - 1, Array.FindIndex(_distances, distance => distance >= behind)), height);
    }

    private static int ToTenthMm(long fine) => Exact.ToGrid(Exact.Rounded(fine, GroundSurface.FinePerTenthMm));

    private static long[] Smoothed(long[] raw, int window)
    {
        var smoothed = new long[raw.Length];
        for (var i = 0; i < raw.Length; i++)
        {
            var half = Math.Min(window, Math.Min(i, raw.Length - 1 - i));
            long sum = 0;
            for (var j = i - half; j <= i + half; j++)
            {
                sum += raw[j];
            }

            smoothed[i] = (long)Exact.Rounded(sum, (2 * half) + 1);
        }

        return smoothed;
    }

    private void Fade(long at, long offset, long before, long after)
    {
        for (var i = 0; i < _heights.Length; i++)
        {
            var away = _distances[i] - at;
            var reach = away < 0 ? before : after;
            var left = reach - Math.Abs(away);
            if (away == 0)
            {
                _heights[i] += offset;
            }
            else if (left > 0)
            {
                _heights[i] += (long)Exact.Rounded((Int128)offset * left, reach);
            }
        }
    }

    private long FineAt(long distanceMm)
    {
        var found = Array.BinarySearch(_distances, distanceMm);
        if (found >= 0)
        {
            return _heights[found];
        }

        var next = Math.Clamp(~found, 1, _distances.Length - 1);
        var run = _distances[next] - _distances[next - 1];
        var rise = (Int128)(_heights[next] - _heights[next - 1]) * (distanceMm - _distances[next - 1]);

        return _heights[next - 1] + (long)Exact.Rounded(rise, run);
    }

    // The point of the axis at a distance along it, with the chord it is on.
    private (Mm2 Point, int Chord) PointAt(long distanceMm)
    {
        var chord = ChordAt(distanceMm);

        // An axis of one vertex, of a section left without length, has no chord.
        var next = Math.Min(chord + 1, _axis.Length - 1);
        var (from, to) = (_axis[chord], _axis[next]);
        var run = _lengths[next] - _lengths[chord];
        var along = Math.Min(distanceMm - _lengths[chord], run);
        var x = from.X + (run == 0 ? 0 : (long)Exact.Rounded((Int128)((long)to.X - from.X) * along, run));
        var z = from.Z + (run == 0 ? 0 : (long)Exact.Rounded((Int128)((long)to.Z - from.Z) * along, run));

        return (new((int)x, (int)z), chord);
    }

    // The first chord that does not end short of the distance, or the last one. A binary search: a long curved axis
    // has many chords and every sample asks for one.
    private int ChordAt(long distanceMm)
    {
        var (low, high) = (0, Math.Max(0, _axis.Length - 2));
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (_lengths[middle + 1] < distanceMm)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    private bool IsSteeper(int i, int maxRisePpm) =>
        (Int128)Math.Abs(_heights[i + 1] - _heights[i]) * 1_000_000
            > (Int128)maxRisePpm * GroundSurface.FineOfMm(_distances[i + 1] - _distances[i]);

    // The surface is level across: its height against the ground from one edge to the other.
    private bool IsApart(GroundSurface ground, int i, ProfileLimits limits, int spacingMm)
    {
        var (centre, chord) = PointAt(_distances[i]);
        var (x, z) = ((long)_axis[chord + 1].X - _axis[chord].X, (long)_axis[chord + 1].Z - _axis[chord].Z);
        var length = _lengths[chord + 1] - _lengths[chord];
        var half = limits.WidthMm / 2;
        var sides = length == 0 ? 0 : (half + spacingMm - 1) / spacingMm;
        var allowed = GroundSurface.FineOfMm(limits.MaxAdjustmentMm);
        for (var side = -sides; side <= sides; side++)
        {
            var across = sides == 0 ? 0 : (long)half * side / sides;
            var point = sides == 0
                ? centre
                : new Mm2(
                    (int)(centre.X - (long)Exact.Rounded((Int128)z * across, length)),
                    (int)(centre.Z + (long)Exact.Rounded((Int128)x * across, length)));
            if (Math.Abs(_heights[i] - ground.FineAt(point)) > allowed)
            {
                return true;
            }
        }

        return false;
    }

    private IEnumerable<ProfileFault> Joined(string code, IEnumerable<(int From, int To)> spans)
    {
        var joined = new List<(int From, int To)>();
        foreach (var span in spans)
        {
            if (joined.Count > 0 && span.From <= joined[^1].To + 1)
            {
                joined[^1] = (joined[^1].From, span.To);
            }
            else
            {
                joined.Add(span);
            }
        }

        return joined.Select(span => new ProfileFault(code, _distances[span.From], _distances[span.To]));
    }
}
