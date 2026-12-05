using System;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;

namespace TheGrass.Simulation.Resources;

/// <summary>
/// Typed definition of a resource. Its text id is the key of its entry in the content table, and the
/// tags and attributes are kept in ordinal order so that the order they were written in does not count.
/// </summary>
public sealed record ResourceDefinition : IContentRecord
{
    // The names of the fields in data/, which is what whoever has to fix an error reads.
    private const string UnitField = "unidad";
    private const string MassField = "masa_por_unidad_kg";

    private readonly ImmutableArray<string> _tags = [];
    private readonly ImmutableArray<ResourceAttributeDefinition> _attributes = [];

    private ResourceDefinition(ResourceUnit unit, Mass massPerUnit)
    {
        Unit = unit;
        MassPerUnit = massPerUnit;
    }

    public ResourceUnit Unit { get; }

    /// <summary>Mass of one unit of the resource, not of one minimum unit.</summary>
    public Mass MassPerUnit { get; }

    public ImmutableArray<string> Tags
    {
        get => _tags;
        init => _tags = value.Sort(StringComparer.Ordinal);
    }

    public ImmutableArray<ResourceAttributeDefinition> Attributes
    {
        get => _attributes;
        init => _attributes = [.. value.OrderBy(attribute => attribute.Id, StringComparer.Ordinal)];
    }

    public static ResourceDefinition Create(string textId, string unitText, Mass massPerUnit)
    {
        var unit = ParseUnit(textId, unitText);
        RejectInvalidMass(textId, unit, massPerUnit);
        return new ResourceDefinition(unit, massPerUnit);
    }

    public void WriteCanonical(ContentHashWriter writer)
    {
        writer.WriteInteger((long)Unit);
        writer.WriteInteger(MassPerUnit.Grams);
        writer.WriteInteger(Tags.Length);
        foreach (var tag in Tags)
        {
            writer.WriteText(tag);
        }

        writer.WriteInteger(Attributes.Length);
        foreach (var attribute in Attributes)
        {
            attribute.WriteCanonical(writer);
        }
    }

    private static ResourceUnit ParseUnit(string textId, string unitText)
    {
        try
        {
            return ResourceUnits.Parse(unitText);
        }
        catch (FormatException error)
        {
            throw new FormatException(Describe(textId, UnitField, error.Message), error);
        }
    }

    private static void RejectInvalidMass(string textId, ResourceUnit unit, Mass massPerUnit)
    {
        if (massPerUnit.Grams <= 0)
        {
            throw new ArgumentException(Describe(textId, MassField, "must be above zero."), nameof(massPerUnit));
        }

        // A kilogram weighs a kilogram: as many grams as minimum units it has.
        if (unit == ResourceUnit.Kilogram && massPerUnit.Grams != unit.MinimumUnitsPerUnit())
        {
            throw new ArgumentException(
                Describe(textId, MassField, "must be 1 in a resource measured in kg."), nameof(massPerUnit));
        }
    }

    private static string Describe(string textId, string field, string reason) =>
        $"Resource '{textId}', field '{field}': {reason}";
}
