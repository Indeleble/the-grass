using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;

// Declared here and loaded by the bindings of Content: the composition root reads these tables by the type
// of their records (ADR-0029 D1 and D2), and Simulation does not see Content.
namespace TheGrass.Simulation.Roads;

/// <summary>One type of road the player can lay (roads rules 2 and 13).</summary>
public sealed record RoadType : IContentRecord
{
    public required Ratio SurfaceFactor { get; init; }

    public required double MaxSlopeDeg { get; init; }

    public required double MinCurveRadiusM { get; init; }

    public required double MinWidthM { get; init; }

    public required double MaxWidthM { get; init; }

    public required double BuildHoursPerM2 { get; init; }

    public required Ratio InfiltrationFactor { get; init; }

    /// <summary>True for the type whose sections are footbridges; at most one (roads rule 9).</summary>
    public bool IsFootbridge { get; init; }

    public void WriteCanonical(ContentHashWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        RoadParameterHash.Write(writer, SurfaceFactor);
        writer.WriteDouble(MaxSlopeDeg);
        writer.WriteDouble(MinCurveRadiusM);
        writer.WriteDouble(MinWidthM);
        writer.WriteDouble(MaxWidthM);
        writer.WriteDouble(BuildHoursPerM2);
        RoadParameterHash.Write(writer, InfiltrationFactor);
        writer.WriteInteger(IsFootbridge ? 1 : 0);
    }
}

/// <summary>The parameters of road junctions that the simulation reads.</summary>
public sealed record RoadJunctionParameters : IContentRecord
{
    public required JunctionDistanceCurve MinDistance { get; init; }

    public required JunctionShape Shape { get; init; }

    public required JunctionAngleLimits Angles { get; init; }

    /// <summary>The minimum angle as data/ writes it: the hash cannot see inside <see cref="Angles"/>.</summary>
    public required Ratio MinAngleDeg { get; init; }

    public required Ratio NarrowRoadMinAngleDeg { get; init; }

    public required int MaxBranches { get; init; }

    public required int RampMm { get; init; }

    public void WriteCanonical(ContentHashWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        RoadParameterHash.Write(writer, MinAngleDeg);
        RoadParameterHash.Write(writer, NarrowRoadMinAngleDeg);
        writer.WriteInteger(Angles.NarrowRoadMaxWidthMm);
        writer.WriteInteger(MaxBranches);
        writer.WriteInteger(Shape.CornerRadiusMm);
        writer.WriteInteger(Shape.MaxTangentMm);
        writer.WriteInteger(Shape.ToleranceMm);
        writer.WriteInteger(RampMm);
        writer.WriteInteger(MinDistance.Points.Length);
        foreach (var point in MinDistance.Points)
        {
            writer.WriteInteger(point.WidthMm);
            writer.WriteInteger(point.DistanceMm);
        }
    }
}

/// <summary>When a site turns to mud and what it does to the walker (roads rule 7).</summary>
public sealed record RoadMudParameters
{
    public required double MudExcessMm { get; init; }

    /// <summary>In game days, which the calendar factor does not scale.</summary>
    public required int MudDryingDaysWorld { get; init; }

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

    /// <summary>
    /// Share of the use forgotten each game day. The calendar factor (factor_calendario) does not scale it:
    /// the schema marks it with "x-clock".
    /// </summary>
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
    public required RoadMudParameters Mud { get; init; }

    public required RoadWadingParameters Wading { get; init; }

    public required RoadPathParameters Paths { get; init; }

    public required FootbridgeParameters Footbridge { get; init; }

    public required double WaterHysteresisM { get; init; }

    public required Ratio MaxVegetationSlowdown { get; init; }

    public required double MaxTerrainAdjustmentM { get; init; }

    public required double SmoothingLengthM { get; init; }

    public required double RescueMaxRadiusM { get; init; }

    public required int SiteWaterCadenceSteps { get; init; }

    public void WriteCanonical(ContentHashWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        Write(writer, Mud);
        Write(writer, Wading);
        Write(writer, Paths);
        Write(writer, Footbridge);
        writer.WriteDouble(WaterHysteresisM);
        RoadParameterHash.Write(writer, MaxVegetationSlowdown);
        writer.WriteDouble(MaxTerrainAdjustmentM);
        writer.WriteDouble(SmoothingLengthM);
        writer.WriteDouble(RescueMaxRadiusM);
        writer.WriteInteger(SiteWaterCadenceSteps);
    }

    private static void Write(ContentHashWriter writer, RoadMudParameters mud)
    {
        writer.WriteDouble(mud.MudExcessMm);
        writer.WriteInteger(mud.MudDryingDaysWorld);
        RoadParameterHash.Write(writer, mud.MudFactor);
    }

    private static void Write(ContentHashWriter writer, RoadWadingParameters wading)
    {
        writer.WriteDouble(wading.MaxWadeableDepthM);
        RoadParameterHash.Write(writer, wading.WadingFactor);
    }

    private static void Write(ContentHashWriter writer, RoadPathParameters paths)
    {
        RoadParameterHash.Write(writer, paths.SurfaceFactor);
        RoadParameterHash.Write(writer, paths.InfiltrationFactor);
        RoadParameterHash.Write(writer, paths.UseDecayPerDay);
        writer.WriteDouble(paths.CreationUse);
        writer.WriteDouble(paths.ErasureUse);
    }

    private static void Write(ContentHashWriter writer, FootbridgeParameters footbridge)
    {
        writer.WriteDouble(footbridge.MaxPierHeightM);
        writer.WriteDouble(footbridge.MinClearanceHeightM);
        writer.WriteDouble(footbridge.MaxPierSpacingM);
        writer.WriteDouble(footbridge.DeckWoodM3PerM);
        writer.WriteDouble(footbridge.PierWoodM3PerM2);
        writer.WriteDouble(footbridge.DeckBuildHoursPerM);
        writer.WriteDouble(footbridge.PierBuildHoursPerM2);
        RoadParameterHash.Write(writer, footbridge.DismantleWorkFraction);
    }
}

internal static class RoadParameterHash
{
    public static void Write(ContentHashWriter writer, Ratio ratio)
    {
        writer.WriteInteger(ratio.Numerator);
        writer.WriteInteger(ratio.Denominator);
    }
}
