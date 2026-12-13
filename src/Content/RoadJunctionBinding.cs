using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Content;

/// <summary>The parameters of road junctions that the simulation reads.</summary>
public sealed record RoadJunctionParameters(JunctionDistanceCurve MinDistance) : IContentRecord
{
    public JunctionShape Shape => throw new NotImplementedException();

    public JunctionAngleLimits Angles => throw new NotImplementedException();

    public int MaxBranches => throw new NotImplementedException();

    public int RampMm => throw new NotImplementedException();

    public void WriteCanonical(ContentHashWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteInteger(MinDistance.Points.Length);
        foreach (var point in MinDistance.Points)
        {
            writer.WriteInteger(point.WidthMm);
            writer.WriteInteger(point.DistanceMm);
        }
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
        ParameterBinding.Of(Name, DataPath, new SchemaMigrations(1), (root, _) => Typed(root.Value))
            .CheckedBy(new CurveRules());

    private static RoadJunctionParameters Typed(JsonObject values) => new(new(
        values[Curve]!.AsArray()
            .Select(point => new JunctionDistancePoint(
                MillimetresOf(point!, Width), MillimetresOf(point!, Distance)))
            .ToArray()));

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
