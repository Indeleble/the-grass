using System;

namespace TheGrass.Simulation.Water;

/// <summary>The water of every cell, in units of 0.1 L, at the end of a step.</summary>
public sealed record WaterSheet(long Step, ReadOnlyMemory<int> Water);

/// <summary>
/// What runs the water of a world step (ADR-0001, "Interfaces"). The simulation owns the state and every rule;
/// a solver only holds the working copy.
/// </summary>
public interface IWaterSolver : IDisposable
{
    /// <summary>Full upload: new game or load. The only way back after a failed <see cref="Advance"/>.</summary>
    void Load(WaterState state);

    /// <summary>Starts a world step with a substep count already fixed by the simulation.</summary>
    /// <exception cref="ArgumentException">An entry whose arrivals could overflow its cell; nothing is touched.</exception>
    /// <exception cref="InvalidOperationException">A failed <see cref="Advance"/> and no <see cref="Load"/> since.</exception>
    void BeginStep(long worldStep, WaterStepInput input, int substeps);

    /// <summary>
    /// Runs at most <paramref name="maxSubsteps"/> of the current step; returns how many remain. If it throws, for
    /// whatever reason, the solver is invalid until <see cref="Load"/>: this and <see cref="BeginStep"/> and
    /// <see cref="ExportState"/> throw <see cref="InvalidOperationException"/>.
    /// </summary>
    int Advance(int maxSubsteps);

    /// <summary>The per-chunk summary of a finished step; false while the readback is in flight.</summary>
    bool TryTakeSummary(long worldStep, out WaterChunkSummary summary);

    /// <summary>Blocking fallback: waiting instead of using another summary keeps determinism.</summary>
    WaterChunkSummary WaitSummary(long worldStep);

    void RequestSheet(long worldStep);

    bool TryTakeSheet(out WaterSheet sheet);

    /// <summary>Blocking fallback for the sheet asked for at <paramref name="worldStep"/>, as for the summary.</summary>
    /// <exception cref="InvalidOperationException">That sheet was not asked for, or its step has not finished.</exception>
    WaterSheet WaitSheet(long worldStep);

    /// <summary>Blocking; only at a step boundary (save, hash).</summary>
    WaterState ExportState();
}
