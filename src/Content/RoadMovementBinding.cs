using System;
using System.Collections.Immutable;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;

namespace TheGrass.Content;

/// <summary>How much a substrate slows down or helps whoever walks on it.</summary>
public sealed record SubstrateSurfaceFactor(string Substrate, Ratio Factor);

/// <summary>When a site turns to mud and what it does to the walker (roads rule 7).</summary>
public sealed record RoadMudParameters
{
    public required double MudExcessMm { get; init; }

    /// <summary>In game days, which the calendar factor does not scale.</summary>
    public required double MudDryingDaysWorld { get; init; }

    public required Ratio MudFactor { get; init; }
}

/// <summary>Crossing shallow water on foot (roads rules 8 and 9).</summary>
public sealed record RoadWadingParameters
{
    public required double MaxWadeableDepthM { get; init; }

    public required Ratio WadingFactor { get; init; }
}

/// <summary>Paths born of use (roads F4 and rule 10).</summary>
public sealed record RoadPathParameters
{
    public required Ratio SurfaceFactor { get; init; }

    public required Ratio InfiltrationFactor { get; init; }

    /// <summary>Share of the use forgotten each game day.</summary>
    public required Ratio UseDecayPerDay { get; init; }

    public required double CreationUse { get; init; }

    public required double ErasureUse { get; init; }
}

/// <summary>The wooden footbridge: heights, piers, wood and work (roads rule 9 and F5).</summary>
public sealed record FootbridgeParameters
{
    public required double MaxPierHeightM { get; init; }

    public required double MinClearanceHeightM { get; init; }

    public required double MaxPierSpacingM { get; init; }

    public required double DeckWoodM3PerM { get; init; }

    public required double PierWoodM3PerM2 { get; init; }

    public required double DeckBuildHoursPerM { get; init; }

    public required double PierBuildHoursPerM2 { get; init; }

    public required Ratio DismantleWorkFraction { get; init; }
}

/// <summary>What the movement of settlers over the terrain and the roads takes from data/.</summary>
public sealed record RoadMovementParameters : IContentRecord
{
    /// <summary>One per substrate, in the order of their ids.</summary>
    public required ImmutableArray<SubstrateSurfaceFactor> SubstrateSurfaceFactors { get; init; }

    public required RoadMudParameters Mud { get; init; }

    public required RoadWadingParameters Wading { get; init; }

    public required RoadPathParameters Paths { get; init; }

    public required FootbridgeParameters Footbridge { get; init; }

    public required double WaterHysteresisM { get; init; }

    public required Ratio MaxVegetationSlowdown { get; init; }

    public required double MaxTerrainAdjustmentM { get; init; }

    public void WriteCanonical(ContentHashWriter writer) => throw new NotImplementedException();
}

/// <summary>How the movement parameters of roads are loaded from data/.</summary>
public static class RoadMovementBinding
{
    /// <summary>The name of the parameters in the content set, and of their only entry.</summary>
    public const string Name = "road_movement";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "logistics/roads/movement.jsonc";

    public static ParameterBinding Parameters => throw new NotImplementedException();
}
