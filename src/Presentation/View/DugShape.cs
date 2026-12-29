using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.View;

/// <summary>
/// One shape of an excavation as the field draws it: its axis with the arcs sampled, the cells of the band the
/// simulation digs with it, and in which of them it still holds. Flat at both ends, as the band is.
/// </summary>
internal sealed class DugShape
{
    private readonly Mm2[] _axis;
    private readonly double[] _lengths;
    private readonly double[] _before;
    private readonly double _totalMm;
    private readonly Bevel?[] _bevels;
    private readonly HashSet<int> _band;
    private readonly CellBox _box;

    public DugShape(long order, in ExcavationShape shape, GridShape grid)
    {
        Order = order;
        BottomUnits = shape.Bottom.Units;
        RadiusMm = shape.WidthMm / 2.0;
        // A repeated vertex bends nothing and would hide the bend beside it.
        _axis = WithoutRepeats(Sampled(shape));
        _lengths = new double[_axis.Length - 1];
        _before = new double[_lengths.Length];
        for (var i = 0; i < _lengths.Length; i++)
        {
            _lengths[i] = Distance(_axis[i].X, _axis[i].Z, _axis[i + 1].X, _axis[i + 1].Z);
            _before[i] = _totalMm;
            _totalMm += _lengths[i];
        }

        _bevels = new Bevel?[_axis.Length];
        for (var i = 1; i < _lengths.Length; i++)
        {
            _bevels[i] = BevelAt(i);
        }

        Cells = [.. StrokeBand.Cells(_axis, shape.WidthMm, grid).Select(cell => cell.Value)];
        _band = [.. Cells];
        _box = CellBox.Of(Cells, grid.WidthCells);
        Holds = new bool[Cells.Length];
    }

    public long Order { get; }

    public int BottomUnits { get; }

    /// <summary>The cells of the band, ascending.</summary>
    public int[] Cells { get; }

    /// <summary>Beside <see cref="Cells"/>: whether the shape holds in each.</summary>
    public bool[] Holds { get; }

    public double RadiusMm { get; }

    public int ChordCount => _lengths.Length;

    public (Mm2 From, Mm2 To) Chord(int chord) => (_axis[chord], _axis[chord + 1]);

    /// <summary>False only when the bands have no cell in common.</summary>
    public bool MayShareCellsWith(DugShape other) => _box.Overlaps(other._box);

    public bool IsInBand(int cell) => _band.Contains(cell);

    public bool HoldsIn(int cell) => _band.Contains(cell) && Holds[Array.BinarySearch(Cells, cell)];

    /// <summary>The signed distance to the edge of the band along one chord, negative inside it.</summary>
    public double SignedDistanceMm(int chord, double x, double z)
    {
        var (from, to) = Chord(chord);
        var length = _lengths[chord];
        if (length <= 0)
        {
            return double.PositiveInfinity;
        }

        double dirX = (to.X - from.X) / length, dirZ = (to.Z - from.Z) / length;
        var along = ((x - from.X) * dirX) + ((z - from.Z) * dirZ);
        var clamped = Math.Clamp(along, 0, length);
        var distance = Distance(x, z, from.X + (clamped * dirX), from.Z + (clamped * dirZ)) - RadiusMm;

        // At a bend the band ends the outer side with a straight cut, not with the round cap of the chord.
        if (along < 0)
        {
            distance = Math.Max(distance, _bevels[chord]?.BeyondMm(x, z) ?? distance);
        }
        else if (along > length)
        {
            distance = Math.Max(distance, _bevels[chord + 1]?.BeyondMm(x, z) ?? distance);
        }

        // The round cap of a chord that lies within a radius of an end of the axis would stick out of the flat end.
        var before = _before[chord];
        if (before < RadiusMm)
        {
            distance = Math.Max(distance, -(before + along));
        }

        if (_totalMm - before - length < RadiusMm)
        {
            distance = Math.Max(distance, before + along - _totalMm);
        }

        return distance;
    }

