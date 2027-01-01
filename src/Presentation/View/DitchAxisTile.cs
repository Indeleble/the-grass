using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace TheGrass.Presentation.View;

/// <summary>
/// One sample of the field of the ditches: four integers of 16 bits, as they go to the graphics card. It describes a
/// straight piece of one ditch (prototype ancho-minimo-acequia).
/// </summary>
/// <param name="Offset">Signed distance to the axis, in tenths of a millimetre over 32,768.</param>
/// <param name="Way">
/// The normal of the axis as a turn around a diamond, 0 to 4 in 14 bits, and the turn of the ditch in the 2 above.
/// </param>
/// <param name="Shape">
/// The width in centimetres in 7 bits, whether the nearer end goes on into another ditch, and how far past that end, in
/// steps of 5 mm from 605 mm before it. Without a width, nothing is drawn and the upper byte only says how near the edge
/// is: 1 plus the margin minus the distance, in centimetres.
/// </param>
/// <param name="Bed">Over the base of its tile, in steps of half a millimetre.</param>
[StructLayout(LayoutKind.Sequential, Pack = 2)]
public readonly record struct DitchAxisSample(ushort Offset, ushort Way, ushort Shape, ushort Bed)
{
    // The units of the encoding: technical values, the shader reads them back with the same.
    private const double OffsetUnitsPerMm = 10;
    private const int OffsetZero = 32_768;
    private const int QuarterTurn = 4_096;
    private const int HalfWidthUnitMm = 5;
    private const int GoesOnBit = 128;
    private const int WidestHalf = GoesOnBit - 1;
    private const double PastUnitMm = 5;
    private const double PastReachMm = 600;

    /// <summary>The units of the relief one step of the bed is.</summary>
    internal const int BedStepUnits = 5;

    internal static DitchAxisSample Drawing(in DitchAxisMeasure measure, double radiusMm, int turn, int bedSteps)
    {
        var x = measure.NormalX / (Math.Abs(measure.NormalX) + Math.Abs(measure.NormalZ));
        var diamond = measure.NormalZ >= 0 ? 1 - x : 3 + x;
        var way = ((int)Math.Round(diamond * QuarterTurn) & ((4 * QuarterTurn) - 1)) | (turn << 14);
        var past = measure.PastMm < -PastReachMm
            ? 0
            : 1 + Math.Min(byte.MaxValue - 1, (int)Math.Round((measure.PastMm + PastReachMm) / PastUnitMm));
        // A width or a margin that does not fit its bits stops at their most, and does not spill into the others.
        var shape = Math.Min((int)(radiusMm / HalfWidthUnitMm), WidestHalf) | (measure.GoesOn ? GoesOnBit : 0)
            | (past << 8);

        return new DitchAxisSample(
            (ushort)Math.Clamp(Math.Round(measure.OffsetMm * OffsetUnitsPerMm) + OffsetZero, 0, ushort.MaxValue),
            (ushort)way, (ushort)shape, (ushort)Math.Clamp(bedSteps, 0, ushort.MaxValue));
    }

    // So that a ray does not jump over a ditch that no sample around it draws.
    internal static DitchAxisSample Nearby(double edgeMm, int marginMm) =>
        new(0, 0, (ushort)(Math.Min(byte.MaxValue, 1 + (int)((marginMm - Math.Min(edgeMm, marginMm)) / 10)) << 8), 0);
}

/// <summary>The field of the ditches over one chunk.</summary>
public sealed class DitchAxisTile
{
    private readonly DitchAxisSample[] _samples;

    internal DitchAxisTile(int samplesPerSide, int baseBedUnits, DitchAxisSample[] samples) =>
        (SamplesPerSide, BaseBedUnits, _samples) = (samplesPerSide, baseBedUnits, samples);

    public int SamplesPerSide { get; }

    /// <summary>The level the beds of the samples are counted from, in the units of the relief.</summary>
    public int BaseBedUnits { get; }

