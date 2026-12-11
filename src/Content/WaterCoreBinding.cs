using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;

namespace TheGrass.Content;

/// <summary>The parameters of the water core that the simulation reads.</summary>
/// <param name="ChunkSideCells">Side of the square chunk that the water and the terrain grid share.</param>
/// <param name="ReadDelaySteps">Steps the view lags behind the solver (R).</param>
/// <param name="CflAlpha">Courant number of the solver (α).</param>
/// <param name="CflSurfaceFactor">Factor on α for the surface flow.</param>
/// <param name="DiffusionTheta">Weight of the de Almeida diffusion on the surface flow (θ).</param>
/// <param name="ActivationPeriodSubsteps">Substeps between two activation passes.</param>
/// <param name="MinSubsteps">Fewest substeps in a step.</param>
/// <param name="GpuBudgetMsPerFrame">Milliseconds of GPU per frame for the water.</param>
/// <param name="StormGpuBudgetMsPerFrame">The same, while a storm is on.</param>
public sealed record WaterCoreParameters(
    int ChunkSideCells,
    int ReadDelaySteps,
    Ratio CflAlpha,
    Ratio CflSurfaceFactor,
    Ratio DiffusionTheta,
    int ActivationPeriodSubsteps,
    int MinSubsteps,
    Ratio GpuBudgetMsPerFrame,
    Ratio StormGpuBudgetMsPerFrame) : IContentRecord
{
    public void WriteCanonical(ContentHashWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteInteger(ChunkSideCells);
        writer.WriteInteger(ReadDelaySteps);
        WriteRatio(writer, CflAlpha);
        WriteRatio(writer, CflSurfaceFactor);
        WriteRatio(writer, DiffusionTheta);
        writer.WriteInteger(ActivationPeriodSubsteps);
        writer.WriteInteger(MinSubsteps);
        WriteRatio(writer, GpuBudgetMsPerFrame);
        WriteRatio(writer, StormGpuBudgetMsPerFrame);
    }

    private static void WriteRatio(ContentHashWriter writer, Ratio value)
    {
        writer.WriteInteger(value.Numerator);
        writer.WriteInteger(value.Denominator);
    }
}

/// <summary>How the parameters of the water core are loaded from data/.</summary>
public static class WaterCoreBinding
{
    /// <summary>The name of the parameters in the content set, and of their only entry.</summary>
    public const string Name = "water_core";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "water/core/core.jsonc";

    private const string ChunkSide = "chunk_side_cells";

    public static ParameterBinding Parameters =>
        ParameterBinding.Of(Name, DataPath, new SchemaMigrations(1), (root, errors) => Typed(root, errors));

    private static WaterCoreParameters Typed(SourceEntry root, ICollection<ContentError> errors)
    {
        // The schema has fixed the types and ranges; a number is read exact, and an integer may be written as '16.0'.
        int Whole(string name) => (int)root.Value[name]!.GetValue<decimal>();
        Ratio Exact(string name)
        {
            if (root.Quantities.TryFactor($"/{name}", out var value, out var error))
            {
                return value;
            }

            errors.Add(error);
            return default;
        }

        return new WaterCoreParameters(
            Whole(ChunkSide),
            Whole("read_delay_steps"),
            Exact("cfl_alpha"),
            Exact("cfl_surface_factor"),
            Exact("diffusion_theta"),
            Whole("activation_period_substeps"),
            Whole("min_substeps"),
            Exact("gpu_budget_ms_per_frame"),
            Exact("storm_gpu_budget_ms_per_frame"));
    }
}
