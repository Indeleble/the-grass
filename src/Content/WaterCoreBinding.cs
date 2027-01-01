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
        ParameterBinding.Of(Name, DataPath, new SchemaMigrations(1), (root, errors) => Typed(root, errors))
            .CheckedBy(new Budgets());

    // A storm never gives the water less time than a calm day, which the schema cannot write.
    private sealed class Budgets : ICrossValidator
    {
        private const string Normal = "gpu_budget_ms_per_frame";

        public string Id => "water_core.budgets";

        public IReadOnlyList<string> Reads => [Name];

        public IReadOnlyList<string> RunsAfter => [];

        public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
        {
            var file = tables[Name];
            var root = file.Document.Root!;
            if (NeedsJson.NumberOf(root, Normal) > NeedsJson.NumberOf(root, "storm_gpu_budget_ms_per_frame"))
            {
                yield return new FileReport(file.File, file.Document)
                    .At($"/{Normal}", $"'{Normal}' must not be above the budget of a storm");
            }
        }
    }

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
            Exact("cfl_channel_factor"),
            Exact("diffusion_theta"),
            Exact("min_flow_depth_m"),
            Whole("activation_period_substeps"),
            Whole("min_substeps"),
            Exact("gpu_budget_ms_per_frame"),
            Exact("storm_gpu_budget_ms_per_frame"),
            Exact("min_channel_face_length_m"));
    }
}
