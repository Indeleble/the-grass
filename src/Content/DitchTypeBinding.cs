using System.Collections.Generic;
using TheGrass.Simulation.HydraulicWorks;

namespace TheGrass.Content;

/// <summary>How the catalogue of ditch types is loaded from data/.</summary>
public static class DitchTypeBinding
{
    /// <summary>The name of the table and of the list that holds its entries.</summary>
    public const string Name = "ditch_types";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "water/hydraulic_works/ditch_types.jsonc";

    public static TableBinding Table => TableBinding.Of(Name, DataPath, new SchemaMigrations(1), Typed);

    /// <summary>What no schema can write between the fields of a type.</summary>
    public static ICrossValidator Validator => new Rules();

    private static DitchType Typed(SourceEntry entry, ICollection<ContentError> errors) => new()
    {
        WidthCm = 0,
        DepthUnits = 0,
        MaxDepthUnits = 0,
        DefaultSlope = default,
        MinCurveRadiusMm = 0,
    };

    private sealed class Rules : ICrossValidator
    {
        public string Id => "ditch_types.depths";

        public IReadOnlyList<string> Reads => [Name];

        public IReadOnlyList<string> RunsAfter => [];

        public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables) => [];
    }
}
