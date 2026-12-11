using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Tests.Resources;

internal static class ResourceFixtures
{
    private static readonly Mass SomeMass = new(1_000_000);

    public static ContentTable<ResourceDefinition> Catalogue(params string[] extraIds)
    {
        var earth = ResourceDefinition.Create("earth", "m3", SomeMass) with
        {
            Attributes =
            [
                new DiscreteAttributeDefinition("substrate", ["clay", "silt"]),
                new DiscreteAttributeDefinition("soil", ["with", "without"]),
                new ContinuousAttributeDefinition("organic_pct", 0, 100),
                new ContinuousAttributeDefinition("ph", 0, 14),
            ],
        };
        var grain = ResourceDefinition.Create("grain", "m3", SomeMass) with
        {
            Attributes = [new ContinuousAttributeDefinition("quality", 0, 10)],
        };
        var entries = new List<ContentEntry<ResourceDefinition>>
        {
            Entry("earth", earth),
            Entry("grain", grain),
            Entry("stone", ResourceDefinition.Create("stone", "m3", SomeMass)),
            Entry("wood", ResourceDefinition.Create("wood", "m3", SomeMass)),
        };
        entries.AddRange(extraIds.Select(id => Entry(id, ResourceDefinition.Create(id, "m3", SomeMass))));
        return new ContentTable<ResourceDefinition>(entries);
    }

    /// <summary>A new site of the kind; a pile needs a cell, and one test makes only one this way.</summary>
    public static SiteId CreateOfKind(this ResourceSites sites, SiteKind kind) =>
        kind == SiteKind.Pile ? sites.CreatePile(new CellIndex(0)) : sites.Create(kind);

    /// <summary>Cubic centimetres of an amount written in cubic metres.</summary>
    public static long CubicMetres(string amount) =>
        ResourceUnit.CubicMetre.ToMinimumUnits(Ratio.ParseDecimal(amount));

    private static ContentEntry<ResourceDefinition> Entry(string id, ResourceDefinition definition) =>
        new(id, definition, "base");
}

/// <summary>Resolves the saved ids against a catalogue, as a load would.</summary>
internal sealed class CatalogueLoadContext(IContentTable<ResourceDefinition> resources) : ILoadContext
{
    public SaveHeader Header => throw new System.NotSupportedException("This test gives no header.");

    public int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds) =>
        savedTextIds.Select(resources.IdOf).ToArray();
}
