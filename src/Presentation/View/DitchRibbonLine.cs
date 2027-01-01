using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>
/// The trace of one ditch as its ribbon follows it, measured by the length from its start, in millimetres. Its band is
/// half its width to each side, with flat ends.
/// </summary>
internal sealed class DitchRibbonLine
{
    // A corner sharper than this would send the edge too far out.
    private const double LeastHalfTurnCosine = 0.5;

    // Halvings that leave a border within a thousandth of a millimetre of any trace.
    private const int SearchSteps = 60;

    private readonly Chord[] _chords;

    public DitchRibbonLine(PublishedDitch ditch)
    {
        Ditch = ditch;
        var chords = new List<Chord>(ditch.Trace.Count - 1);
        foreach (var (from, to) in ditch.Trace.Zip(ditch.Trace.Skip(1)))
        {
            var (dx, dz) = ((double)to.X - from.X, (double)to.Z - from.Z);
            var length = Math.Sqrt((dx * dx) + (dz * dz));
            if (length > 0)
            {
                chords.Add(new(from.X, from.Z, dx / length, dz / length, length, LengthMm));
                LengthMm += length;
            }
        }

        _chords = [.. chords];
        (West, East) = (ditch.Trace.Min(point => point.X), ditch.Trace.Max(point => point.X));
        (North, South) = (ditch.Trace.Min(point => point.Z), ditch.Trace.Max(point => point.Z));
    }

    public PublishedDitch Ditch { get; }

    public double LengthMm { get; }

    public double RadiusMm => Ditch.WidthMm / 2.0;

    /// <summary>The box of the trace.</summary>
    public int West { get; }

    public int East { get; }

    public int North { get; }

    public int South { get; }

    /// <summary>Whether the bands of two ditches can touch.</summary>
    public bool Meets(DitchRibbonLine other)
    {
        var reach = RadiusMm + other.RadiusMm;

        return West - reach <= other.East && other.West - reach <= East
            && North - reach <= other.South && other.North - reach <= South;
    }

    public (double X, double Z) At(double along)
    {
        var chord = ChordAt(along);
        var run = along - chord.BeforeMm;

        return (chord.X + (run * chord.DirX), chord.Z + (run * chord.DirZ));
    }

    public (double X, double Z) HeadingAt(double along)
    {
        var chord = ChordAt(along);

        return (chord.DirX, chord.DirZ);
    }

    /// <summary>
    /// What to go to the right for each millimetre of half width: square to the trace, and at a bend the mean of both
    /// sides, longer so that the edges stay as far from each chord.
    /// </summary>
    public (double X, double Z) AcrossAt(double along)
    {
        var (before, after) = (ChordAt(along - 1), ChordAt(along + 1));
        var (x, z) = (before.DirX + after.DirX, before.DirZ + after.DirZ);
        var length = Math.Sqrt((x * x) + (z * z));
        if (length <= 0)
        {
            return (-after.DirZ, after.DirX);
        }

        (x, z) = (x / length, z / length);
        var scale = 1 / Math.Max(LeastHalfTurnCosine, (x * after.DirX) + (z * after.DirZ));

        return (-z * scale, x * scale);
    }

    /// <summary>The lengths where one chord gives way to the next.</summary>
    public IEnumerable<double> Bends() => _chords.Skip(1).Select(chord => chord.BeforeMm);

    /// <summary>The lengths where the trace crosses a border between squares of a side, on either axis.</summary>
    public IEnumerable<double> Borders(double sideMm)
    {
        foreach (var chord in _chords)
        {
            foreach (var along in Crossings(chord.X, chord.DirX, chord, sideMm))
            {
                yield return along;
            }

            foreach (var along in Crossings(chord.Z, chord.DirZ, chord, sideMm))
            {
                yield return along;
            }
        }
    }

    /// <summary>Whether a point lies in the band.</summary>
    public bool Covers(double x, double z) =>
        Enumerable.Range(0, _chords.Length).Any(chord => Excess(chord, x, z) < 0);

    /// <summary>The lengths where this trace goes into or out of the band of another.</summary>
    public IEnumerable<double> BordersOf(DitchRibbonLine other)
    {
        foreach (var own in _chords)
        {
            for (var i = 0; i < other._chords.Length; i++)
            {
                var chord = i;
                if (!other.IsNear(chord, own))
                {
                    continue;
                }

                double Outside(double run) =>
                    other.Excess(chord, own.X + (run * own.DirX), own.Z + (run * own.DirZ));

                // The band of a chord is convex: along a straight piece the excess has one lowest point.
                var lowest = Lowest(Outside, own.LengthMm);
                if (Outside(lowest) >= 0)
                {
                    continue;
                }

                if (Outside(0) > 0)
                {
                    yield return own.BeforeMm + Border(Outside, 0, lowest);
                }

                if (Outside(own.LengthMm) > 0)
                {
                    yield return own.BeforeMm + Border(Outside, own.LengthMm, lowest);
                }
            }
        }
    }

