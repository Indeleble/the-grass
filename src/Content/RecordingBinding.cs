using System.Collections.Generic;

namespace TheGrass.Content;

/// <summary>How the games are recorded for the developer (story montaje 046).</summary>
/// <param name="RecordingsKept">How many recordings stay, that of the game under way included.</param>
/// <param name="WaterReportIntervalSteps">World steps between two lines of the water.</param>
public sealed record RecordingParameters(int RecordingsKept, int WaterReportIntervalSteps);

/// <summary>How the parameters of the recordings are loaded from data/.</summary>
public static class RecordingBinding
{
    /// <summary>The name of the table and of the list that holds its only entry.</summary>
    public const string Name = "recording";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "game/recording/recording.jsonc";

    /// <summary>The id of the only entry: a table, and not loose parameters, so that it stays out of the hash.</summary>
    public const string EntryId = "default";

    /// <summary>Presentation data: it stays out of the content set and of its hash (ADR-0007, Decision 11).</summary>
    public static TableBinding Table =>
        TableBinding.Presentation(Name, DataPath, new SchemaMigrations(1), Typed);

    private static RecordingParameters Typed(SourceEntry entry, ICollection<ContentError> errors) =>
        new(IntegerOf(entry, "recordings_kept"), IntegerOf(entry, "water_report_interval_steps"));

    // The schema has bounded it; an integer may still be written as '2.0', which only decimal reads.
    private static int IntegerOf(SourceEntry entry, string name) => (int)entry.Value[name]!.GetValue<decimal>();
}
