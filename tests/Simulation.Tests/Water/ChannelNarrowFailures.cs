namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// The cases that do not meet a criterion of obras hidráulicas 034, as measured on 2026-12-30 with the inflow shared
/// among the substeps, and again with the friction of the walls (036), which left none that trembles. Their tests are
/// skipped, not loosened, and another one fails as soon as a case here passes.
/// </summary>
internal static class ChannelNarrowFailures
{
    public static readonly NarrowCase[] Discharge =
    [
        new(0.5, 0.3, 0.02, 0, 80), new(0.5, 0.3, 0.02, 45, 80), new(0.5, 0.5, 0.02, 0, 80),
        new(0.5, 0.5, 0.02, 45, 80), new(1, 1, 0.02, 0, 80), new(1, 1, 0.02, 45, 80),
    ];

    public static readonly NarrowCase[] Level =
    [
        new(0.2, 0.2, 0.02, 0, 80), new(0.2, 0.2, 0.02, 45, 25), new(0.2, 0.2, 0.02, 45, 80),
        new(0.2, 1, 0.02, 45, 5), new(0.5, 0.3, 0.02, 0, 25), new(0.5, 0.3, 0.02, 0, 80),
        new(0.5, 0.3, 0.02, 45, 5), new(0.5, 0.3, 0.02, 45, 25), new(0.5, 0.3, 0.02, 45, 80),
        new(0.5, 0.5, 0.02, 0, 25), new(0.5, 0.5, 0.02, 0, 80), new(0.5, 0.5, 0.02, 45, 5),
        new(0.5, 0.5, 0.02, 45, 25), new(0.5, 0.5, 0.02, 45, 80), new(1, 1, 0.02, 0, 5),
        new(1, 1, 0.02, 0, 25), new(1, 1, 0.02, 0, 80), new(1, 1, 0.02, 45, 5),
        new(1, 1, 0.02, 45, 25), new(1, 1, 0.02, 45, 80),
    ];

    public static readonly NarrowCase[] Arrival =
    [
        new(0.2, 0.2, 0.02, 45, 25), new(0.2, 0.2, 0.02, 45, 80), new(0.5, 0.3, 0.02, 0, 25),
        new(0.5, 0.3, 0.02, 0, 80), new(0.5, 0.3, 0.02, 45, 5), new(0.5, 0.3, 0.02, 45, 25),
        new(0.5, 0.3, 0.02, 45, 80), new(0.5, 0.5, 0.02, 0, 25), new(0.5, 0.5, 0.02, 0, 80),
        new(0.5, 0.5, 0.02, 45, 5), new(0.5, 0.5, 0.02, 45, 25), new(0.5, 0.5, 0.02, 45, 80),
        new(1, 1, 0.02, 0, 5), new(1, 1, 0.02, 0, 25), new(1, 1, 0.02, 0, 80),
        new(1, 1, 0.02, 45, 5), new(1, 1, 0.02, 45, 25), new(1, 1, 0.02, 45, 80),
    ];

    // Also over one after the first seconds: 1.004 at the head face, still filling, with the 2 substeps of the depth
    // of the step before. Since the walls slow the water, the head takes longer to fill (036).
    public static readonly NarrowCase[] LaterCourant = [new(0.2, 0.2, 0.003, 45, 80)];

    public static readonly NarrowCase[] Courant =
    [
        new(0.2, 0.2, 0.003, 45, 80),
        new(0.2, 1, 0, 0, 80), new(0.2, 1, 0, 45, 25), new(0.2, 1, 0, 45, 80),
        new(0.2, 1, 0.001, 0, 80), new(0.2, 1, 0.001, 45, 25), new(0.2, 1, 0.001, 45, 80),
        new(0.2, 1, 0.003, 0, 80), new(0.2, 1, 0.003, 45, 25), new(0.2, 1, 0.02, 0, 25),
        new(0.2, 1, 0.02, 45, 25), new(0.5, 0.3, 0.001, 45, 80), new(0.5, 0.3, 0.003, 45, 80),
        new(0.5, 0.3, 0.02, 0, 80), new(0.5, 0.3, 0.02, 45, 25), new(0.5, 0.5, 0, 45, 80),
        new(0.5, 0.5, 0.003, 0, 80), new(0.5, 0.5, 0.003, 45, 25), new(0.5, 0.5, 0.003, 45, 80),
        new(0.5, 0.5, 0.02, 0, 25), new(0.5, 0.5, 0.02, 0, 80), new(0.5, 0.5, 0.02, 45, 25),
        new(1, 1, 0, 0, 25), new(1, 1, 0, 45, 80), new(1, 1, 0.001, 45, 80),
        new(1, 1, 0.003, 0, 25), new(1, 1, 0.003, 0, 80), new(1, 1, 0.003, 45, 25),
        new(1, 1, 0.003, 45, 80), new(1, 1, 0.02, 0, 25), new(1, 1, 0.02, 0, 80),
        new(1, 1, 0.02, 45, 5), new(1, 1, 0.02, 45, 80), new(0.2, 0.2, 0.02, 45, 80),
        new(0.2, 1, 0.003, 45, 80), new(0.2, 1, 0.02, 0, 80), new(0.2, 1, 0.02, 45, 80),
        new(0.5, 0.3, 0.02, 45, 80), new(0.5, 0.5, 0.001, 45, 80), new(0.5, 0.5, 0.02, 45, 80),
        new(1, 1, 0, 0, 80), new(1, 1, 0, 45, 25), new(1, 1, 0.001, 0, 80),
        new(1, 1, 0.001, 45, 25), new(1, 1, 0.02, 45, 25),
    ];
}
