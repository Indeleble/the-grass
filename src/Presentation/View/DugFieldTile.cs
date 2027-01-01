using System;
using System.Collections.Generic;
using TheGrass.Simulation.World.Terrain;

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
/// Where shapes meet, a sample is of the one that leaves the ground lowest, bank and toe included.
/// </summary>
public sealed class DugFieldTile
{
    private readonly float[] _distances;
    private readonly int[] _bottoms;

    internal DugFieldTile(int samplesPerSide, float[] distances, int[] bottoms) =>
        (SamplesPerSide, _distances, _bottoms) = (samplesPerSide, distances, bottoms);

    public int SamplesPerSide { get; }

    /// <summary>Negative inside, kept between minus and plus the margin.</summary>
    public float DistanceMm(int sampleX, int sampleZ) => _distances[(sampleZ * SamplesPerSide) + sampleX];

    /// <summary>In the units of the relief.</summary>
    public int BottomUnits(int sampleX, int sampleZ) => _bottoms[(sampleZ * SamplesPerSide) + sampleX];

    /// <returns>The tile, or null when no shape that holds comes within the margin of the chunk.</returns>
    /// <param name="ruling">Working room, kept by the caller so that each tile does not ask for it again.</param>
    internal static DugFieldTile? Generate(
        in DugChunk chunk, IReadOnlyList<DugShape> shapes, DugCells cells, DugRuling ruling)
    {
        ruling.Clear();
        var ringed = chunk.WithRing();
        foreach (var shape in shapes)
        {
            for (var chord = 0; chord < shape.ChordCount; chord++)
            {
                Offer(ruling, shape, chord, in ringed, cells);
            }
        }

        return ruling.ToTile();
    }

    private static void Offer(DugRuling ruling, DugShape shape, int chord, in DugChunk chunk, DugCells cells)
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
                    // Every bottom of a trench is its own run: between two of them there is a step.
                    ruling.Take((z * chunk.PerSide) + x, (float)distance, shape.BottomUnits, shape.BottomUnits);
                }
            }
        }
    }
}

/// <summary>
/// Which shape rules in each sample of a chunk, and in a ring of samples around it: what a sample of the border gives
/// depends on the ones beyond, and the two tiles that share it have to agree. A run is what slopes without a step: a
/// ditch is one, whatever its bed does along it.
/// </summary>
internal sealed class DugRuling
{
    // A technical tolerance, 2 cm: a groove between two bottoms goes no deeper than what sets them apart, and one of this
    // much is not seen, while cutting the inside there leaves a bump that is.
    private const int SameBottomUnits = Elevation.UnitsPerMetre / 50;

    private readonly int _perSide;
    private readonly int _marginMm;
    private readonly DugBank _bank;
    private readonly float[] _distances;
    private readonly int[] _bottoms;
    private readonly long[] _runs;
    private readonly bool[] _reached;
    private bool _hasSeveralBottoms;

    /// <param name="perSide">The samples of a side of the chunk, without the ring.</param>
    public DugRuling(int perSide, DugFieldSettings settings)
    {
        (_perSide, _marginMm, _bank) = (perSide + 2, settings.MarginMm, DugBank.Of(settings));
        var samples = _perSide * _perSide;
        (_distances, _bottoms, _runs, _reached) =
            (new float[samples], new int[samples], new long[samples], new bool[samples]);
    }

    public void Clear()
    {
        Array.Clear(_reached);
        _hasSeveralBottoms = false;
    }

    // The lowest ground rules; with the same, the lowest bottom, and then the furthest inside. None of it depends on the
    // order of the shapes.
    public void Take(int sample, float distance, int bottom, long run)
    {
        if (_reached[sample])
        {
            var best = (
                _bank.HeightUnits(_distances[sample], _bottoms[sample]), _bottoms[sample], _distances[sample], _runs[sample]);
            if ((_bank.HeightUnits(distance, bottom), bottom, distance, run).CompareTo(best) >= 0)
            {
                return;
            }
        }

        (_distances[sample], _bottoms[sample], _runs[sample], _reached[sample]) = (distance, bottom, run, true);
    }

