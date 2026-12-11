using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>The starting point (rule 3): a cell of the first terrace on the outer bank of the start curve.</summary>
/// <param name="OutcropSite">The place of the start outcrop, on the nearest hillside; its volume is 013.</param>
internal sealed record StartPoint(int Column, int Row, MapPoint Centre, MapPoint OutcropSite)
{
    private const double CellM = GridResolve.CellSizeMm / 1000.0;

    // Technical: how far from the ideal point cells are looked at, enough to hold the nearest valid one.
    private const int SearchCells = 10;

    /// <summary>The candidate nearest to the map centre; ties by row and then by column.</summary>
    public static (int Column, int Row) Nearest(IEnumerable<(int Column, int Row)> candidates, int sideCells) =>
        candidates.MinBy(cell => (SquaredToCentre(cell, sideCells), cell.Row, cell.Column));

    public static StartPoint Find(ValleyAxis axis, ValleyProfile profile, MapGenerationData data)
    {
        var (column, row) = Cell(axis, profile, data);
        var centre = new MapPoint((column + 0.5) * CellM, (row + 0.5) * CellM);
        return new StartPoint(column, row, centre, Outcrop(axis, profile, data, centre));
    }

    // In half cells from the map centre, so that equal distances compare as equal integers.
    private static long SquaredToCentre((int Column, int Row) cell, int sideCells)
    {
        long x = (2 * cell.Column) + 1 - sideCells;
        long z = (2 * cell.Row) + 1 - sideCells;
        return (x * x) + (z * z);
    }

    private static Projection Project(ValleyAxis axis, MapPoint point) =>
        new ValleyProjection(axis.Line).Over(point, 0).Of(point);

    // The flat and its blend fit in the first terrace. The limits are tried on the centre of the cell itself, so
    // snapping to the grid cannot take the disc out of the terrace (the margin of ADR-0009 D4).
    private static (int Column, int Row) Cell(ValleyAxis axis, ValleyProfile profile, MapGenerationData data)
    {
        var apex = axis.ApexAbscissa;
        var fit = data.Start.StartFlatRadiusM + data.Start.FinishingBlendWidthM;
        var width = data.Valley.TerraceWidthM;

        // The scarps move out away from the vertex, so each slice of the disc has its own limits.
        double Least(double away) => Slices(fit)
            .Max(s => profile.FirstScarpTop(apex + away + s.Along) + s.Across);
        double Most(double away) => Slices(fit)
            .Min(s => profile.FirstScarpTop(apex + Math.Max(away - s.Along, 0)) + width - s.Across);

        var side = ChunkRelief.SideCellsOf(data);
        var middle = new MapPoint(side * CellM / 2, side * CellM / 2);
        var seen = Project(axis, middle);
        var outward = seen.Positive == profile.OuterIsPositive ? seen.Distance : -seen.Distance;

        // With the least terrace of the data there is no cell to spare: the middle of the terrace is taken.
        var (low, high) = (Least(0), Most(0));
        var ideal = low <= high ? Math.Clamp(outward, low, high) : (low + high) / 2;
        var anchor = axis.PointAt(apex, profile.OuterIsPositive ? ideal : -ideal);
        var (column, row) = ((int)(anchor.X / CellM), (int)(anchor.Z / CellM));

        var window = new ValleyProjection(axis.Line).Over(anchor, 2 * SearchCells * CellM);
        var fitting = new List<(int Column, int Row)>();
        for (var r = row - SearchCells; r <= row + SearchCells; r++)
        {
            for (var c = column - SearchCells; c <= column + SearchCells; c++)
            {
                var at = window.Of(new MapPoint((c + 0.5) * CellM, (r + 0.5) * CellM));
                var away = Math.Abs(at.Abscissa - apex);
                if (at.Positive == profile.OuterIsPositive && at.Distance >= Least(away) && at.Distance <= Most(away))
                {
                    fitting.Add((c, r));
                }
            }
        }

        return fitting.Count > 0 ? Nearest(fitting, side) : (column, row);
    }

    // A disc, cut in slices: how far along the axis each one is and how far it reaches across it.
    private static IEnumerable<(double Along, double Across)> Slices(double radius)
    {
        for (var along = 0.0; along < radius; along += CellM)
        {
            yield return (along, DetMath.Sqrt((radius * radius) - (along * along)));
        }

        yield return (radius, 0);
    }

    // The middle of the nearest hillside, or nearer if the distance of the data asks for it.
    private static MapPoint Outcrop(ValleyAxis axis, ValleyProfile profile, MapGenerationData data, MapPoint start)
    {
        var at = Project(axis, start);
        var foot = profile.HillsideStart(at.Abscissa);
        var reach = at.Distance + data.Outcrops.MaxOutcropToStartDistanceM - (2 * CellM);
        var distance = Math.Max(Math.Min(foot + (data.Valley.MinHillsideWidthM / 2), reach), foot + CellM);
        return axis.PointAt(at.Abscissa, profile.OuterIsPositive ? distance : -distance);
    }
}
