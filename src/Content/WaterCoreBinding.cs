using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;

namespace TheGrass.Content;

/// <summary>How the parameters of the water core are loaded from data/.</summary>
public static class WaterCoreBinding
{
    /// <summary>The name of the parameters in the content set, and of their only entry.</summary>
    public const string Name = "water_core";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "water/core/core.jsonc";

    internal const string ChunkSide = "chunk_side_cells";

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
            Exact("min_flow_depth_m"),
            Whole("activation_period_substeps"),
            Whole("min_substeps"),
            Exact("gpu_budget_ms_per_frame"),
            Exact("storm_gpu_budget_ms_per_frame"));
    }
}
