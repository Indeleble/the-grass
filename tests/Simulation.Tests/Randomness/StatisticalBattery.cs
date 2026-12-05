using System;
using System.Collections.Generic;
using System.Linq;

namespace TheGrass.Simulation.Tests.Randomness;

/// <summary>The part of a key that varies between rolls: entity, day, roll index and third word.</summary>
public readonly record struct SampleKey(ulong Entity, ulong Day, uint Index, ulong ThirdWord = 0);

/// <summary>
/// The components of a key that take consecutive values together while the others stay fixed: one is an axis,
/// two are a diagonal.
/// </summary>
[Flags]
public enum KeyAxes
{
    Entity = 1,
    Day = 2,
    Index = 4,
    ThirdWord = 8,
}

/// <summary>The 64 bits a source of randomness gives for a key.</summary>
public delegate ulong RollSource(SampleKey key);

/// <summary>One statistic of the battery along some axes, with the range of values it accepts.</summary>
public sealed record Measurement(string Check, KeyAxes Axes, double Statistic, double LowerLimit, double UpperLimit)
{
    public bool Passed => Statistic >= LowerLimit && Statistic <= UpperLimit;
}

/// <summary>Statistical checks of a source of randomness over very regular keys (ADR-0005).</summary>
public static class StatisticalBattery
{
    public const int SampleSize = 1_000_000;

    public const int IntervalCount = 256;

    public const string HighBits = "uniformity of the high bits";

    public const string LowBits = "uniformity of the low bits";

    public const string Correlation = "correlation of neighbors";

    // Technical tolerances of the test, not balance values. They are set by how often an ideal source would
    // exceed them, about once in 10,000: the seed is fixed, so a run never flickers.

    // Chi-square with IntervalCount - 1 = 255 degrees of freedom, lower and upper tail of 1e-4 each. A value
    // below the lower one means intervals filled more evenly than chance fills them.
    private const double MinChiSquare = 179.4;
    private const double MaxChiSquare = 347.7;

    // The correlation of SampleSize independent pairs has a standard deviation of 1/sqrt(SampleSize) = 0.001;
    // four of them leave a two-sided tail of 6e-5.
    private const double MaxCorrelation = 0.004;

    // 8 bits = 256 intervals. The top ones choose the result of the multiply-high reduction of Below; the
    // bottom ones matter to whoever consumes the whole roll.
    private const int HighShift = 64 - 8;
    private const int LowShift = 0;

    // 2^-64: scales a roll to [0, 1] without losing the difference between small neighboring values.
    private const double UnitScale = 1.0 / 18446744073709551616.0;

    /// <summary>Chi-square of the rolls of consecutive keys over equal intervals of the 64-bit range.</summary>
    public static Measurement Uniformity(RollSource source, KeyAxes axes) =>
        ChiSquare(source, axes, HighBits, HighShift);

    /// <summary>The same chi-square over the values of the lowest bits.</summary>
    public static Measurement LowBitsUniformity(RollSource source, KeyAxes axes) =>
        ChiSquare(source, axes, LowBits, LowShift);

    /// <summary>Absolute correlation between the rolls of keys that are neighbors along some axes.</summary>
    public static Measurement NeighborCorrelation(RollSource source, KeyAxes axes)
    {
        // One value more than the sample, so that there are SampleSize pairs of neighbors.
        var values = new double[SampleSize + 1];
        for (var step = 0; step < values.Length; step++)
        {
            values[step] = source(KeyAt(axes, step)) * UnitScale;
        }

        var correlation = Pearson(values.AsSpan(0, SampleSize), values.AsSpan(1, SampleSize));
        return new Measurement(Correlation, axes, Math.Abs(correlation), 0.0, MaxCorrelation);
    }

    /// <summary>Both uniformities along every axis, and the correlation along every axis and diagonal.</summary>
    public static IReadOnlyList<Measurement> Run(RollSource source)
    {
        var axes = Enum.GetValues<KeyAxes>();
        var diagonals = axes.SelectMany(
            first => axes.Where(second => second > first).Select(second => first | second));
        return
        [
            .. axes.Select(axis => Uniformity(source, axis)),
            .. axes.Select(axis => LowBitsUniformity(source, axis)),
            .. axes.Concat(diagonals).Select(each => NeighborCorrelation(source, each)),
        ];
    }

    private static Measurement ChiSquare(RollSource source, KeyAxes axes, string check, int shift)
    {
        var observed = new int[IntervalCount];
        for (var step = 0; step < SampleSize; step++)
        {
            observed[(source(KeyAt(axes, step)) >> shift) % IntervalCount]++;
        }

        const double Expected = (double)SampleSize / IntervalCount;
        var chiSquare = observed.Sum(count => (count - Expected) * (count - Expected) / Expected);
        return new Measurement(check, axes, chiSquare, MinChiSquare, MaxChiSquare);
    }

    // Entities and days count from 1, as ids and dates do; roll indices and unused words count from 0.
    private static SampleKey KeyAt(KeyAxes axes, int step)
    {
        ulong Offset(KeyAxes axis) => axes.HasFlag(axis) ? (ulong)step : 0UL;

        return new SampleKey(
            Entity: 1 + Offset(KeyAxes.Entity),
            Day: 1 + Offset(KeyAxes.Day),
            Index: (uint)Offset(KeyAxes.Index),
            ThirdWord: Offset(KeyAxes.ThirdWord));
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
