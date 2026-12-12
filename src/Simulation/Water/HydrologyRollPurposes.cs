using System;
using System.Collections.Generic;
using TheGrass.Simulation.Randomness;

namespace TheGrass.Simulation.Water;

/// <summary>The roll purposes of hydrology, declared once.</summary>
public sealed class HydrologyRollPurposes
{
    /// <summary>First day of the spring flood. Word A of the key is the year; B and C are unused.</summary>
    public const string FloodPeakDayId = "hydrology.flood_peak_day";

    /// <summary>What the game declares to the registry.</summary>
    public static IReadOnlyList<string> TextIds { get; } = [FloodPeakDayId];

    public HydrologyRollPurposes(RollPurposeRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ForFloodPeakDay = registry.Get(FloodPeakDayId);
    }

    public RollPurpose ForFloodPeakDay { get; }
}
