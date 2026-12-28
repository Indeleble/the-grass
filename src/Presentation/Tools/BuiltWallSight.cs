using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// What is shown of the built walls (story 088d4b): when they are drawn again and with which points, those of
/// <see cref="WallProfile"/> over the same ground as the elevation of the plan.
/// </summary>
public sealed class BuiltWallSight(BuiltWalls walls, TerrainHeightLayout layout, WallGround ground)
{
    // Technical value: the foot goes this far into the ground, which bends between two points of the profile.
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

    /// <summary>Takes a chunk the replica received; it matches <see cref="ViewMirror.ChunkApplied"/>.</summary>
    public void OnChunkApplied(LayerId layer, int chunkIndex) =>
        _groundChanged |= layer == ValleyTerrainFeed.ReliefLayer && _watched.Contains(chunkIndex);

    /// <summary>Asked once a frame.</summary>
    /// <returns>The points of every stretch of wall, none when there is no wall left; null while what is drawn is
    /// still right.</returns>
    public ImmutableArray<ImmutableArray<WallStation>>? TakeDrawing()
    {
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
        return [.. runs.SelectMany(StretchesOf)];
    }

    private IEnumerable<ImmutableArray<WallStation>> StretchesOf(BuiltWallRun run)
    {
        var line = run.Points.Select(point => new Mm2(ToMillimetres(point.X), ToMillimetres(point.Z))).ToArray();
        var crown = (int)Math.Round((double)run.CrownM * Elevation.UnitsPerMetre);

        return WallProfile.Sample(line, crown, _ground).Select(
            stretch => stretch.Stations.Select(at => at with { GroundM = at.GroundM - FootSinkM }).ToImmutableArray());
    }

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
