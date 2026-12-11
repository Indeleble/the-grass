using System;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Time;

namespace TheGrass.Presentation.View;

/// <summary>What the view shows between two steps, as pure functions of what was published (ADR-0010 D7).</summary>
public static class StepInterpolation
{
    // Universal unit conversions: the publication is in millimetres and milliseconds.
    private const float MillimetresPerMetre = 1_000f;
    private const int MillisecondsPerSecond = 1_000;

    /// <summary>
    /// Where the settler of <paramref name="row"/> is <paramref name="fraction"/> of the way through the step, on the
    /// path it published; where it ends up if it jumps or the publication has merged steps. Throws
    /// <see cref="ArgumentException"/> if the fraction is not a number; outside 0 to 1 it is held inside.
    /// </summary>
    public static WorldPoint ColonistPosition(
        StepPublication current, int row, double fraction, int worldStepSeconds)
    {
        var held = Held(fraction);
        var colonist = current.Colonists[row];
        var path = current.PathVertices.Slice(colonist.PathStart, colonist.PathCount);
        if ((colonist.Flags & ColonistFrameFlags.Jump) != 0 || current.FirstStep < current.Step)
        {
            return PointOf(path[^1]);
        }

        return PointAt(path, held * worldStepSeconds * MillisecondsPerSecond);
    }

    /// <summary>
    /// The date and hour <paramref name="fraction"/> of the way from the step of <paramref name="previous"/> to that
    /// of <paramref name="current"/>; those of <paramref name="current"/> unless it is the very next step and has no
    /// merged ones. The fraction is taken as in <see cref="ColonistPosition"/>.
    /// </summary>
    public static CalendarPhase Calendar(StepPublication previous, StepPublication current, double fraction)
    {
        var held = Held(fraction);
        var end = current.Date;
        if (previous.Step != current.Step - 1 || current.FirstStep < current.Step)
        {
            return PhaseOf(end, end.SecondOfDay);
        }

        var start = previous.Date;

        // A step is far shorter than a day, so it crosses midnight at most once.
        var length = end.SecondOfDay - start.SecondOfDay;
        length += length < 0 ? CalendarPhase.SecondsPerDay : 0;
        var second = start.SecondOfDay + (held * length);
        return second < CalendarPhase.SecondsPerDay
            ? PhaseOf(start, second)
            : PhaseOf(end, second - CalendarPhase.SecondsPerDay);
    }

    private static CalendarPhase PhaseOf(WorldDate date, double secondOfDay) =>
        new(date.Year, date.Season, date.Day, secondOfDay);

    private static double Held(double fraction) =>
        double.IsNaN(fraction)
            ? throw new ArgumentException("The fraction of the stretch is not a number.", nameof(fraction))
            : Math.Clamp(fraction, 0, 1);

    private static WorldPoint PointAt(ReadOnlySpan<PathVertex> path, double instantMs)
    {
        var next = 0;
        while (next < path.Length && path[next].InstantMs <= instantMs)
        {
            next++;
        }

        if (next == 0 || next == path.Length)
        {
            return PointOf(path[next == 0 ? 0 : ^1]);
        }

        var from = path[next - 1];
        var to = path[next];
        var done = (float)((instantMs - from.InstantMs) / (to.InstantMs - from.InstantMs));
        var start = PointOf(from);
        var end = PointOf(to);

        // From plus difference, not 'float.Lerp': a coordinate that does not change stays exact.
        return new WorldPoint(start.X + ((end.X - start.X) * done), start.Z + ((end.Z - start.Z) * done));
    }

    private static WorldPoint PointOf(in PathVertex vertex) =>
        new(vertex.X / MillimetresPerMetre, vertex.Z / MillimetresPerMetre);
}
