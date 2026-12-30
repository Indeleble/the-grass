using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>A stretch of built wall as it is drawn.</summary>
/// <param name="IsMarked">Whether it is marked to be demolished.</param>
public sealed record DrawnWall(ImmutableArray<WallStation> Stations, bool IsMarked);

/// <summary>
/// What is shown of the built walls (story 088d4b): when they are drawn again and with which points, those of
/// <see cref="WallProfile"/> over the same ground as the elevation of the plan.
/// </summary>
public sealed class BuiltWallSight(BuiltWalls walls, TerrainHeightLayout layout, WallGround ground)
{
    // Technical value: the foot goes this far under the lowest centre around it, for the coarser mesh of far ground.
    private const float FootSinkM = 0.25f;

    // A universal unit conversion.
    private const double MillimetresPerMetre = 1_000;

    private readonly BuiltWalls _walls = walls;
    private readonly TerrainHeightLayout _layout = layout;
    private readonly WallGround _ground = ground;

    // The chunks of relief under the walls drawn and around them.
    private readonly HashSet<int> _watched = [];
    private IReadOnlyList<BuiltWallRun> _drawn = [];
    private bool _groundChanged;

    /// <summary>What says which walls are marked; none while the host does not offer demolishing.</summary>
    public WallDemolitionController? Demolition { get; init; }

    /// <summary>Takes a chunk the replica received; it matches <see cref="ViewMirror.ChunkApplied"/>.</summary>
    public void OnChunkApplied(LayerId layer, int chunkIndex) =>
        _groundChanged |= layer == ValleyTerrainFeed.ReliefLayer && _watched.Contains(chunkIndex);

    /// <summary>Asked once a frame.</summary>
    /// <returns>The points of every stretch of wall, none when there is no wall left; null while what is drawn is
    /// still right.</returns>
    public ImmutableArray<DrawnWall>? TakeDrawing()
    {
        if (Demolition is { } demolition)
        {
            _walls.Mark(demolition.Marked);
        }

        var runs = _walls.Runs;
        var newWalls = !ReferenceEquals(runs, _drawn);
        if (!newWalls && !_groundChanged)
        {
            return null;
        }

        if (newWalls)
        {
            Watch(runs);
        }

        (_drawn, _groundChanged) = (runs, false);
        return [.. runs.SelectMany(run => StretchesOf(run).Select(stations => new DrawnWall(stations, run.IsMarked)))];
    }

    private IEnumerable<ImmutableArray<WallStation>> StretchesOf(BuiltWallRun run)
    {
        var line = run.Points.Select(point => new Mm2(ToMillimetres(point.X), ToMillimetres(point.Z))).ToArray();
        var crown = (int)Math.Round((double)run.CrownM * Elevation.UnitsPerMetre);

        return WallProfile.Sample(line, crown, _ground).Select(
            stretch => stretch.Stations.Select(WithItsFootInTheGround).ToImmutableArray());
    }

    // The ground is drawn with triangles between cell centres, which pass under the bilinear height of the profile
    // but never under the lowest centre of their square. Between two stations the wall stays in one square.
    private WallStation WithItsFootInTheGround(WallStation at) =>
        at with { GroundM = MathF.Min(at.GroundM, LowestCentreAround(at.Metres)) - FootSinkM };

    // The centres of the squares that hold the point: on a line of centres, those of both sides.
    private float LowestCentreAround(Vector2 metres)
    {
        var lowest = float.MaxValue;
        var (left, right) = CentresAround(metres.X);
        var (top, bottom) = CentresAround(metres.Y);
        for (var row = top; row <= bottom; row++)
        {
            for (var column = left; column <= right; column++)
            {
                lowest = MathF.Min(lowest, _ground.CellHeightAt(new WorldPoint(CentreM(column), CentreM(row))));
            }
        }

        return lowest;
    }

    private (int First, int Last) CentresAround(float metres)
    {
        var position = (metres / _layout.CellSideMetres) - 0.5f;

        return ((int)MathF.Ceiling(position) - 1, (int)MathF.Floor(position) + 1);
    }

    private float CentreM(int cell) => (cell + 0.5f) * _layout.CellSideMetres;

    private static int ToMillimetres(float metres) => (int)Math.Round(metres * MillimetresPerMetre);

    private void Watch(IReadOnlyList<BuiltWallRun> runs)
    {
        _watched.Clear();
        foreach (var run in runs)
        {
            for (var index = 1; index < run.Points.Length; index++)
            {
                WatchAround(run.Points[index - 1], run.Points[index]);
            }
        }
    }

    // The box of chunks of a piece of line, one chunk wider on every side.
    private void WatchAround(WorldPoint from, WorldPoint to)
    {
        var columns = _layout.WidthCells / _layout.ChunkSideCells;
        var rows = _layout.HeightCells / _layout.ChunkSideCells;
        var (left, right) = ChunksAround(from.X, to.X, columns);
        var (top, bottom) = ChunksAround(from.Z, to.Z, rows);
        for (var row = top; row <= bottom; row++)
        {
            for (var column = left; column <= right; column++)
            {
                _watched.Add((row * columns) + column);
            }
        }
    }

    private (int First, int Last) ChunksAround(float fromM, float toM, int count)
    {
        var sideM = _layout.ChunkSideCells * _layout.CellSideMetres;
        var first = (int)MathF.Floor(MathF.Min(fromM, toM) / sideM) - 1;
        var last = (int)MathF.Floor(MathF.Max(fromM, toM) / sideM) + 1;

        return (Math.Max(first, 0), Math.Min(last, count - 1));
    }
}
