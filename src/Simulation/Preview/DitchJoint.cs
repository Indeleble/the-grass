using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Preview;

/// <summary>The bed a ditch born from a cut must not be above where it touches the one that was cut (rule 32): unlike a
/// joint, it may be below.</summary>
/// <param name="Place">The place of its first face there: the bed only falls, so the others are no higher.</param>
/// <param name="IsJoint">Whether it carries on from that ditch: an end that is no mouth, with no water between them.
/// </param>
internal readonly record struct DitchCeiling(int Place, int Bed, bool IsJoint);

/// <summary>The beds of the ditches a trace carries on from, at its start and at its end (rule 3): none where an end
/// continues nothing.</summary>
internal readonly record struct DitchJoint(int? StartBed, int? EndBed)
{
    /// <summary>The end it is on, if it is on one, has no joint of its own.</summary>
    public DitchCeiling? Ceiling { get; init; }

    public bool Continues => StartBed is not null || EndBed is not null || Ceiling is { IsJoint: true };

    /// <summary>Whether another ditch may fix its bed, also across the water.</summary>
    public bool IsFixedByAnother => Continues || Ceiling is not null;

    /// <summary>The bed its first face has to have so that it meets a joint without a step; null if there is nothing to
    /// match. The high side, which is the start, goes first.</summary>
    /// <param name="run">The survey of the ditch with no fixed bed.</param>
    public int? FirstBedOf(DitchSurveyResult run, Ratio slope, int minIntakeUnits)
    {
        var grounds = run.RunGrounds;
        if (StartBed is { } start && grounds[0].Units - start >= minIntakeUnits)
        {
            return start;
        }

        return EndBed is { } end ? FirstBedToBring(run.Levels.Count - 1, end, run, slope) : null;
    }

    /// <summary>The bed its first face has to have to come down to the ceiling; null if it is not above it.</summary>
    /// <param name="run">The survey of the ditch as it would be built.</param>
    public int? FirstBedUnderTheCeiling(DitchSurveyResult run, Ratio slope) =>
        Ceiling is var (place, bed, _) ? FirstBedToBring(place, bed, run, slope) : null;

    // The bed only falls, so a face is met by coming down from the start, by the fall on the way. Null if it is not
    // above that bed.
    private static int? FirstBedToBring(int place, int bed, DitchSurveyResult run, Ratio slope)
    {
        if (!IsAbove(run.Levels, place, bed))
        {
            return null;
        }

        var fall = run.Chain!.Faces.Skip(1).Take(place).Sum(face => (long)DitchBed.DropOf(slope, face.LengthMm));

        return checked((int)(bed + fall));
    }

    // False with no levels, as in a ditch that is refused.
    private static bool IsAbove(IReadOnlyList<DitchBedLevel> levels, int place, int bed) =>
        levels.Count > 0 && levels[place].Bed.Units > bed;

    private bool IsAboveTheCeiling(IReadOnlyList<DitchBedLevel> levels) =>
        Ceiling is var (place, bed, _) && IsAbove(levels, place, bed);

    /// <summary>Whether a ditch that can be told is left with a step at one of its joints.</summary>
    public bool IsMissedBy(IReadOnlyList<DitchBedLevel> levels) =>
        IsAboveTheCeiling(levels)
        || (levels.Count > 0
            && ((StartBed is { } start && levels[0].Bed.Units != start)
                || (EndBed is { } end && levels[^1].Bed.Units != end)));
}

