using System;
using System.Collections.Generic;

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

    /// <summary>Chi-square of the rolls of consecutive keys over equal intervals of the 64-bit range.</summary>
    public static Measurement Uniformity(RollSource source, KeyAxis axis) => throw new NotImplementedException();

    /// <summary>Absolute correlation between the rolls of keys that are neighbors along an axis.</summary>
    public static Measurement NeighborCorrelation(RollSource source, KeyAxis axis) =>
        throw new NotImplementedException();

    /// <summary>Every check along every axis.</summary>
    public static IReadOnlyList<Measurement> Run(RollSource source) => throw new NotImplementedException();
}
