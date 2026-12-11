using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>
/// Where a point is relative to a line: how far, how far along it, and on which side (positive on the one of
/// <see cref="ValleyAxis.PointAt(double, double)"/>).
/// </summary>
internal readonly record struct Projection(double Distance, double Abscissa, bool Positive);

/// <summary>
/// Exact projection on a polyline (ADR-0009 D1). The line is split into blocks of segments, each bounded by its
/// chord: a block whose chord is too far cannot hold the nearest segment, so it is not looked into.
/// </summary>
internal sealed class ValleyProjection
{
    // Technical: only the speed depends on it.
    private const int BlockSegments = 32;

    private readonly Polyline _line;
    private readonly Block[] _blocks;

    public ValleyProjection(Polyline line)
    {
        _line = line;
        _blocks = new Block[(line.Count - 2 + BlockSegments) / BlockSegments];
        for (var i = 0; i < _blocks.Length; i++)
        {
            var first = i * BlockSegments;
            var end = Math.Min(first + BlockSegments, line.Count - 1);
            var sag = 0.0;
            for (var vertex = first + 1; vertex < end; vertex++)
            {
                sag = Math.Max(sag, DetMath.Sqrt(SquaredDistance(line[first], line[end], line[vertex], out _)));
            }

            _blocks[i] = new Block(first, end, sag);
        }
    }

    /// <summary>The part of the line that can be the nearest to some point of a square.</summary>
    public Window Over(MapPoint centre, double halfDiagonal)
    {
        var least = double.MaxValue;
        foreach (var block in _blocks)
        {
            least = Math.Min(least, centre.DistanceTo(_line[block.First]));
        }

        // Nothing farther than this from the centre can be the nearest to a point of the square.
        var reach = least + (2 * halfDiagonal);
        var near = new List<Block>();
        var lower = least;
        foreach (var block in _blocks)
        {
            var chord = DetMath.Sqrt(SquaredDistance(_line[block.First], _line[block.End], centre, out _));
            if (chord - block.Sag <= reach)
            {
                near.Add(block);
                lower = Math.Min(lower, chord - block.Sag);
            }
        }

        return new Window(this, near, Math.Max(lower - halfDiagonal, 0));
    }

    private static double SquaredDistance(MapPoint a, MapPoint b)
    {
        var (x, z) = (b.X - a.X, b.Z - a.Z);
        return (x * x) + (z * z);
    }

    private static double SquaredDistance(MapPoint a, MapPoint b, MapPoint point, out double fraction)
    {
        var (dx, dz) = (b.X - a.X, b.Z - a.Z);
        var along = (((point.X - a.X) * dx) + ((point.Z - a.Z) * dz)) / ((dx * dx) + (dz * dz));
        fraction = Math.Clamp(along, 0, 1);
        var (x, z) = (a.X + (fraction * dx) - point.X, a.Z + (fraction * dz) - point.Z);
        return (x * x) + (z * z);
    }

    internal readonly record struct Block(int First, int End, double Sag);

    /// <summary>A line seen from one square. Ties go to the segment upstream, whatever the square.</summary>
    internal sealed class Window
    {
        private readonly ValleyProjection _owner;
        private readonly List<Block> _blocks;

        public Window(ValleyProjection owner, List<Block> blocks, double least)
        {
            _owner = owner;
            _blocks = blocks;
            Least = least;
        }

        /// <summary>A lower bound of the distance from the line to any point of the square.</summary>
        public double Least { get; }

        public Projection Of(MapPoint point)
        {
            var line = _owner._line;
            var bound = double.MaxValue;
            foreach (var block in _blocks)
            {
                bound = Math.Min(bound, SquaredDistance(point, line[block.First]));
            }

            var (best, segment, fraction) = (double.MaxValue, 0, 0.0);
            var reach = DetMath.Sqrt(bound);
            foreach (var block in _blocks)
            {
                var widest = reach + block.Sag;
                if (SquaredDistance(line[block.First], line[block.End], point, out _) > widest * widest)
                {
                    continue;
                }

                for (var i = block.First; i < block.End; i++)
                {
                    var squared = SquaredDistance(line[i], line[i + 1], point, out var along);
                    if (squared < best)
                    {
                        (best, segment, fraction) = (squared, i, along);
                    }
                }

                if (best < bound)
                {
                    bound = best;
                    reach = DetMath.Sqrt(bound);
                }
            }

            return Resolve(segment, fraction, best, point);
        }

        private Projection Resolve(int segment, double fraction, double squared, MapPoint point)
        {
            var line = _owner._line;
            var (a, b) = (line[segment], line[segment + 1]);
            var from = line.ArcLengthAt(segment);
            var abscissa = from + (fraction * (line.ArcLengthAt(segment + 1) - from));
            var cross = ((b.X - a.X) * (point.Z - a.Z)) - ((b.Z - a.Z) * (point.X - a.X));
            return new Projection(DetMath.Sqrt(squared), abscissa, cross >= 0);
        }
    }
}