    /// <returns>The point of the axis nearest to a point.</returns>
    public (double X, double Z) NearestOnAxis(double x, double z)
    {
        var best = (X: (double)_axis[0].X, Z: (double)_axis[0].Z);
        var bestDistance = double.PositiveInfinity;
        for (var chord = 0; chord < ChordCount; chord++)
        {
            var (from, to) = Chord(chord);
            double dx = to.X - from.X, dz = to.Z - from.Z;
            var squared = (dx * dx) + (dz * dz);
            var part = squared == 0 ? 0 : Math.Clamp((((x - from.X) * dx) + ((z - from.Z) * dz)) / squared, 0, 1);
            var point = (X: from.X + (part * dx), Z: from.Z + (part * dz));
            var distance = Distance(x, z, point.X, point.Z);
            if (distance < bestDistance)
            {
                (best, bestDistance) = (point, distance);
            }
        }

        return best;
    }

    // Null where the axis goes straight on or turns back: there is no corner to cut.
    private Bevel? BevelAt(int vertex)
    {
        var (from, at, to) = (_axis[vertex - 1], _axis[vertex], _axis[vertex + 1]);
        var (inX, inZ) = ((at.X - from.X) / _lengths[vertex - 1], (at.Z - from.Z) / _lengths[vertex - 1]);
        var (outX, outZ) = ((to.X - at.X) / _lengths[vertex], (to.Z - at.Z) / _lengths[vertex]);
        var turn = (inX * outZ) - (inZ * outX);
        if (turn == 0)
        {
            return null;
        }

        // The two normals of the outer side, added: their bisector.
        var side = turn > 0 ? -1 : 1;
        var (x, z) = (side * -(inZ + outZ), side * (inX + outX));
        var length = Math.Sqrt((x * x) + (z * z));

        return length > 0 ? new Bevel(at, x / length, z / length, RadiusMm * length / 2) : null;
    }

    private static Mm2[] WithoutRepeats(Mm2[] axis) =>
        [.. axis.Where((vertex, i) => i == 0 || vertex != axis[i - 1])];

    private static double Distance(double x, double z, double otherX, double otherZ) =>
        Math.Sqrt(((x - otherX) * (x - otherX)) + ((z - otherZ) * (z - otherZ)));

    private static Mm2[] Sampled(in ExcavationShape shape)
    {
        var axis = shape.Axis;
        if (shape.Pieces.IsDefaultOrEmpty)
        {
            return [.. axis];
        }

        var sampled = new List<Mm2> { axis[0] };
        for (var i = 0; i < shape.Pieces.Length; i++)
        {
            var sagitta = shape.Pieces[i].SagittaMm;
            var vertices = new Mm2[ArcSampling.ChordCount(axis[i], axis[i + 1], sagitta) + 1];
            ArcSampling.WriteVertices(axis[i], axis[i + 1], sagitta, vertices);
            sampled.AddRange(vertices.Skip(1));
        }

        return [.. sampled];
    }

    // The columns and rows a band spans; with no cells it overlaps nothing.
    private readonly record struct CellBox(int West, int East, int North, int South)
    {
        public static CellBox Of(int[] cells, int widthCells)
        {
            var box = new CellBox(int.MaxValue, int.MinValue, int.MaxValue, int.MinValue);
            foreach (var cell in cells)
            {
                var (column, row) = (cell % widthCells, cell / widthCells);
                box = new CellBox(
                    Math.Min(box.West, column), Math.Max(box.East, column), Math.Min(box.North, row), Math.Max(box.South, row));
            }

            return box;
        }

        public bool Overlaps(in CellBox other) =>
            West <= other.East && other.West <= East && North <= other.South && other.North <= South;
    }

    // The straight outer side of a bend: its vertex, the outward unit normal and how far from the vertex it lies.
    private readonly record struct Bevel(Mm2 At, double NormalX, double NormalZ, double OffsetMm)
    {
        public double BeyondMm(double x, double z) => ((x - At.X) * NormalX) + ((z - At.Z) * NormalZ) - OffsetMm;
    }
}
