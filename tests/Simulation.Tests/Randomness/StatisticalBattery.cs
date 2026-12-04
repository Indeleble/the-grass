using System;
using System.Collections.Generic;
using System.Linq;

namespace TheGrass.Simulation.Tests.Randomness;

/// <summary>The part of a key that varies between rolls: entity, day and roll index.</summary>
public readonly record struct SampleKey(ulong Entity, ulong Day, uint Index);

/// <summary>The component that takes consecutive values while the other two stay fixed.</summary>
public enum KeyAxis
{
    Entity,
    Day,
    Index,
}

/// <summary>The 64 bits a source of randomness gives for a key.</summary>
public delegate ulong RollSource(SampleKey key);

/// <summary>One statistic of the battery along one axis, with the largest value it accepts.</summary>
public sealed record Measurement(KeyAxis Axis, double Statistic, double Limit)
{
    public bool Passed => Statistic <= Limit;
}

/// <summary>Statistical checks of a source of randomness over very regular keys (ADR-0005).</summary>
public static class StatisticalBattery
{
    public const int SampleSize = 1_000_000;

    public const int IntervalCount = 256;

    // Technical tolerances of the test, not balance values. Both are set by how often an ideal source would
    // exceed them, about once in 10,000: the seed is fixed, so a run never flickers.

    // Chi-square with IntervalCount - 1 = 255 degrees of freedom, upper tail of 1e-4.
    private const double MaxChiSquare = 347.7;

    // The correlation of SampleSize independent pairs has a standard deviation of 1/sqrt(SampleSize) = 0.001;
    // four of them leave a two-sided tail of 6e-5.
    private const double MaxCorrelation = 0.004;

    // The top bits choose the interval, as the multiply-high reduction of Below does. 8 bits = 256 intervals.
    private const int IntervalShift = 64 - 8;

    // 2^-64: scales a roll to [0, 1] without losing the difference between small neighboring values.
    private const double UnitScale = 1.0 / 18446744073709551616.0;

    /// <summary>Chi-square of the rolls of consecutive keys over equal intervals of the 64-bit range.</summary>
    public static Measurement Uniformity(RollSource source, KeyAxis axis)
    {
        var observed = new int[IntervalCount];
        for (var step = 0; step < SampleSize; step++)
        {
            observed[source(KeyAt(axis, step)) >> IntervalShift]++;
        }

        const double Expected = (double)SampleSize / IntervalCount;
        var chiSquare = observed.Sum(count => (count - Expected) * (count - Expected) / Expected);
        return new Measurement(axis, chiSquare, MaxChiSquare);
    }

    /// <summary>Absolute correlation between the rolls of keys that are neighbors along an axis.</summary>
    public static Measurement NeighborCorrelation(RollSource source, KeyAxis axis)
    {
        // One value more than the sample, so that there are SampleSize pairs of neighbors.
        var values = new double[SampleSize + 1];
        for (var step = 0; step < values.Length; step++)
        {
            values[step] = source(KeyAt(axis, step)) * UnitScale;
        }

        var correlation = Pearson(values.AsSpan(0, SampleSize), values.AsSpan(1, SampleSize));
        return new Measurement(axis, Math.Abs(correlation), MaxCorrelation);
    }

    /// <summary>Every check along every axis.</summary>
    public static IReadOnlyList<Measurement> Run(RollSource source)
    {
        var axes = Enum.GetValues<KeyAxis>();
        return
        [
            .. axes.Select(axis => Uniformity(source, axis)),
            .. axes.Select(axis => NeighborCorrelation(source, axis)),
        ];
    }

    // Entities and days count from 1, as ids and dates do; roll indices count from 0.
    private static SampleKey KeyAt(KeyAxis axis, int step)
    {
        var first = new SampleKey(Entity: 1, Day: 1, Index: 0);
        return axis switch
        {
            KeyAxis.Entity => first with { Entity = first.Entity + (ulong)step },
            KeyAxis.Day => first with { Day = first.Day + (ulong)step },
            KeyAxis.Index => first with { Index = first.Index + (uint)step },
            _ => throw new ArgumentOutOfRangeException(nameof(axis)),
        };
    }

    private static double Pearson(ReadOnlySpan<double> xs, ReadOnlySpan<double> ys)
    {
        var meanX = Mean(xs);
        var meanY = Mean(ys);
        var covariance = 0.0;
        var varianceX = 0.0;
        var varianceY = 0.0;
        for (var i = 0; i < xs.Length; i++)
        {
            var dx = xs[i] - meanX;
            var dy = ys[i] - meanY;
            covariance += dx * dy;
            varianceX += dx * dx;
            varianceY += dy * dy;
        }

        // A source that never changes divides zero by zero; NaN is within no limit, so it is rejected.
        return covariance / Math.Sqrt(varianceX * varianceY);
    }

    private static double Mean(ReadOnlySpan<double> values)
    {
        var sum = 0.0;
        foreach (var value in values)
        {
            sum += value;
        }

        return sum / values.Length;
    }
}
