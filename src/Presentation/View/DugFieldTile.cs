using System;
using System.Collections.Generic;

namespace TheGrass.Presentation.View;

/// <summary>The sizes of the field of what has been dug (the chunk and the cell come from the map).</summary>
/// <param name="SampleMm">Between two samples.</param>
/// <param name="MarginMm">How far from the drawn edge the field keeps its distance.</param>
/// <param name="BankSlopeRatio">How much the bank rises for each unit it runs.</param>
/// <param name="ToeInsetMm">How far inside the drawn edge the bank starts.</param>
public readonly record struct DugFieldSettings(int SampleMm, int MarginMm, double BankSlopeRatio, int ToeInsetMm);

/// <summary>
/// The signed distance to the drawn edge of what has been dug over one chunk, and the level of its bottom. The samples
/// lie on the corners, edges included, so that two neighbouring tiles repeat on their border the same distances, and
/// the same bottoms wherever a shape comes within the margin. Elsewhere each tile has its own filling bottom, which
/// does not show: the distance there is the whole margin, where nothing is drawn.
/// </summary>
public sealed class DugFieldTile
{
    private readonly float[] _distances;
    private readonly int[] _bottoms;
    private readonly bool[] _reached;

    private DugFieldTile(int samplesPerSide, int marginMm)
    {
        SamplesPerSide = samplesPerSide;
        var samples = samplesPerSide * samplesPerSide;
        (_distances, _bottoms, _reached) = (new float[samples], new int[samples], new bool[samples]);
        Array.Fill(_distances, marginMm);
    }

    public int SamplesPerSide { get; }

    /// <summary>Negative inside, kept between minus and plus the margin.</summary>
    public float DistanceMm(int sampleX, int sampleZ) => _distances[(sampleZ * SamplesPerSide) + sampleX];

    /// <summary>In the units of the relief.</summary>
    public int BottomUnits(int sampleX, int sampleZ) => _bottoms[(sampleZ * SamplesPerSide) + sampleX];

    /// <returns>The tile, or null when no shape that holds comes within the margin of the chunk.</returns>
    internal static DugFieldTile? Generate(in DugChunk chunk, IReadOnlyList<DugShape> shapes, DugCells cells)
    {
        DugFieldTile? tile = null;
        foreach (var shape in shapes)
        {
            for (var chord = 0; chord < shape.ChordCount; chord++)
            {
                AddChord(ref tile, shape, chord, in chunk, cells);
            }
        }

        tile?.Settle(chunk.MarginMm);
        return tile;
    }

    private static void AddChord(
        ref DugFieldTile? tile, DugShape shape, int chord, in DugChunk chunk, DugCells cells)
    {
        var (from, to) = shape.Chord(chord);
        var reach = (long)Math.Ceiling(shape.RadiusMm) + chunk.MarginMm;
        if (!chunk.Square.IsReachedBy(from, to, reach))
        {
            return;
        }

        var (west, east) = chunk.SamplesBetween(Math.Min(from.X, to.X) - reach, Math.Max(from.X, to.X) + reach, chunk.WestMm);
        var (north, south) = chunk.SamplesBetween(Math.Min(from.Z, to.Z) - reach, Math.Max(from.Z, to.Z) + reach, chunk.NorthMm);
        for (var z = north; z <= south; z++)
        {
            for (var x = west; x <= east; x++)
            {
                var (atX, atZ) = (chunk.WestMm + ((long)x * chunk.SampleMm), chunk.NorthMm + ((long)z * chunk.SampleMm));
                var distance = shape.SignedDistanceMm(chord, atX, atZ);
                if (distance < chunk.MarginMm && cells.HoldsAt(shape, atX, atZ))
                {
                    tile ??= new DugFieldTile(chunk.PerSide, chunk.MarginMm);
                    tile.Offer((z * chunk.PerSide) + x, (float)distance, shape.BottomUnits);
                }
            }
        }
    }

    // Inside several shapes the lowest bottom rules; outside all of them, the nearest edge. Neither depends on the
    // order of the shapes.
    private void Offer(int sample, float distance, int bottom)
    {
        var (best, bestBottom) = (_distances[sample], _bottoms[sample]);
        var isInside = distance <= 0;
        var wins = !_reached[sample]
            || (isInside != (best <= 0)
                ? isInside
                : isInside
                    ? bottom < bestBottom || (bottom == bestBottom && distance < best)
                    : distance < best || (distance == best && bottom < bestBottom));
        if (wins)
        {
            (_distances[sample], _bottoms[sample], _reached[sample]) = (distance, bottom, true);
        }
    }