/// <summary>Where the traces of a plan carry on from another ditch: one of the capture or an earlier one of the plan.
/// </summary>
internal sealed class DitchJoints(
    IContentTable<DitchType> types, WorldCapture capture, DitchHoles holes)
{
    // Only looked up, never walked.
    private readonly Dictionary<FaceIndex, int> _planned = [];

    /// <summary>The faces of a ditch of the plan that can be built, for the later ones.</summary>
    public void Plan(IEnumerable<DitchBedLevel> levels)
    {
        foreach (var level in levels)
        {
            _planned[level.Face] = level.Bed.Units;
        }
    }

    public DitchJoint Of(DitchTrace trace)
    {
        if (holes.ChainOf(trace.Stroke) is not (_, var cells))
        {
            return default;
        }

        var joint = new DitchJoint(
            trace.Profile.OpensAtStart ? null : BedAtTip(cells[0]),
            trace.Profile.OpensAtEnd ? null : BedAtTip(cells[^1]));

        return trace.Limit is { } limit && cells.Count > 1 ? UnderTheLimit(joint, trace, cells, limit) : joint;
    }

    /// <summary>The highest bed the ditch of some part of a trace may have at a point it shares with the one that was
    /// cut: the lowest that one has in the cell of the point. Where it does not get to that cell, as with the point
    /// further into the water, that of its end nearest to it. Null if the cut one has no bed to tell.</summary>
    /// <param name="cut">The ditches of the one that was cut.</param>
    public DitchBedLimit? LimitAt(Mm2 point, IReadOnlyList<DitchTracePreview> cut)
    {
        FaceIndex[] around = CellAt(point) is { } cell ? [.. FacesOf(cell)] : [];
        int[] there =
        [
            .. cut.SelectMany(ditch => ditch.Levels).Where(level => around.Contains(level.Face))
                .Select(level => level.Bed.Units),
        ];
        if (there.Length > 0)
        {
            return new(point, there.Min());
        }

        var tips = cut.Where(ditch => !ditch.Levels.IsEmpty)
            .SelectMany(ditch => new[]
            {
                (At: ditch.Stroke.Points[0].Position, Bed: ditch.Levels[0].Bed.Units),
                (At: ditch.Stroke.Points[^1].Position, Bed: ditch.Levels[^1].Bed.Units),
            })
            .ToArray();

        return tips.Length == 0 ? null : new(point, tips.MinBy(tip => SquaredDistance(tip.At, point)).Bed);
    }

    /// <summary>Whether a stroke goes through the cell of a point.</summary>
    public bool GoesBy(Stroke stroke, Mm2 point) =>
        CellAt(point) is { } cell && holes.ChainOf(stroke) is (_, var cells) && cells.Contains(cell);

    private static long SquaredDistance(Mm2 from, Mm2 to)
    {
        long x = to.X - from.X;
        long z = to.Z - from.Z;

        return (x * x) + (z * z);
    }

    /// <summary>From a point to the nearer end of a stroke.</summary>
    public static long SquaredDistanceToTips(Stroke stroke, Mm2 point) => long.Min(
        SquaredDistance(stroke.Points[0].Position, point), SquaredDistance(stroke.Points[^1].Position, point));

    private DitchJoint UnderTheLimit(DitchJoint joint, DitchTrace trace, List<CellIndex> cells, DitchBedLimit limit)
    {
        var at = PlaceOf(limit.At, cells, trace.Stroke);
        var (isStart, isEnd) = (at == 0, at == cells.Count - 1);
        var isMouth = holes.Contains(cells[at]) || (isStart ? trace.Profile.OpensAtStart : trace.Profile.OpensAtEnd);

        return new(isStart ? null : joint.StartBed, isEnd ? null : joint.EndBed)
        {
            Ceiling = new(int.Max(at - 1, 0), limit.BedUnits, (isStart || isEnd) && !isMouth),
        };
    }

    // That of the cell of the point in the run of a ditch, or of the end nearest to it if the run does not go by it.
    private int PlaceOf(Mm2 point, List<CellIndex> cells, Stroke stroke)
    {
        if (CellAt(point) is { } cell && cells.IndexOf(cell) is var place and >= 0)
        {
            return place;
        }

        var isNearerToTheStart = SquaredDistance(stroke.Points[0].Position, point)
            <= SquaredDistance(stroke.Points[^1].Position, point);

        return isNearerToTheStart ? 0 : cells.Count - 1;
    }

    // Null off the map, where no ditch is told.
    private CellIndex? CellAt(Mm2 point)
    {
        var (x, z) = (point.X / GridResolve.CellSizeMm, point.Z / GridResolve.CellSizeMm);

        return point.X >= 0 && point.Z >= 0 && x < capture.Shape.WidthCells && z < capture.Shape.HeightCells
            ? capture.Shape.IndexOf(new GridCell(x, z))
            : null;
    }

    public int MinIntakeUnitsOf(int typeId) => types.Get(typeId).MinIntakeDepthUnits;

    // A tip of a ditch is a cell with one face with canal; with more it is halfway along one, or a union. In a hole it
    // is a mouth.
    private int? BedAtTip(CellIndex cell)
    {
        if (holes.Contains(cell))
        {
            return null;
        }

        int[] beds = [.. FacesOf(cell).Select(BedOf).OfType<int>()];

        return beds is [var only] ? only : null;
    }

    private int? BedOf(FaceIndex face) =>
        capture.TryGetCanal(face, out var canal) ? canal.BedElevationUnits
        : _planned.TryGetValue(face, out var bed) ? bed
        : null;

    private IEnumerable<FaceIndex> FacesOf(CellIndex cell)
    {
        var at = capture.Shape.CellAt(cell);
        yield return capture.Shape.EastFace(cell);
        yield return capture.Shape.SouthFace(cell);
        if (at.X > 0)
        {
            yield return capture.Shape.EastFace(new CellIndex(cell.Value - 1));
        }

        if (at.Z > 0)
        {
            yield return capture.Shape.SouthFace(new CellIndex(cell.Value - capture.Shape.WidthCells));
        }
    }
}
