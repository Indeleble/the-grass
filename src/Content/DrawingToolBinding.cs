using System;
using System.Collections.Generic;

namespace TheGrass.Content;

/// <summary>The parameters of the snap and of the guides of the drawing tools, as the data says them.</summary>
public sealed record DrawingToolParameters(
    double SnapDistancePx,
    double MaxSnapDistanceM,
    double MaxLayoutMPerPx,
    double AngleStepDeg,
    double GuideDistanceStepM,
    double AutoAngleSnapDeg,
    double GuideVisibleLengthM,
    bool AutoPerpendicularEnabled);

/// <summary>How the parameters of the drawing tools are loaded from data/.</summary>
public static class DrawingToolBinding
{
    /// <summary>The name of the table and of the list that holds its only entry.</summary>
    public const string Name = "drawing";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "game/tools/drawing.jsonc";

    /// <summary>The id of the only entry: a table, and not loose parameters, so that it stays out of the hash.</summary>
    public const string EntryId = "default";

    /// <summary>Presentation data: it stays out of the content set and of its hash (ADR-0007, Decision 11).</summary>
    public static TableBinding Table =>
        TableBinding.Presentation(Name, DataPath, new SchemaMigrations(1), Typed);

    /// <summary>The check between the snap and the spacing of the nodes of the network.</summary>
    public static ICrossValidator Validator => new SnapRules();

    private static DrawingToolParameters Typed(SourceEntry entry, ICollection<ContentError> errors) =>
        throw new NotImplementedException();

    private sealed class SnapRules : ICrossValidator
    {
        public string Id => "drawing.snap";

        public IReadOnlyList<string> Reads => [Name, RoadLimitsBinding.Name];

        public IReadOnlyList<string> RunsAfter => [];

        public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables) => [];
    }
}
