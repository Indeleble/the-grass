using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Water;

/// <summary>What the water needs from data/ and from the clock, already typed.</summary>
public sealed record WaterSolverParameters
{
    /// <summary>World seconds of one step.</summary>
    public required int StepSeconds { get; init; }

    /// <summary>Courant number of the solver (α).</summary>
    public required Ratio CflAlpha { get; init; }

    /// <summary>Factor on α for the surface flow.</summary>
    public required Ratio CflSurfaceFactor { get; init; }

    public required int MinSubsteps { get; init; }
}
