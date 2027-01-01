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
        var panels = PanelsOf(line);
        var owned = panels.SelectMany(panel => CellsAt((panel.From + panel.To) / 2)).ToHashSet();
        var runs = new Runs();
        foreach (var (from, to) in panels)
        {
            // Besides its own cells, those a panel only touches at an end and no other panel shows.
            var cells = CellsAt((from + to) / 2)
                .Concat(CellsAt(from).Concat(CellsAt(to)).Where(cell => !owned.Contains(cell)));
            var cellGround = cells.Min(cell => GroundOf(cell, ground));
            AddPanel(runs, (from, to), cellGround, new Wall(crown, maxHeight, ground));
        }

        return runs.Close();
    }

    private sealed record Wall(int Crown, int MaxHeight, WallGround Ground);

    // The pieces of a polyline between two half cells, in millimetres.
    private static List<(Vector2 From, Vector2 To)> PanelsOf(IReadOnlyList<Mm2> line)
    {
        List<(Vector2 From, Vector2 To)> panels = [];
        for (var index = 1; index < line.Count; index++)
        {
            var points = SplitAtHalfCells(line[index - 1], line[index]);
            panels.AddRange(points.Zip(points.Skip(1)).Where(panel => panel.First != panel.Second));
        }

        return panels;
    }

    private static void AddPanel(Runs runs, (Vector2 From, Vector2 To) ends, int cellGround, Wall wall)
    {
        var tooHigh = (long)wall.Crown - cellGround > wall.MaxHeight;
        var first = StationAt(ends.From, wall);
        var last = StationAt(ends.To, wall);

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

    private static int CellGroundOf(int xMm, int zMm, WallGround ground) =>
        GroundOf((xMm / GridResolve.CellSizeMm, zMm / GridResolve.CellSizeMm), ground);

    private static int GroundOf((int X, int Z) cell, WallGround ground)
    {
        var centre = new WorldPoint(CentreM(cell.X), CentreM(cell.Z));
        return (int)Math.Round((double)ground.CellHeightAt(centre) * Elevation.UnitsPerMetre);
    }

    private static float CentreM(int cell) => (cell + 0.5f) * GridResolve.CellSizeMm / MillimetresPerMetre;

    // The cells whose closed square holds a point, as the simulation takes them (ADR-0016 D5): both sides of an edge.
    private static IEnumerable<(int X, int Z)> CellsAt(Vector2 millimetres) =>
        CellsAlong(millimetres.X).SelectMany(x => CellsAlong(millimetres.Y).Select(z => (x, z)));

    private static IEnumerable<int> CellsAlong(float millimetres)
    {
        var cell = (int)MathF.Floor(millimetres / GridResolve.CellSizeMm);
        if (cell * GridResolve.CellSizeMm == millimetres)
        {
            yield return cell - 1;
        }

        yield return cell;
    }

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
