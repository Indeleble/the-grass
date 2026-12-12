using System;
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
    private const double WalkM = 0.5;

    // No width or bank that is looked for reaches this far.
    private const double FarthestM = 20;

    /// <summary>How far from a point the cells of a form go on in a direction.</summary>
    public double Run(MapPoint at, Direction direction, ValleyForm form)
    {
        var run = 0.0;
        while (run <= FarthestM && CellAt(direction.From(at, run + (WalkM / 2))) is { } cell && forms[cell] == form)
        {
            run += WalkM;
        }

        return run;
    }

    /// <summary>Whether the bank beyond an edge is the mouth of the connection of the pond (rule 2).</summary>
    public bool IsMouth(MapPoint at, Direction direction, double edge) =>
        IsPond(direction.From(at, edge + (WalkM / 2)))
        || IsPond(direction.From(at, edge + MapTestData.BankFlatWidthM - (WalkM / 2)));

    /// <summary>Whether the first cell beyond an edge is of the connection of the pond.</summary>
    public bool TouchesPond(MapPoint at, Direction direction, double edge) =>
        IsPond(direction.From(at, edge + (WalkM / 2)));

    /// <summary>From the first cell beyond an edge to the one a node spacing further on.</summary>
    public bool IsFlatBank(MapPoint at, Direction direction, double edge, double maxSlopeDeg)
    {
        if (CellAt(direction.From(at, edge + (WalkM / 2))) is not { } near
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

    public int? CellAt(MapPoint at)
    {
        var (column, row) = ((int)Math.Floor(at.X / CellM), (int)Math.Floor(at.Z / CellM));
        return column < 0 || row < 0 || column >= sideCells || row >= sideCells ? null : (row * sideCells) + column;
    }

    private bool IsPond(MapPoint at) => CellAt(at) is { } cell && forms[cell] == ValleyForm.PondConnection;

    private MapPoint CentreOf(int cell) =>
        new(((cell % sideCells) + 0.5) * CellM, ((cell / sideCells) + 0.5) * CellM);
}
