using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Content;

/// <summary>The parameters of the water core that the simulation reads.</summary>
/// <param name="ChunkSideCells">Side of the square chunk that the water and the terrain grid share.</param>
/// <param name="ReadDelaySteps">Steps the view lags behind the solver (R).</param>
/// <param name="CflAlpha">Courant number of the solver (α).</param>
/// <param name="CflSurfaceFactor">Factor on α for the surface flow.</param>
/// <param name="CflChannelFactor">Factor on α for the flow along the ditches.</param>
/// <param name="DiffusionTheta">Weight of the de Almeida diffusion on the surface flow (θ).</param>
/// <param name="MinFlowDepthMetres">A face with a sheet no deeper than this carries no flow.</param>
/// <param name="ActivationPeriodSubsteps">Substeps between two activation passes.</param>
/// <param name="MinSubsteps">Fewest substeps in a step.</param>
/// <param name="GpuBudgetMsPerFrame">Milliseconds of GPU per frame for the water.</param>
/// <param name="StormGpuBudgetMsPerFrame">The same, while a storm is on.</param>
/// <param name="MinChannelFaceLengthMetres">A shorter channel face counts as this long for the water.</param>
public sealed record WaterCoreParameters(
    int ChunkSideCells,
    int ReadDelaySteps,
    Ratio CflAlpha,
    Ratio CflSurfaceFactor,
    Ratio CflChannelFactor,
    Ratio DiffusionTheta,
    Ratio MinFlowDepthMetres,
    int ActivationPeriodSubsteps,
    int MinSubsteps,
    Ratio GpuBudgetMsPerFrame,
    Ratio StormGpuBudgetMsPerFrame,
    Ratio MinChannelFaceLengthMetres) : IContentRecord
{
    public void WriteCanonical(ContentHashWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteInteger(ChunkSideCells);
        writer.WriteInteger(ReadDelaySteps);
        WriteRatio(writer, CflAlpha);
        WriteRatio(writer, CflSurfaceFactor);
        WriteRatio(writer, CflChannelFactor);
        WriteRatio(writer, DiffusionTheta);
        WriteRatio(writer, MinFlowDepthMetres);
        writer.WriteInteger(ActivationPeriodSubsteps);
        writer.WriteInteger(MinSubsteps);
        WriteRatio(writer, GpuBudgetMsPerFrame);
        WriteRatio(writer, StormGpuBudgetMsPerFrame);
        WriteRatio(writer, MinChannelFaceLengthMetres);
    }

    private static void WriteRatio(ContentHashWriter writer, Ratio value)
    {
        writer.WriteInteger(value.Numerator);
        writer.WriteInteger(value.Denominator);
    }
}