    /// <summary>Row by row.</summary>
    public ReadOnlySpan<DitchAxisSample> Samples => _samples;
}

/// <summary>
/// Working room to make a tile: in every sample the nearest ditch of each turn, and from them the one the sample speaks
/// of.
/// </summary>
internal sealed class DitchAxisRuling
{
    /// <summary>How many ditches near one another are told apart.</summary>
    public const int Turns = 4;

    private readonly DitchAxisSettings _settings;
    private readonly int _perSide;
    // A sample draws the points of the squares around it: none lies further than their diagonal.
    private readonly double _reachMm;
    private readonly Nearest[] _nearest;
    private readonly DitchAxisMeasure[] _chosen;
    private readonly DitchAxisShape?[] _of;

    public DitchAxisRuling(DitchAxisSettings settings, int perSide)
    {
        (_settings, _perSide, _reachMm) = (settings, perSide, ReachMm(settings.SampleMm));
        _nearest = new Nearest[perSide * perSide * Turns];
        (_chosen, _of) = (new DitchAxisMeasure[perSide * perSide], new DitchAxisShape?[perSide * perSide]);
    }

    public static double ReachMm(int sampleMm) => sampleMm * Math.Sqrt(2);

    /// <returns>Null when no ditch comes within the margin of the chunk.</returns>
    public DitchAxisTile? Make(long westMm, long northMm, IReadOnlyList<DitchAxisShape> shapes)
    {
        // Only where its samples lie is taken from the chunk of the other field, which has a bank of its own.
        var chunk = new DugChunk(
            westMm, northMm, _perSide, new DugFieldSettings(_settings.SampleMm, _settings.MarginMm, 0, 0));
        Array.Clear(_nearest);
        var isReached = false;
        foreach (var shape in shapes)
        {
            isReached |= Offer(shape, in chunk);
        }

        if (!isReached)
        {
            return null;
        }

        Choose(in chunk);

        return Encode();
    }

    private bool Offer(DitchAxisShape shape, in DugChunk chunk)
    {
        var (westMm, northMm) = (chunk.WestMm, chunk.NorthMm);
        var reach = shape.RadiusMm + _settings.MarginMm;
        var side = (long)(_perSide - 1) * _settings.SampleMm;
        if (shape.East + reach < westMm || shape.West - reach > westMm + side
            || shape.South + reach < northMm || shape.North - reach > northMm + side)
        {
            return false;
        }

        var isReached = false;
        for (var chord = 0; chord < shape.ChordCount; chord++)
        {
            isReached |= OfferChord(shape, chord, in chunk);
        }

        return isReached;
    }

    private bool OfferChord(DitchAxisShape shape, int chord, in DugChunk chunk)
    {
        var (from, to) = shape.Ends(chord);
        var reach = (long)Math.Ceiling(shape.RadiusMm) + _settings.MarginMm;
        if (!chunk.Square.IsReachedBy(from, to, reach))
        {
            return false;
        }

        var (west, east) = chunk.SamplesBetween(Math.Min(from.X, to.X) - reach, Math.Max(from.X, to.X) + reach, chunk.WestMm);
        var (north, south) = chunk.SamplesBetween(Math.Min(from.Z, to.Z) - reach, Math.Max(from.Z, to.Z) + reach, chunk.NorthMm);
        var isReached = false;
        for (var z = north; z <= south; z++)
        {
            for (var x = west; x <= east; x++)
            {
                var squared = shape.SquaredToAxis(
                    chord, chunk.WestMm + ((long)x * chunk.SampleMm), chunk.NorthMm + ((long)z * chunk.SampleMm));
                if (squared > reach * reach)
                {
                    continue;
                }

                ref var held = ref _nearest[(((z * _perSide) + x) * Turns) + shape.Turn];
                var edge = Math.Sqrt(squared) - shape.RadiusMm;
                if (held.Shape is null || edge < held.EdgeMm)
                {
                    (held, isReached) = (new Nearest(shape, chord, edge), true);
                }
            }
        }

        return isReached;
    }

