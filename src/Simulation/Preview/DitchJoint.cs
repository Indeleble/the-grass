using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Preview;

/// <summary>The beds of the ditches a trace carries on from, at its start and at its end (rule 3): none where an end
/// continues nothing.</summary>
internal readonly record struct DitchJoint(int? StartBed, int? EndBed)
{
    public bool Continues => StartBed is not null || EndBed is not null;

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

        // The bed only falls, so its low end is met by coming down from the start, by the fall on the way.
        if (EndBed is not { } end || run.Levels.Count == 0 || run.Levels[^1].Bed.Units <= end)
        {
            return null;
        }

        var fall = run.Chain!.Faces.Skip(1).Sum(face => (long)DitchBed.DropOf(slope, face.LengthMm));

        return checked((int)(end + fall));
    }

    /// <summary>Whether a ditch that can be told is left with a step at one of its joints.</summary>
    public bool IsMissedBy(IReadOnlyList<DitchBedLevel> levels) =>
        levels.Count > 0
        && ((StartBed is { } start && levels[0].Bed.Units != start)
            || (EndBed is { } end && levels[^1].Bed.Units != end));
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

    public DitchJoint Of(DitchTrace trace) =>
        holes.ChainOf(trace.Stroke) is (_, var cells)
            ? new(
                trace.Profile.OpensAtStart ? null : BedAtTip(cells[0]),
                trace.Profile.OpensAtEnd ? null : BedAtTip(cells[^1]))
            : default;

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
