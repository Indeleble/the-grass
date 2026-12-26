using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Water;

/// <summary>The water of every cell, in units of 0.1 L, at the end of a step.</summary>
public sealed record WaterSheet(long Step, ReadOnlyMemory<int> Water);

/// <summary>
/// What runs the water of a world step (ADR-0001, "Interfaces"). The simulation owns the state and every rule;
/// a solver only holds the working copy.
/// </summary>
/// <remarks>
/// An <see cref="Advance"/> that throws leaves the solver invalid until <see cref="Load"/>, and so may a
/// <see cref="BeginStep"/> or a <see cref="Load"/> that fails half way, or a summary that says the state is invalid.
/// An invalid solver throws <see cref="InvalidOperationException"/> at every other call that steps it, reads it or
/// asks it for something: what it holds is no state, and a request taken in silence would never be answered.
/// </remarks>
public interface IWaterSolver : IDisposable
{
    /// <summary>Full upload: new game or load. The only way back for an invalid solver.</summary>
    /// <exception cref="InvalidOperationException">A valid solver with substeps still to run: loading would drop
    /// half a step without a word, so it changes nothing.</exception>
    void Load(WaterState state);

    /// <summary>Starts a world step with a substep count already fixed by the simulation.</summary>
    /// <exception cref="ArgumentException">An entry whose arrivals could overflow its cell; nothing is touched.</exception>
    /// <exception cref="InvalidOperationException">An invalid solver, or the step before still has substeps to
    /// run.</exception>
    void BeginStep(long worldStep, WaterStepInput input, int substeps);

    /// <summary>
    /// Runs at most <paramref name="maxSubsteps"/> of the current step; returns how many remain. If it throws, for
    /// whatever reason, the solver is invalid: running half a step again would take the sources twice.
    /// </summary>
    int Advance(int maxSubsteps);

    /// <summary>The per-chunk summary of a finished step; false while the readback is in flight.</summary>
    bool TryTakeSummary(long worldStep, out WaterChunkSummary summary);

    /// <summary>Blocking fallback: waiting instead of using another summary keeps determinism.</summary>
    WaterChunkSummary WaitSummary(long worldStep);

    /// <exception cref="InvalidOperationException">A later step has begun since the last <see cref="Load"/>: that
    /// water is gone, and the sheet would never come while its caller waits for it. A step not begun since that load
    /// is not past: its sheet comes when it ends.</exception>
    void RequestSheet(long worldStep);

    bool TryTakeSheet(out WaterSheet sheet);

    /// <summary>Blocking fallback for the sheet asked for at <paramref name="worldStep"/>, as for the summary.</summary>
    /// <exception cref="InvalidOperationException">That sheet was not asked for, or its step has not finished.</exception>
    WaterSheet WaitSheet(long worldStep);

    /// <summary>Blocking; only at a step boundary (save, hash).</summary>
    WaterState ExportState();

    /// <summary>
    /// Whether the solver runs the soil moisture that comes in the input of a step (ADR-0013). To one that does not,
    /// nobody gives soil work.
    /// </summary>
    bool RunsSoilMoisture => false;

    /// <summary>
    /// What each chunk has percolated since the last call, in units of 4,096 f, and starts the sums again (ADR-0013
    /// D2, D3). Only at a step boundary.
    /// </summary>
    /// <exception cref="NotSupportedException">A solver without soil moisture.</exception>
    IReadOnlyList<uint> TakePercolation() =>
        throw new NotSupportedException($"{GetType().Name} does not run the soil moisture.");
}