    private void Choose(in DugChunk chunk)
    {
        var (westMm, northMm) = (chunk.WestMm, chunk.NorthMm);
        for (var i = 0; i < _chosen.Length; i++)
        {
            var (x, z) = (i % _perSide, i / _perSide);
            var atX = westMm + ((long)x * _settings.SampleMm);
            var atZ = northMm + ((long)z * _settings.SampleMm);
            // Of the samples of the map, not of the tile, so that both sides of a border take the same turn.
            var turn = (int)((atX / _settings.SampleMm) & 1) + (2 * (int)((atZ / _settings.SampleMm) & 1));
            (_chosen[i], _of[i]) = ChooseAt(i, turn, atX, atZ);
        }
    }

    // Where several are within reach, each sample takes the one of its turn, in groups of 2 x 2: the four corners of any
    // square then speak of up to four ditches and none is lost. Without one of its turn, the one that shows most.
    private (DitchAxisMeasure Measure, DitchAxisShape? Shape) ChooseAt(int sample, int turn, long atX, long atZ)
    {
        (DitchAxisMeasure Measure, DitchAxisShape? Shape) chosen = default;
        for (var other = 0; other < Turns; other++)
        {
            ref readonly var held = ref _nearest[(sample * Turns) + other];
            if (held.Shape is not { } shape)
            {
                continue;
            }

            var measure = shape.Measure(held.Chord, atX, atZ);
            if (other == turn && measure.EdgeMm < _reachMm)
            {
                return (measure, shape);
            }

            if (chosen.Shape is null || IsAhead(measure, shape, chosen.Measure, chosen.Shape))
            {
                chosen = (measure, shape);
            }
        }

        return chosen;
    }

    // Inside both, the deeper one.
    private static bool IsAhead(
        in DitchAxisMeasure one, DitchAxisShape shape, in DitchAxisMeasure other, DitchAxisShape otherShape) =>
        one.EdgeMm < 0 && other.EdgeMm < 0
            ? shape.BedUnits(one.AlongMm) < otherShape.BedUnits(other.AlongMm)
            : one.EdgeMm < other.EdgeMm;

    private DitchAxisTile Encode()
    {
        var baseBed = BaseBed();
        var samples = new DitchAxisSample[_chosen.Length];
        for (var i = 0; i < samples.Length; i++)
        {
            if (_of[i] is not { } shape)
            {
                continue;
            }

            ref readonly var measure = ref _chosen[i];
            samples[i] = measure.EdgeMm < _reachMm
                ? DitchAxisSample.Drawing(measure, shape.RadiusMm, shape.Turn, BedSteps(shape, measure) - (baseBed / DitchAxisSample.BedStepUnits))
                : DitchAxisSample.Nearby(measure.EdgeMm, _settings.MarginMm);
        }

        return new DitchAxisTile(_perSide, baseBed, samples);
    }

    // A whole number of steps, and every bed is rounded before it is counted from here: two tiles then say the same level.
    private int BaseBed()
    {
        int? lowest = null;
        for (var i = 0; i < _chosen.Length; i++)
        {
            if (_of[i] is { } shape && _chosen[i].EdgeMm < _reachMm)
            {
                lowest = Math.Min(lowest ?? int.MaxValue, BedSteps(shape, _chosen[i]));
            }
        }

        return (lowest ?? 0) * DitchAxisSample.BedStepUnits;
    }

    private static int BedSteps(DitchAxisShape shape, in DitchAxisMeasure measure) =>
        (int)Math.Round(shape.BedUnits(measure.AlongMm) / (double)DitchAxisSample.BedStepUnits);

    private readonly record struct Nearest(DitchAxisShape? Shape, int Chord, double EdgeMm);
}
