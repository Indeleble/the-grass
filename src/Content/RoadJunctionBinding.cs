using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Content;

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
        Write(writer, MinAngleDeg);
        Write(writer, NarrowRoadMinAngleDeg);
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

    private static void Write(ContentHashWriter writer, Ratio ratio)
    {
        writer.WriteInteger(ratio.Numerator);
        writer.WriteInteger(ratio.Denominator);
    }
}

/// <summary>How the parameters of road junctions are loaded from data/.</summary>
public static class RoadJunctionBinding
{
    /// <summary>The name of the parameters in the content set, and of their only entry.</summary>
    public const string Name = "road_junctions";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "logistics/roads/junctions.jsonc";

    private const string Curve = "min_junction_distance_by_width";
    private const string Width = "width_m";
    private const string Distance = "distance_m";

    private const int MillimetresPerMetre = 1_000;

    /// <summary>The file, with the order of its curve, which its schema cannot write.</summary>
    public static ParameterBinding Parameters =>
        ParameterBinding.Of(Name, DataPath, new SchemaMigrations(1), Typed)
            .CheckedBy(new CurveRules());

    private static RoadJunctionParameters Typed(SourceEntry file, ICollection<ContentError> errors)
    {
        var values = file.Value;
        var toleranceMm = MillimetresOf(values, "geometric_tolerance_m");
        var minimum = Degrees(file, "junction_min_angle_deg", errors);
        var narrowMinimum = Degrees(file, "junction_narrow_min_angle_deg", errors);
        return new RoadJunctionParameters
        {
            MinDistance = CurveOf(values),
            Shape = new(
                MillimetresOf(values, "junction_corner_radius_m"),
                MillimetresOf(values, "max_junction_tangent_m"),
                toleranceMm),
            Angles = new(
                AngleOf(minimum),
                AngleOf(narrowMinimum),
                MillimetresOf(values, "narrow_road_max_width_m"),
                toleranceMm),
            MinAngleDeg = minimum,
            NarrowRoadMinAngleDeg = narrowMinimum,
            MaxBranches = (int)values["max_junction_branches"]!.GetValue<decimal>(),
            RampMm = MillimetresOf(values, "junction_ramp_m"),
        };
    }

    // Degrees that could not be read are already an error of the load, which drops this record.
    private static IntegerAngle AngleOf(Ratio degrees) =>
        degrees.Numerator > 0 ? IntegerAngle.FromDegrees(degrees) : default;

    private static JunctionDistanceCurve CurveOf(JsonObject values) => new(
        values[Curve]!.AsArray()
            .Select(point => new JunctionDistancePoint(
                MillimetresOf(point!, Width), MillimetresOf(point!, Distance)))
            .ToArray());

    // Exact, so that the angle that reaches the hash is the one written.
    private static Ratio Degrees(SourceEntry file, string name, ICollection<ContentError> errors)
    {
        if (!file.Quantities.TryFactor(JsonPointerText.Child(string.Empty, name), out var degrees, out var error))
        {
            errors.Add(error);
        }

        return degrees;
    }

    // Halves away from zero, as the geometry's GeoRound (ADR-0016 D2), which Content cannot see.
    private static int MillimetresOf(JsonNode point, string name) =>
        (int)decimal.Round(
            point[name]!.GetValue<decimal>() * MillimetresPerMetre, MidpointRounding.AwayFromZero);

    private sealed class CurveRules : ICrossValidator
    {
        public string Id => "road_junctions.curve";

        public IReadOnlyList<string> Reads => [Name];

        public IReadOnlyList<string> RunsAfter => [];

        public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
        {
            var data = tables[Name];
            var points = data.Document.Root![Curve]!.AsArray();
            for (var i = 1; i < points.Count; i++)
            {
                if (MillimetresOf(points[i]!, Width) <= MillimetresOf(points[i - 1]!, Width))
                {
                    var pointer = JsonPointerText.Child(
                        JsonPointerText.Child(
                            JsonPointerText.Child(string.Empty, Curve), i.ToString(CultureInfo.InvariantCulture)),
                        Width);
                    yield return new FileReport(data.File, data.Document)
                        .At(pointer, $"'{Width}' must increase by at least a millimetre from point to point");
                }
            }
        }
    }
}
