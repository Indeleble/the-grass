using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>
/// The channel (ADR-0009 D2): a sine-generated curve, heading omega * sin(2 pi s / M), laid in the frame of the
/// valley axis, straight at the map edges and about the start curve. The bounds that keep it inside the dry bed
/// and within the sinuosity limit are arithmetic ones, so no decision compares a transcendental result.
/// </summary>
internal sealed class RiverChannel
{
    // Spacing of the polyline: the side of a cell. Technical, not a design value.
    private const double SampleM = 2;

    private readonly double[] _abscissas;

    private RiverChannel(Polyline line, double[] abscissas)
    {
        Line = line;
        _abscissas = abscissas;
    }

    public Polyline Line { get; }

    /// <summary>The distance along the valley axis of a vertex, which gives its height.</summary>
    public double ValleyAbscissaAt(int index) => _abscissas[index];

    public static RiverChannel Build(ValleyAxis axis, MapGenerationData data, double bankFlatWidthM, Rolls rolls)
    {
        var offsets = Offsets(axis, data, Limits.Of(axis, data, bankFlatWidthM), rolls);
        var points = new MapPoint[offsets.Count];
        var abscissas = new double[offsets.Count];
        for (var i = 0; i < offsets.Count; i++)
        {
            var (abscissa, aside) = offsets[i];
            abscissas[i] = abscissa;
            points[i] = axis.PointAt(abscissa, aside);
        }

        return new RiverChannel(new Polyline(points), abscissas);
    }

    // The channel as (distance along the valley axis, distance to its side), from upstream down.
    private static List<(double T, double V)> Offsets(
        ValleyAxis axis, MapGenerationData data, Limits limits, Rolls rolls)
    {
        var shape = data.TechnicalShape;
        var edge = data.River.RiverStraightEdgeLengthM;
        var end = axis.Line.Length;
        var apexFrom = axis.ApexAbscissa - (shape.ChannelStraightApexLengthM / 2);
        var apexTo = axis.ApexAbscissa + (shape.ChannelStraightApexLengthM / 2);

        var offsets = new List<(double T, double V)> { (0, 0) };
        GoStraight(offsets, edge);
        for (ulong wave = 0; ; wave++)
        {
            var advance = rolls.Uniform(shape.MinChannelWavelengthM, shape.MaxChannelWavelengthM, wave, 0);
            var from = offsets[^1].T;
            if (from + advance > end - edge)
            {
                break;
            }

            if (from + advance > apexFrom && from < apexTo)
            {
                GoStraight(offsets, apexTo);
                continue;
            }

            var omega = rolls.Uniform(shape.MinChannelOmegaRad, shape.MaxChannelOmegaRad, wave, 1);
            var side = rolls.Coin(wave, 2) ? 1 : -1;
            AddWave(offsets, advance, side * limits.Bounded(omega, advance));
        }

        GoStraight(offsets, end);
        return offsets;
    }

    private static void GoStraight(List<(double T, double V)> offsets, double to)
    {
        while (offsets[^1].T < to)
        {
            offsets.Add((Math.Min(offsets[^1].T + SampleM, to), 0));
        }
    }

    // One period that advances exactly "advance" metres along the axis and comes back to it.
    private static void AddWave(List<(double T, double V)> offsets, double advance, double omega)
    {
        var steps = (int)Math.Ceiling(advance / (SampleM * Limits.LeastAdvance(omega)));

        // Each step as (advance, side) per metre of channel. DetMath takes angles from 0 to a full turn, so the
        // heading is evaluated by its size and its side restored.
        var headings = new (double Along, double Aside)[steps];
        var mean = 0.0;
        for (var i = 0; i < steps; i++)
        {
            var heading = omega * DetMath.Sin(2 * Math.PI * (i + 0.5) / steps);
            var size = Math.Abs(heading);
            headings[i] = (DetMath.Cos(size), Math.CopySign(DetMath.Sin(size), heading));
            mean += headings[i].Along / steps;
        }

        var step = advance / mean / steps;
        var (start, aside) = offsets[^1];
        var along = start;
        for (var i = 0; i < steps - 1; i++)
        {
            along += step * headings[i].Along;
            aside += step * headings[i].Aside;
            offsets.Add((along, aside));
        }

        offsets.Add((start + advance, 0));
    }

    // The widest heading a wave may have, from two facts: a wave of heading w advances at least 1 - w^2/4 of
    // its length (cos x >= 1 - x^2/2), and strays at most w * length / pi from the axis (sin x <= x).
    private readonly record struct Limits(double MaxAside, double MaxStretch)
    {
        public static Limits Of(ValleyAxis axis, MapGenerationData data, double bankFlatWidthM)
        {
            var aside = (data.Valley.DryBedWidthM / 2) - (data.River.ChannelWidthM / 2)
                - bankFlatWidthM - data.TechnicalShape.ChannelMarginM;

            // The channel may be longer than the axis by its waves; the outside of a bend lengthens it too.
            var line = axis.Line;
            var straight = line[0].DistanceTo(line[line.Count - 1]);
            var outside = 1 + (Math.Max(aside, 0) / data.TechnicalShape.MinCurveRadiusM);
            return new Limits(aside, data.River.MaxSinuosity * straight / (line.Length * outside));
        }

        public static double LeastAdvance(double omega) => 1 - (omega * omega / 4);

        public double Bounded(double omega, double advance)
        {
            if (MaxAside <= 0 || MaxStretch <= 1)
            {
                return 0;
            }

            // Beyond a right angle the channel would turn back and could touch itself.
            var heading = Math.Min(omega, Math.PI / 2);
            heading = Math.Min(heading, 2 * DetMath.Sqrt(1 - (1 / MaxStretch)));
            var strays = heading * advance / (Math.PI * LeastAdvance(heading));

            // The bound grows faster than the heading, so scaling the heading down is enough.
            return strays > MaxAside ? heading * MaxAside / strays : heading;
        }
    }
}
