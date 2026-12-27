using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>A point of a wall: where it is in metres, how low it reaches and its crown, in metres.</summary>
public readonly record struct WallStation(Vector2 Metres, float GroundM, float CrownM);

/// <summary>Consecutive points of a wall with no gap; whether the wall there is over its material's height.</summary>
public sealed record WallRun(ImmutableArray<WallStation> Stations, bool IsTooHigh);

/// <summary>The two heights of the ground a wall is drawn against, in metres.</summary>
/// <param name="CellHeightAt">The ground of a cell, asked at its centre: what the simulation builds against.</param>
/// <param name="DrawnHeightAt">The ground as it is seen at a point, where the lower edge is drawn.</param>
public sealed record WallGround(Func<WorldPoint, float> CellHeightAt, Func<WorldPoint, float> DrawnHeightAt);

/// <summary>
/// The elevation of a free wall along its strokes (story 088d3a). As the simulation does (terraforming, rule 9a), the
/// crown and the height of each panel are over the ground of its cell; only the lower edge follows the ground seen.
/// </summary>
public static class WallProfile
{
    // A unit of measure.
    private const float MillimetresPerMetre = 1000f;

    // The drawn ground is bilinear between cell centres: it bends at every half cell, where the cell changes too.
    private const int PieceMm = GridResolve.CellSizeMm / 2;

    /// <returns>The crown of a plan that starts at this point, in units of elevation.</returns>
    public static int CrownOf(Mm2 first, int height, WallGround ground)
    {
        ArgumentNullException.ThrowIfNull(ground);
        return checked(CellGroundOf(first.X, first.Z, ground) + height);
    }

    /// <returns>The wall of all the strokes, with one crown, that of the first point of the first.</returns>
    public static ImmutableArray<WallRun> Of(
        IReadOnlyList<IReadOnlyList<Mm2>> strokes, int height, int maxHeight, WallGround ground)
    {
        ArgumentNullException.ThrowIfNull(strokes);
        if (strokes.FirstOrDefault(stroke => stroke.Count > 0) is not { } drawn)
        {
            return [];
        }

        var crown = CrownOf(drawn[0], height, ground);
        return [.. strokes.SelectMany(stroke => Sample(stroke, crown, ground, maxHeight))];
    }

    /// <returns>The wall of a polyline under a given crown, in units of elevation.</returns>
    public static ImmutableArray<WallRun> Sample(
        IReadOnlyList<Mm2> line, int crown, WallGround ground, int maxHeight = int.MaxValue)
    {
        ArgumentNullException.ThrowIfNull(line);
        ArgumentNullException.ThrowIfNull(ground);
        var runs = new Runs();
        for (var index = 1; index < line.Count; index++)
        {
            var points = SplitAtHalfCells(line[index - 1], line[index]);
            for (var piece = 1; piece < points.Count; piece++)
            {
                AddPanel(runs, (points[piece - 1], points[piece]), new Wall(crown, maxHeight, ground));
            }
        }

        return runs.Close();
    }

    private sealed record Wall(int Crown, int MaxHeight, WallGround Ground);

    private static void AddPanel(Runs runs, (Vector2 From, Vector2 To) ends, Wall wall)
    {
        var (from, to) = ends;
        var middle = (from + to) / 2;
        var cellGround = CellGroundOf((int)MathF.Floor(middle.X), (int)MathF.Floor(middle.Y), wall.Ground);
        var tooHigh = (long)wall.Crown - cellGround > wall.MaxHeight;
        var first = StationAt(from, wall);
        var last = StationAt(to, wall);

        // No wall where the ground of the cell reaches the crown, nor where nothing of a low one would be seen.
        var hidden = !tooHigh && first.GroundM >= first.CrownM && last.GroundM >= last.CrownM;
        if (cellGround >= wall.Crown || hidden)
        {
            runs.Break();
            return;
        }

        runs.Add(first, last, tooHigh);
    }

    // In millimetres, as a point of the plan.
    private static WallStation StationAt(Vector2 millimetres, Wall wall)
    {
        var metres = millimetres / MillimetresPerMetre;
        var crownM = wall.Crown / (float)Elevation.UnitsPerMetre;
        var groundM = wall.Ground.DrawnHeightAt(new WorldPoint(metres.X, metres.Y));
        return new(metres, Math.Min(groundM, crownM), crownM);
    }

    private static int CellGroundOf(int xMm, int zMm, WallGround ground)
    {
        var centre = new WorldPoint(CentreM(xMm), CentreM(zMm));
        return (int)Math.Round((double)ground.CellHeightAt(centre) * Elevation.UnitsPerMetre);
    }

    private static float CentreM(int millimetres) =>
        ((millimetres / GridResolve.CellSizeMm) + 0.5f) * GridResolve.CellSizeMm / MillimetresPerMetre;

    // The ends of the stretch and where it crosses a multiple of half a cell on either axis, in order, in millimetres.
    private static List<Vector2> SplitAtHalfCells(Mm2 from, Mm2 to)
    {
        var cuts = new SortedSet<double> { 0, 1 };
        AddCuts(cuts, from.X, to.X);
        AddCuts(cuts, from.Z, to.Z);

        // In double: a cut on a half cell has to be exactly there.
        Vector2 PointAt(double at) =>
            new((float)(from.X + (((double)to.X - from.X) * at)), (float)(from.Z + (((double)to.Z - from.Z) * at)));

        return from == to ? [] : [.. cuts.Select(PointAt)];
    }

    private static void AddCuts(SortedSet<double> cuts, int from, int to)
    {
        var (low, high) = (Math.Min(from, to), Math.Max(from, to));
        for (var line = ((low / PieceMm) + 1) * PieceMm; line < high; line += PieceMm)
        {
            cuts.Add((line - (double)from) / ((double)to - from));
        }
    }

    // Joins the panels that touch and share their mark.
    private sealed class Runs
    {
        private readonly ImmutableArray<WallRun>.Builder _runs = ImmutableArray.CreateBuilder<WallRun>();
        private readonly List<WallStation> _stations = [];
        private bool _tooHigh;

        public void Add(WallStation first, WallStation last, bool tooHigh)
        {
            if (_stations.Count > 0 && (tooHigh != _tooHigh || _stations[^1].Metres != first.Metres))
            {
                Break();
            }

            if (_stations.Count == 0)
            {
                _stations.Add(first);
                _tooHigh = tooHigh;
            }

            _stations.Add(last);
        }

        public void Break()
        {
            if (_stations.Count > 0)
            {
                _runs.Add(new WallRun([.. _stations], _tooHigh));
                _stations.Clear();
            }
        }

        public ImmutableArray<WallRun> Close()
        {
            Break();
            return _runs.ToImmutable();
        }
    }
}
