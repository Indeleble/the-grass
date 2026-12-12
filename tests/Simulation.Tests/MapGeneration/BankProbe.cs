using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.MapGeneration;

namespace TheGrass.Simulation.Tests.MapGeneration;

/// <summary>A direction on the map, of length one.</summary>
internal readonly record struct Direction(double X, double Z)
{
    public Direction Reverse() => new(-X, -Z);

    public MapPoint From(MapPoint at, double distance) => new(at.X + (X * distance), at.Z + (Z * distance));
}

/// <summary>
/// The one reading of widths and banks over the cells of a map (CA-12c and CA-12d), shared by the guarantees over the
/// seeds and by the tests of the static water map.
/// </summary>
internal sealed class BankProbe(ValleyForm[] forms, int[] heights, int sideCells)
{
    private const double CellM = 2;
    private const double UnitsPerMetre = 10_000;
    private const double StepM = 0.5;

    // Rounding of the arithmetic of a ray: a border between cells belongs to the one beyond it.
    private const double BorderM = 1e-6;

    // No width or bank that is looked for reaches this far.
    private const double FarthestM = 20;

    /// <summary>
    /// How far from a point the cells of a form go on in a direction: to the border of the first cell of another
    /// form, and not in steps, which would measure up to a step more than there is.
    /// </summary>
    public double Run(MapPoint at, Direction direction, ValleyForm form)
    {
        foreach (var (cell, entry) in Along(at, direction))
        {
            if (entry > FarthestM || cell is not { } found || forms[found] != form)
            {
                return entry;
            }
        }

        return FarthestM;
    }

    /// <summary>
    /// The width of a wadi on one side, counted in half metres as CA-12c has always counted it. Measured to the
    /// exact border some wadis come out up to 0.12 m over the maximum and its cell of tolerance: a matter for the
    /// generator or for the criterion, not to be settled here.
    /// </summary>
    public double SteppedRun(MapPoint at, Direction direction, ValleyForm form)
    {
        var run = 0.0;
        while (run <= FarthestM && CellAt(direction.From(at, run + (StepM / 2))) is { } cell && forms[cell] == form)
        {
            run += StepM;
        }

        return run;
    }

    /// <summary>
    /// Whether the bank beyond an edge is the mouth of the connection of the pond (rule 2): there is a cell of the
    /// connection anywhere on the way from the edge to a node spacing further on.
    /// </summary>
    public bool IsMouth(MapPoint at, Direction direction, double edge) =>
        Along(at, direction)
            .TakeWhile(step => step.Entry <= edge + MapTestData.BankFlatWidthM + BorderM)
            .Any(step => step.Entry >= edge - BorderM && step.Cell is { } cell && forms[cell] == ValleyForm.PondConnection);

    /// <summary>Whether the first cell beyond an edge is of the connection of the pond.</summary>
    public bool TouchesPond(MapPoint at, Direction direction, double edge) =>
        CellAt(direction.From(at, edge + BorderM)) is { } cell && forms[cell] == ValleyForm.PondConnection;

    /// <summary>From the first cell beyond an edge to the one a node spacing further on.</summary>
    public bool IsFlatBank(MapPoint at, Direction direction, double edge, double maxSlopeDeg)
    {
        if (CellAt(direction.From(at, edge + BorderM)) is not { } near
            || CellAt(direction.From(at, edge + MapTestData.BankFlatWidthM)) is not { } far || near == far)
        {
            return true;
        }

        var rise = Math.Abs(heights[far] - heights[near]) / UnitsPerMetre;
        return rise <= CentreOf(near).DistanceTo(CentreOf(far)) * Math.Tan(maxSlopeDeg * Math.PI / 180);
    }

    /// <summary>A bank that breaks CA-12d (1): not flat and not the mouth of the pond.</summary>
    public bool IsSteepBank(MapPoint at, Direction direction, double edge, double maxSlopeDeg) =>
        !IsMouth(at, direction, edge) && !IsFlatBank(at, direction, edge, maxSlopeDeg);

    public int? CellAt(MapPoint at) => CellOf(IndexOf(at.X), IndexOf(at.Z));

    private static int IndexOf(double coordinate) => (int)Math.Floor(coordinate / CellM);

    private int? CellOf(int column, int row) =>
        column < 0 || row < 0 || column >= sideCells || row >= sideCells ? null : (row * sideCells) + column;

    // The cells a ray goes through, each with the distance at which it enters it; endless, the caller stops it.
    private IEnumerable<(int? Cell, double Entry)> Along(MapPoint at, Direction direction)
    {
        var (column, row, entry) = (IndexOf(at.X), IndexOf(at.Z), 0.0);
        var nextX = ToBorder(at.X, direction.X, column);
        var nextZ = ToBorder(at.Z, direction.Z, row);
        while (true)
        {
            yield return (CellOf(column, row), entry);
            if (nextX <= nextZ)
            {
                (entry, column) = (nextX, column + Math.Sign(direction.X));
                nextX += CellM / Math.Abs(direction.X);
            }
            else
            {
                (entry, row) = (nextZ, row + Math.Sign(direction.Z));
                nextZ += CellM / Math.Abs(direction.Z);
            }
        }
    }

    private static double ToBorder(double coordinate, double direction, int index) =>
        direction == 0 ? double.PositiveInfinity : (((index + (direction > 0 ? 1 : 0)) * CellM) - coordinate) / direction;

    private MapPoint CentreOf(int cell) =>
        new(((cell % sideCells) + 0.5) * CellM, ((cell / sideCells) + 0.5) * CellM);
}