    /// <summary>The length of the trace, from one of its ends, that stays in a cell of the map.</summary>
    public double LengthInSquare(int cell, int widthCells, double cellMm, bool fromTheEnd)
    {
        var (west, north) = ((cell % widthCells) * cellMm, (cell / widthCells) * cellMm);
        var stayed = 0.0;
        for (var i = 0; i < _chords.Length; i++)
        {
            var chord = fromTheEnd ? _chords[_chords.Length - 1 - i].Reversed() : _chords[i];
            var run = Math.Min(Run(chord.X, chord.DirX, west, cellMm), Run(chord.Z, chord.DirZ, north, cellMm));
            if (run < chord.LengthMm)
            {
                return stayed + Math.Max(0, run);
            }

            stayed += chord.LengthMm;
        }

        return stayed;
    }

    // How far a ray goes on one axis before it leaves a span it starts in.
    private static double Run(double from, double direction, double low, double side) => direction switch
    {
        > 0 => (low + side - from) / direction,
        < 0 => (low - from) / direction,
        _ => double.PositiveInfinity,
    };

    private static IEnumerable<double> Crossings(double from, double direction, Chord chord, double side)
    {
        var to = from + (direction * chord.LengthMm);
        var (low, high) = (Math.Min(from, to), Math.Max(from, to));
        for (var border = (Math.Floor(low / side) + 1) * side; border < high; border += side)
        {
            yield return chord.BeforeMm + ((border - from) / direction);
        }
    }

    private static double Lowest(Func<double, double> convex, double length)
    {
        var (low, high) = (0.0, length);
        for (var step = 0; step < SearchSteps; step++)
        {
            var third = (high - low) / 3;
            if (convex(low + third) < convex(high - third))
            {
                high -= third;
            }
            else
            {
                low += third;
            }
        }

        return (low + high) / 2;
    }

    private static double Border(Func<double, double> excess, double outside, double inside)
    {
        for (var step = 0; step < SearchSteps; step++)
        {
            var middle = (outside + inside) / 2;
            (outside, inside) = excess(middle) > 0 ? (middle, inside) : (outside, middle);
        }

        return (outside + inside) / 2;
    }

    // Whether a chord of another trace comes close enough for the two to be worth searching: by their middles.
    private bool IsNear(int chord, Chord other)
    {
        var part = _chords[chord];
        var (mine, theirs) = (part.Middle(), other.Middle());
        var (dx, dz) = (mine.X - theirs.X, mine.Z - theirs.Z);
        var reach = ((part.LengthMm + other.LengthMm) / 2) + RadiusMm;

        return (dx * dx) + (dz * dz) <= reach * reach;
    }

    // Below zero inside the band of one chord. The flat ends are those of the whole trace; the joins are round.
    private double Excess(int chord, double x, double z)
    {
        var part = _chords[chord];
        var (fromX, fromZ) = (x - part.X, z - part.Z);
        var along = (fromX * part.DirX) + (fromZ * part.DirZ);
        var clamped = Math.Clamp(along, 0, part.LengthMm);
        var (offX, offZ) = (fromX - (clamped * part.DirX), fromZ - (clamped * part.DirZ));
        var excess = Math.Sqrt((offX * offX) + (offZ * offZ)) - RadiusMm;
        if (chord == 0)
        {
            excess = Math.Max(excess, -along);
        }

        return chord == _chords.Length - 1 ? Math.Max(excess, along - part.LengthMm) : excess;
    }

    // The first chord that ends at that length or beyond; the last one past the end of the trace.
    private Chord ChordAt(double along)
    {
        var (low, high) = (0, _chords.Length - 1);
        while (low < high)
        {
            var middle = (low + high) / 2;
            (low, high) = along > _chords[middle].BeforeMm + _chords[middle].LengthMm
                ? (middle + 1, high)
                : (low, middle);
        }

        return _chords[low];
    }

    private readonly record struct Chord(
        double X, double Z, double DirX, double DirZ, double LengthMm, double BeforeMm)
    {
        public (double X, double Z) Middle() => (X + (DirX * LengthMm / 2), Z + (DirZ * LengthMm / 2));

        public Chord Reversed() => this with
        {
            X = X + (DirX * LengthMm),
            Z = Z + (DirZ * LengthMm),
            DirX = -DirX,
            DirZ = -DirZ,
        };
    }
}
