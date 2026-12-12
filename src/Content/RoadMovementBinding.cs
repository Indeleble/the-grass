using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json.Nodes;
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

    public void WriteCanonical(ContentHashWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteInteger(SubstrateSurfaceFactors.Length);
        foreach (var entry in SubstrateSurfaceFactors)
        {
            writer.WriteText(entry.Substrate);
            Write(writer, entry.Factor);
        }

        Write(writer, Mud);
        Write(writer, Wading);
        Write(writer, Paths);
        Write(writer, Footbridge);
        writer.WriteDouble(WaterHysteresisM);
        Write(writer, MaxVegetationSlowdown);
        writer.WriteDouble(MaxTerrainAdjustmentM);
    }

    private static void Write(ContentHashWriter writer, RoadMudParameters mud)
    {
        writer.WriteDouble(mud.MudExcessMm);
        writer.WriteDouble(mud.MudDryingDaysWorld);
        Write(writer, mud.MudFactor);
    }

    private static void Write(ContentHashWriter writer, RoadWadingParameters wading)
    {
        writer.WriteDouble(wading.MaxWadeableDepthM);
        Write(writer, wading.WadingFactor);
    }

    private static void Write(ContentHashWriter writer, RoadPathParameters paths)
    {
        Write(writer, paths.SurfaceFactor);
        Write(writer, paths.InfiltrationFactor);
        Write(writer, paths.UseDecayPerDay);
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
        Write(writer, footbridge.DismantleWorkFraction);
    }

    private static void Write(ContentHashWriter writer, Ratio ratio)
    {
        writer.WriteInteger(ratio.Numerator);
        writer.WriteInteger(ratio.Denominator);
    }
}

/// <summary>How the movement parameters of roads are loaded from data/.</summary>
public static class RoadMovementBinding
{
    /// <summary>The name of the parameters in the content set, and of their only entry.</summary>
    public const string Name = "road_movement";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "logistics/roads/movement.jsonc";

    /// <summary>The file, with its conditions, which its schema cannot write.</summary>
    public static ParameterBinding Parameters =>
        ParameterBinding.Of(Name, DataPath, new SchemaMigrations(1), Typed)
            .CheckedBy(new RoadMovementValidator());

    private static RoadMovementParameters Typed(SourceEntry file, ICollection<ContentError> errors)
    {
        var root = new Section(file, string.Empty, file.Value, errors);
        return new RoadMovementParameters
        {
            SubstrateSurfaceFactors = SurfaceFactors(root),
            Mud = Mud(root.Child("mud")),
            Wading = Wading(root.Child("wading")),
            Paths = Paths(root.Child("paths")),
            Footbridge = Footbridge(root.Child("footbridge")),
            WaterHysteresisM = root.Real("water_hysteresis_m"),
            MaxVegetationSlowdown = root.Factor("max_vegetation_slowdown"),
            MaxTerrainAdjustmentM = root.Real("max_terrain_adjustment_m"),
        };
    }

    // In the order of the ids, so that neither the hash nor whoever reads them depends on that of the file.
    private static ImmutableArray<SubstrateSurfaceFactor> SurfaceFactors(Section root) =>
    [
        .. root.Items("substrate_surface_factors")
            .Select(item => new SubstrateSurfaceFactor(item.Text("substrate"), item.Factor("surface_factor")))
            .OrderBy(entry => entry.Substrate, StringComparer.Ordinal),
    ];

    private static RoadMudParameters Mud(Section mud) => new()
    {
        MudExcessMm = mud.Real("mud_excess_mm"),
        MudDryingDaysWorld = mud.Real("mud_drying_days_world"),
        MudFactor = mud.Factor("mud_factor"),
    };

    private static RoadWadingParameters Wading(Section wading) => new()
    {
        MaxWadeableDepthM = wading.Real("max_wadeable_depth_m"),
        WadingFactor = wading.Factor("wading_factor"),
    };

    private static RoadPathParameters Paths(Section paths) => new()
    {
        SurfaceFactor = paths.Factor("path_surface_factor"),
        InfiltrationFactor = paths.Factor("path_infiltration_factor"),
        UseDecayPerDay = paths.Rate("use_decay_per_day"),
        CreationUse = paths.Real("path_creation_use"),
        ErasureUse = paths.Real("path_erasure_use"),
    };

    private static FootbridgeParameters Footbridge(Section footbridge) => new()
    {
        MaxPierHeightM = footbridge.Real("max_pier_height_m"),
        MinClearanceHeightM = footbridge.Real("min_clearance_height_m"),
        MaxPierSpacingM = footbridge.Real("max_pier_spacing_m"),
        DeckWoodM3PerM = footbridge.Real("deck_wood_m3_per_m"),
        PierWoodM3PerM2 = footbridge.Real("pier_wood_m3_per_m2"),
        DeckBuildHoursPerM = footbridge.Real("deck_build_hours_per_m"),
        PierBuildHoursPerM2 = footbridge.Real("pier_build_hours_per_m2"),
        DismantleWorkFraction = footbridge.Factor("dismantle_work_fraction"),
    };

    /// <summary>One object of the file, which knows where it is to name its fields to the converter.</summary>
    private sealed record Section(
        SourceEntry File, string Pointer, JsonObject Values, ICollection<ContentError> Errors)
    {
        public Section Child(string name) => this with { Pointer = At(name), Values = Values[name]!.AsObject() };

        public IEnumerable<Section> Items(string name) => Values[name]!.AsArray()
            .Select((node, index) => this with { Pointer = $"{At(name)}/{index}", Values = node!.AsObject() });

        public string Text(string name) => Values[name]!.GetValue<string>();

        public double Real(string name)
        {
            if (!File.Quantities.TryReal(At(name), out var real, out var error))
            {
                Errors.Add(error);
            }

            return real;
        }

        public Ratio Factor(string name)
        {
            if (!File.Quantities.TryFactor(At(name), out var factor, out var error))
            {
                Errors.Add(error);
            }

            return factor;
        }

        public Ratio Rate(string name)
        {
            if (!File.Quantities.TryRate(At(name), out var rate, out var error))
            {
                Errors.Add(error);
            }

            return rate;
        }

        private string At(string name) => JsonPointerText.Child(Pointer, name);
    }
}
