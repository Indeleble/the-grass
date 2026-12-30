using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>A stretch of built wall to draw: a polyline in metres with one crown.</summary>
public sealed record BuiltWallRun(ImmutableArray<WorldPoint> Points, float CrownM, bool IsMarked = false);

/// <summary>The built walls of the latest publication, as runs along the lines drawn for them.</summary>
public sealed class BuiltWalls(TerrainHeightLayout layout)
{
    // A universal unit conversion.
    private const float MillimetresPerMetre = 1_000f;

    private readonly TerrainHeightLayout _layout = layout;
    private ImmutableArray<StandingWall> _walls = [];
    private BuiltWallRun[] _runs = [];
    private IReadOnlyList<WallId> _marked = [];

    /// <summary>The same object for as long as the walls do not change.</summary>
    public IReadOnlyList<BuiltWallRun> Runs => _runs;

    /// <summary>Takes the walls of a publication; one without earthworks says nothing about them.</summary>
    public void Apply(StepPublication publication)
    {
        ArgumentNullException.ThrowIfNull(publication);
        var earthworks = publication.Shared<PublishedEarthworks>();
        if (earthworks.Length > 0)
        {
            Take(earthworks[^1].Walls);
        }
    }

    /// <summary>Tells apart the runs of these walls.</summary>
    public void Mark(IReadOnlyList<WallId> marked)
    {
        ArgumentNullException.ThrowIfNull(marked);

        // Asked every frame: the same list is not compared again.
        if (ReferenceEquals(marked, _marked))
        {
            return;
        }

        var unchanged = marked.SequenceEqual(_marked);
        _marked = marked;
        if (!unchanged)
        {
            Rebuild();
        }
    }

    public void Take(ImmutableArray<StandingWall> walls)
    {
        // The earthworks are published anew when a stockpile changes too, with the same walls.
        if (walls == _walls)
        {
            return;
        }

        var unchanged = walls.AsSpan().SequenceEqual(_walls.AsSpan());

        // Keeping the newest array lets the next publication that shares it skip the comparison.
        _walls = walls;
        if (unchanged)
        {
            return;
        }

        Rebuild();
    }

    private void Rebuild() =>
        _runs = [.. _walls.GroupBy(wall => (wall.Order, wall.Crown, IsMarked: _marked.Contains(wall.Wall)))
            .SelectMany(group => RunsOf(group, group.Key.IsMarked))];

    // The sections of one order with one crown, marked or not alike.
    private IEnumerable<BuiltWallRun> RunsOf(IEnumerable<StandingWall> sections, bool isMarked)
    {
        var all = sections.ToArray();
        var crownM = all[0].Crown.Units / (float)Elevation.UnitsPerMetre;
        var drawn = all.Where(wall => wall.Line is not null).Select(wall => wall.Line!.Value).ToArray();

        return new Chains(drawn).All()
            .Select(chain => chain.Select(InMetres).ToImmutableArray())
            .Concat(all.Where(wall => wall.Line is null).Select(AcrossItsCell))
            .Select(points => new BuiltWallRun(points, crownM, isMarked));
    }

    private static WorldPoint InMetres(Mm2 point) =>
        new(point.X / MillimetresPerMetre, point.Z / MillimetresPerMetre);

    // A section saved before the lines were kept: through the centre of its cell, along its face.
    private ImmutableArray<WorldPoint> AcrossItsCell(StandingWall wall)
    {
        var side = _layout.CellSideMetres;
        var x = ((wall.Cell.Value % _layout.WidthCells) + 0.5f) * side;
        var z = ((wall.Cell.Value / _layout.WidthCells) + 0.5f) * side;
        var (dx, dz) = StepGeometry.Offset(wall.Facing);
        var half = StepGeometry.LengthMm(wall.Facing) / MillimetresPerMetre / 2f / MathF.Sqrt((dx * dx) + (dz * dz));

        return [new(x + (dz * half), z - (dx * half)), new(x - (dz * half), z + (dx * half))];
    }

    // Joins the pieces that share an end into polylines; a fork or a loose end closes one.
    private sealed class Chains
    {
        private readonly WallStretch[] _pieces;
        private readonly Dictionary<Mm2, List<int>> _meeting = [];
        private readonly bool[] _used;

        public Chains(WallStretch[] pieces)
        {
            _pieces = pieces;
            _used = new bool[pieces.Length];
            for (var piece = 0; piece < pieces.Length; piece++)
            {
                Meet(pieces[piece].From, piece);
                Meet(pieces[piece].To, piece);
            }
        }

        // In the order of the pieces, never that of the dictionary.
        public IEnumerable<IReadOnlyList<Mm2>> All()
        {
            for (var piece = 0; piece < _pieces.Length; piece++)
            {
                var (from, to) = _pieces[piece];
                if (!_used[piece] && _meeting[from].Count != 2)
                {
                    yield return Walk(piece, from);
                }

                if (!_used[piece] && _meeting[to].Count != 2)
                {
                    yield return Walk(piece, to);
                }
            }

            // What is left are closed walls, with no end to start at.
            for (var piece = 0; piece < _pieces.Length; piece++)
            {
                if (!_used[piece])
                {
                    yield return Walk(piece, _pieces[piece].From);
                }
            }
        }

        private void Meet(Mm2 end, int piece)
        {
            if (!_meeting.TryGetValue(end, out var here))
            {
                _meeting.Add(end, here = []);
            }

            here.Add(piece);
        }

        private List<Mm2> Walk(int piece, Mm2 start)
        {
            List<Mm2> points = [start];
            while (!_used[piece])
            {
                _used[piece] = true;
                var (from, to) = _pieces[piece];
                var end = points[^1] == from ? to : from;
                points.Add(end);
                var here = _meeting[end];
                if (here.Count != 2)
                {
                    break;
                }

                piece = here[0] == piece ? here[1] : here[0];
            }

            return points;
        }
    }
}
