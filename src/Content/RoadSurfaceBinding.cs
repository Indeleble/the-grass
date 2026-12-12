using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;

namespace TheGrass.Content;

/// <summary>How much one substrate slows down or helps whoever walks across it (roads F1).</summary>
public sealed record RoadSurface(Ratio SurfaceFactor) : IContentRecord
{
    public void WriteCanonical(ContentHashWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteInteger(SurfaceFactor.Numerator);
        writer.WriteInteger(SurfaceFactor.Denominator);
    }
}

/// <summary>How the surface factors of the substrates are loaded from data/.</summary>
public static class RoadSurfaceBinding
{
    /// <summary>The name of the table and of the list that holds its entries.</summary>
    public const string Name = "road_surfaces";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "logistics/roads/surfaces.jsonc";

    public static TableBinding Table => TableBinding.Of(Name, DataPath, new SchemaMigrations(1), Typed);

    private static RoadSurface Typed(SourceEntry entry, ICollection<ContentError> errors)
    {
        if (!entry.Quantities.TryFactor($"{entry.EntryPointer}/surface_factor", out var factor, out var error))
        {
            errors.Add(error);
        }

        return new RoadSurface(factor);
    }
}

/// <summary>Every substrate, of the base game or of a mod, has its surface factor.</summary>
public sealed class RoadSurfaceValidator : ICrossValidator
{
    public string Id => "road_surfaces.complete";

    public IReadOnlyList<string> Reads => [RoadSurfaceBinding.Name, SubstrateBinding.Name];

    public IReadOnlyList<string> RunsAfter => [];

    public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
    {
        ArgumentNullException.ThrowIfNull(tables);
        var surfaces = tables[RoadSurfaceBinding.Name];
        var report = new FileReport(surfaces.File, surfaces.Document);
        var withFactor = ReferenceValidator.IdsOf(RoadSurfaceBinding.Name, surfaces);
        return ReferenceValidator.IdsOf(SubstrateBinding.Name, tables[SubstrateBinding.Name])
            .Where(substrate => !withFactor.Contains(substrate))
            .Order(StringComparer.Ordinal)
            .Select(substrate => report.At(
                JsonPointerText.Child(string.Empty, RoadSurfaceBinding.Name),
                $"substrate '{substrate}' has no surface factor"));
    }
}
