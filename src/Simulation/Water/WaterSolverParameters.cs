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

    /// <summary>Factor on α for the flow along the ditches.</summary>
    public required Ratio CflChannelFactor { get; init; }

    public required int MinSubsteps { get; init; }

    /// <summary>Substeps between two passes that choose the chunks to compute.</summary>
    public required int ActivationPeriodSubsteps { get; init; }

    /// <summary>Weight of the de Almeida diffusion on the surface flow (θ); 1 turns it off.</summary>
    public required Ratio DiffusionTheta { get; init; }

    /// <summary>Manning's n, uniform until the terrain gives it per cell.</summary>
    public required Ratio ManningRoughness { get; init; }

    /// <summary>A face with a sheet no deeper than this carries no flow.</summary>
    public required Ratio MinFlowDepthMetres { get; init; }

    /// <summary>A shorter channel face counts as this long for the water.</summary>
    public required Ratio MinChannelFaceLengthMetres { get; init; }
}