    /// <returns>Without the ring; null when nothing reaches the chunk itself.</returns>
    public DugFieldTile? ToTile()
    {
        if (HighestBottom() is not { } highest)
        {
            return null;
        }

        var side = _perSide - 2;
        var (distances, bottoms) = (new float[side * side], new int[side * side]);
        for (var i = 0; i < distances.Length; i++)
        {
            var sample = ((i / side) + 1) * _perSide + (i % side) + 1;

            // A sample that nothing reaches takes the highest bottom of the tile, so that the interpolation towards it
            // never digs deeper than its neighbours.
            (distances[i], bottoms[i]) = _reached[sample] ? (DrawnDistance(sample), _bottoms[sample]) : (_marginMm, highest);
        }

        return new DugFieldTile(side, distances, bottoms);
    }

    private int? HighestBottom()
    {
        int? highest = null;
        int? lowest = null;
        for (var sample = 0; sample < _reached.Length; sample++)
        {
            if (!_reached[sample])
            {
                continue;
            }

            lowest = Math.Min(lowest ?? int.MaxValue, _bottoms[sample]);
            _hasSeveralBottoms |= _bottoms[sample] != lowest;
            var (x, z) = (sample % _perSide, sample / _perSide);
            if (x > 0 && z > 0 && x < _perSide - 1 && z < _perSide - 1)
            {
                highest = Math.Max(highest ?? int.MinValue, _bottoms[sample]);
            }
        }

        return highest;
    }

    // What is drawn between samples mixes their distances and their bottoms apart. Between two runs of different bottoms, one
    // far inside its shape would hide the bank of the other and leave a groove: there the distance goes no further inside
    // than the toe, from which the ground is flat all the same.
    private float DrawnDistance(int sample)
    {
        var distance = Math.Max(_distances[sample], -_marginMm);

        return _hasSeveralBottoms && distance < -_bank.ToeInsetMm && HasAnotherBottomBeside(sample)
            ? -_bank.ToeInsetMm
            : distance;
    }

    // Only for a sample inside the ring.
    private bool HasAnotherBottomBeside(int sample)
    {
        for (var row = sample - _perSide; row <= sample + _perSide; row += _perSide)
        {
            for (var beside = row - 1; beside <= row + 1; beside++)
            {
                if (_reached[beside] && Math.Abs(_bottoms[beside] - _bottoms[sample]) > SameBottomUnits && _runs[beside] != _runs[sample])
                {
                    return true;
                }
            }
        }

        return false;
    }
}

/// <summary>How the ground rises from the toe of a bank, in the units of the relief.</summary>
/// <param name="ToeInsetMm">How far inside the drawn edge the bank starts.</param>
/// <param name="UnitsPerMm">What it rises for each millimetre it runs.</param>
internal readonly record struct DugBank(int ToeInsetMm, double UnitsPerMm)
{
    // A universal unit conversion, not a design value.
    private const double UnitsPerMmOfHeight = Elevation.UnitsPerMetre / 1_000.0;

    public static DugBank Of(DugFieldSettings settings) =>
        new(settings.ToeInsetMm, settings.BankSlopeRatio * UnitsPerMmOfHeight);

    public double HeightUnits(double distanceMm, int bottomUnits) =>
        bottomUnits + (Math.Max(0, distanceMm + ToeInsetMm) * UnitsPerMm);
}

/// <summary>Where the samples of one chunk lie on the map.</summary>
internal readonly record struct DugChunk(long WestMm, long NorthMm, int PerSide, DugFieldSettings Settings)
{
    public int SampleMm => Settings.SampleMm;

    public int MarginMm => Settings.MarginMm;

    public RoadFieldSquare Square => new(WestMm, NorthMm, (long)(PerSide - 1) * SampleMm);

    /// <summary>With one more sample on every side.</summary>
    public DugChunk WithRing() => new(WestMm - SampleMm, NorthMm - SampleMm, PerSide + 2, Settings);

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
