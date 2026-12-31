namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// The cases that do not meet a criterion of obras hidráulicas 034, as measured on 2026-12-31 with each channel taking
/// its share of the water of the ditch (054), which left none off the backwater curve. Their tests are
/// skipped, not loosened, and another one fails as soon as a case here passes.
/// </summary>
internal static class ChannelNarrowFailures
{
    // They carry their inflow, but 1.5 m³/s from the first second into a dry head cell of 2 m² splash 10 and 98 L.
    public static readonly NarrowCase[] Discharge = [new(1, 1, 0.02, 0, 80), new(1, 1, 0.02, 45, 80)];

    // 1.8 min against 1.3 to 1.5, and 1.2 to 1.3 against 1: the share of the donor still holds the front.
    public static readonly NarrowCase[] Arrival =
    [
        new(1, 1, 0.02, 0, 25), new(1, 1, 0.02, 0, 80), new(1, 1, 0.02, 45, 25), new(1, 1, 0.02, 45, 80),
    ];

    // Also over one after the first seconds, up to 1.23: the planner counts the wave and not the speed of the water,
    // which the quarter of the donor used to hold back. Still water, discharge, level and mass hold in all of them.
    public static readonly NarrowCase[] LaterCourant =
    [
        new(0.2, 0.2, 0.02, 0, 80), new(0.5, 0.3, 0, 45, 80),
        new(0.2, 1, 0.001, 45, 25), new(0.2, 1, 0.02, 45, 5), new(0.5, 0.3, 0.001, 45, 80),
        new(0.5, 0.5, 0.001, 0, 80), new(0.5, 0.5, 0.003, 45, 25), new(0.5, 0.5, 0.02, 0, 25),
        new(0.5, 0.5, 0.02, 0, 80), new(0.5, 0.5, 0.02, 45, 25), new(0.5, 0.5, 0.02, 45, 80),
        new(1, 1, 0, 0, 25), new(1, 1, 0, 0, 80), new(1, 1, 0, 45, 25), new(1, 1, 0, 45, 80),
        new(1, 1, 0.001, 0, 25), new(1, 1, 0.001, 45, 80), new(1, 1, 0.003, 0, 25), new(1, 1, 0.003, 45, 5),
        new(1, 1, 0.003, 45, 25), new(1, 1, 0.003, 45, 80), new(1, 1, 0.02, 0, 25), new(1, 1, 0.02, 0, 80),
        new(1, 1, 0.02, 45, 25), new(1, 1, 0.02, 45, 80),
    ];

    public static readonly NarrowCase[] Courant =
    [
        new(0.2, 0.2, 0.02, 0, 80), new(0.5, 0.3, 0, 45, 80),
        new(0.2, 0.2, 0.02, 45, 80), new(0.2, 1, 0, 0, 80), new(0.2, 1, 0, 45, 25), new(0.2, 1, 0, 45, 80),
        new(0.2, 1, 0.001, 0, 80), new(0.2, 1, 0.001, 45, 25), new(0.2, 1, 0.001, 45, 80),
        new(0.2, 1, 0.003, 0, 80), new(0.2, 1, 0.003, 45, 25), new(0.2, 1, 0.003, 45, 80),
        new(0.2, 1, 0.02, 0, 25), new(0.2, 1, 0.02, 0, 80), new(0.2, 1, 0.02, 45, 5), new(0.2, 1, 0.02, 45, 25),
        new(0.2, 1, 0.02, 45, 80), new(0.5, 0.3, 0.001, 45, 80), new(0.5, 0.3, 0.003, 45, 80),
        new(0.5, 0.3, 0.02, 0, 80), new(0.5, 0.3, 0.02, 45, 25), new(0.5, 0.3, 0.02, 45, 80),
        new(0.5, 0.5, 0, 45, 80), new(0.5, 0.5, 0.001, 0, 80), new(0.5, 0.5, 0.001, 45, 80),
        new(0.5, 0.5, 0.003, 0, 80), new(0.5, 0.5, 0.003, 45, 25), new(0.5, 0.5, 0.003, 45, 80),
        new(0.5, 0.5, 0.02, 0, 25), new(0.5, 0.5, 0.02, 0, 80), new(0.5, 0.5, 0.02, 45, 25),
        new(0.5, 0.5, 0.02, 45, 80), new(1, 1, 0, 0, 25), new(1, 1, 0, 0, 80), new(1, 1, 0, 45, 25),
        new(1, 1, 0, 45, 80), new(1, 1, 0.001, 0, 25), new(1, 1, 0.001, 0, 80), new(1, 1, 0.001, 45, 25),
        new(1, 1, 0.001, 45, 80), new(1, 1, 0.003, 0, 25), new(1, 1, 0.003, 0, 80), new(1, 1, 0.003, 45, 5),
        new(1, 1, 0.003, 45, 25), new(1, 1, 0.003, 45, 80), new(1, 1, 0.02, 0, 25), new(1, 1, 0.02, 0, 80),
        new(1, 1, 0.02, 45, 5), new(1, 1, 0.02, 45, 25), new(1, 1, 0.02, 45, 80),
    ];
}
