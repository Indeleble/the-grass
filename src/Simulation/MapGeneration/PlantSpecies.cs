using System;
using System.Collections.Immutable;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>
/// One species as the map generation needs it. A provisional contract: the vegetation epic replaces it
/// (generation, "Dependencies").
/// </summary>
public sealed record PlantSpecies : IContentRecord
{
    public required ImmutableArray<string> Substrates { get; init; }

    public required double MinWaterDistanceM { get; init; }

    public required double MaxWaterDistanceM { get; init; }

    public required int MinPlacementAgeYears { get; init; }

    public required int MaxPlacementAgeYears { get; init; }

    public required Volume Timber { get; init; }

    public required Volume Firewood { get; init; }

    public required Volume Residue { get; init; }

    public required bool IsXerophyte { get; init; }

    /// <summary>Food of one adult plant in a season, in natural units.</summary>
    public required Mass AdultFood { get; init; }

    /// <summary>The species of the patch that feeds the colony until the first harvest.</summary>
    public required bool FormsStartPatch { get; init; }

    public void WriteCanonical(ContentHashWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteInteger(Substrates.Length);
        foreach (var substrate in Substrates)
        {
            writer.WriteText(substrate);
        }

        writer.WriteDouble(MinWaterDistanceM);
        writer.WriteDouble(MaxWaterDistanceM);
        writer.WriteInteger(MinPlacementAgeYears);
        writer.WriteInteger(MaxPlacementAgeYears);
        writer.WriteInteger(Timber.CubicCentimetres);
        writer.WriteInteger(Firewood.CubicCentimetres);
        writer.WriteInteger(Residue.CubicCentimetres);
        writer.WriteInteger(IsXerophyte ? 1 : 0);
        writer.WriteInteger(AdultFood.Grams);
        writer.WriteInteger(FormsStartPatch ? 1 : 0);
    }
}