    // A sample that nothing reaches takes the highest bottom of the tile, so that the interpolation towards it never
    // digs deeper than its neighbours.
    private void Settle(int marginMm)
    {
        var highest = int.MinValue;
        for (var i = 0; i < _distances.Length; i++)
        {
            _distances[i] = Math.Max(_distances[i], -marginMm);
            if (_reached[i])
            {
                highest = Math.Max(highest, _bottoms[i]);
            }
        }

        for (var i = 0; i < _bottoms.Length; i++)
        {
            if (!_reached[i])
            {
                _bottoms[i] = highest;
            }
        }
    }
}

/// <summary>Where the samples of one chunk lie on the map.</summary>
internal readonly record struct DugChunk(long WestMm, long NorthMm, int PerSide, DugFieldSettings Settings)
{
    public int SampleMm => Settings.SampleMm;

    public int MarginMm => Settings.MarginMm;

    public RoadFieldSquare Square => new(WestMm, NorthMm, (long)(PerSide - 1) * SampleMm);

    /// <returns>The samples between two positions of one axis; the last is before the first when there are none.</returns>
    public (int First, int Last) SamplesBetween(long min, long max, long origin) => (
        (int)Math.Clamp(Math.Ceiling((min - origin) / (double)SampleMm), 0, PerSide),
        (int)Math.Clamp(Math.Floor((max - origin) / (double)SampleMm), -1, PerSide - 1));
}

/// <summary>The cells of the map, to say whether a shape holds at a point.</summary>
internal readonly record struct DugCells(int WidthCells, int HeightCells, int CellMm)
{
    /// <summary>
    /// A point of a cell of the band follows that cell, and on a border any of them that holds. A point outside the
    /// band follows the nearest cell of the band.
    /// </summary>
    public bool HoldsAt(DugShape shape, long x, long z)
    {
        var (isInBand, holds) = (false, false);
        for (var row = Row(z - 1); row <= Row(z); row++)
        {
            for (var column = Column(x - 1); column <= Column(x); column++)
            {
                var cell = (row * WidthCells) + column;
                if (shape.IsInBand(cell))
                {
                    isInBand = true;
                    holds |= shape.HoldsIn(cell);
                }
            }
        }

        return isInBand ? holds : HoldsInNearest(shape, x, z);
    }

    // The band lies within a radius of the axis, so it is looked for around the point of the axis nearest to the one
    // asked for, pulled half a cell short of the edge. Ahead of an end the band stops sooner than that: it is looked for
    // again a cell closer to the axis until it is there.
    private bool HoldsInNearest(DugShape shape, long x, long z)
    {
        var (axisX, axisZ) = shape.NearestOnAxis(x, z);
        var distance = Math.Sqrt(((x - axisX) * (x - axisX)) + ((z - axisZ) * (z - axisZ)));
        var reach = Math.Min(distance, Math.Max(0, shape.RadiusMm - (CellMm / 2.0)));
        while (true)
        {
            var part = distance <= 0 ? 0 : reach / distance;
            var column = Column((long)(axisX + ((x - axisX) * part)));
            var row = Row((long)(axisZ + ((z - axisZ) * part)));
            if (HoldsInNearestAround(shape, column, row, x, z) is { } holds)
            {
                return holds;
            }

            if (reach <= 0)
            {
                return false;
            }

            reach = Math.Max(0, reach - CellMm);
        }
    }

    /// <returns>Null when none of the cells around is of the band.</returns>
    private bool? HoldsInNearestAround(DugShape shape, int column, int row, long x, long z)
    {
        var nearest = long.MaxValue;
        bool? holds = null;
        for (var r = Math.Max(0, row - 1); r <= Math.Min(HeightCells - 1, row + 1); r++)
        {
            for (var c = Math.Max(0, column - 1); c <= Math.Min(WidthCells - 1, column + 1); c++)
            {
                var cell = (r * WidthCells) + c;
                if (!shape.IsInBand(cell))
                {
                    continue;
                }

                var (dx, dz) = (((long)c * CellMm) + (CellMm / 2) - x, ((long)r * CellMm) + (CellMm / 2) - z);
                var squared = (dx * dx) + (dz * dz);
                if (squared < nearest || (squared == nearest && holds == false))
                {
                    (nearest, holds) = (squared, shape.HoldsIn(cell));
                }
            }
        }

        return holds;
    }

    private int Column(long x) => (int)Math.Clamp(x / CellMm, 0, WidthCells - 1);

    private int Row(long z) => (int)Math.Clamp(z / CellMm, 0, HeightCells - 1);
}
