using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace TheGrass.Presentation.Tools;

/// <summary>One part of the plan as the check sees it: its class and the keys of its texts (class, reasons).</summary>
public sealed record PlanPartState(PlanMarkClass Class, IReadOnlyList<string> Texts);

/// <summary>What the visual check of the roads records of the plan after a scenario (story 064, CA-H064-3).</summary>
/// <param name="CutFailure">Why the plan could not be cut into pieces, or null.</param>
public sealed record PlanStateSnapshot(
    IReadOnlyList<PlanMarkClass> PieceClasses, IReadOnlyList<PlanPartState> Parts, string? CutFailure)
{
    public int Pieces => PieceClasses.Count;

    public bool CutFailed => CutFailure is not null;

    /// <summary>The keys of the reasons of every part, once each and in order (the reasons are the texts that are not a class).</summary>
    public IReadOnlyList<string> Reasons =>
        [.. Parts.SelectMany(part => part.Texts).Where(text => text.StartsWith(PlanStateDump.ReasonPrefix, StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];
}

/// <summary>
/// The state of the plan written as JSON, and checked against the numbers of <c>tests/visual/esperado/</c> without any
/// image (CA-H064-3). Only what the expected file names is compared, so a scenario asserts just what it is about.
/// </summary>
public static class PlanStateDump
{
    /// <summary>Technical value: the keys of the reasons of the tools share this beginning (see <c>PlanMarkModel</c>).</summary>
    public const string ReasonPrefix = "tools.reason.";

    private const string PiecesName = "pieces";
    private const string PartsName = "parts";
    private const string ReasonsName = "reasons";
    private const string CutFailedName = "cut_failed";

    public static PlanStateSnapshot Of(IReadOnlyList<PlanMark> marks, PlanPieceSet pieces, string? cutFailure)
    {
        ArgumentNullException.ThrowIfNull(marks);
        ArgumentNullException.ThrowIfNull(pieces);
        return new PlanStateSnapshot(
            [.. pieces.Pieces.Select(piece => piece.Class)],
            [.. marks.Select(mark => new PlanPartState(mark.Class, [.. mark.Texts.Select(text => text.Value)]))],
            cutFailure);
    }

    public static string ToJson(PlanStateSnapshot state)
    {
        ArgumentNullException.ThrowIfNull(state);
        using var stream = new MemoryStream();
        using (var json = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            json.WriteStartObject();
            json.WriteNumber(PiecesName, state.Pieces);
            WriteStrings(json, "piece_classes", state.PieceClasses.Select(ClassName));
            json.WriteStartArray(PartsName);
            foreach (var part in state.Parts)
            {
                json.WriteStartObject();
                json.WriteString("class", ClassName(part.Class));
                WriteStrings(json, "texts", part.Texts);
                json.WriteEndObject();
            }

            json.WriteEndArray();
            json.WriteBoolean(CutFailedName, state.CutFailed);
            json.WriteString("cut_failure", state.CutFailure);
            json.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    /// <returns>One line per value the expected JSON names and the state does not have; empty if all match.</returns>
    /// <exception cref="FormatException">The expected file is not valid JSON.</exception>
    public static IReadOnlyList<string> Mismatches(PlanStateSnapshot state, string expectedJson)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(expectedJson);
        try
        {
            using var expected = JsonDocument.Parse(expectedJson);
            return [.. expected.RootElement.EnumerateObject().Select(value => MismatchOf(state, value)).OfType<string>()];
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException)
        {
            throw new FormatException($"The expected state is not valid: {error.Message}", error);
        }
    }

    private static string? MismatchOf(PlanStateSnapshot state, JsonProperty expected) => expected.Name switch
    {
        PiecesName => Compare(PiecesName, expected.Value.GetInt32().ToString(Invariant), state.Pieces.ToString(Invariant)),
        PartsName => Compare(PartsName, ListOf(Strings(expected.Value)), ListOf(state.Parts.Select(part => ClassName(part.Class)))),
        ReasonsName => Compare(ReasonsName, ListOf(Strings(expected.Value).Order(StringComparer.Ordinal)), ListOf(state.Reasons)),
        CutFailedName => CutMismatch(expected.Value.GetBoolean(), state),
        _ => $"unknown expectation '{expected.Name}'",
    };

    private static string? CutMismatch(bool expected, PlanStateSnapshot state) =>
        expected == state.CutFailed ? null
        : $"{CutFailedName}: expected {BooleanName(expected)}, got {BooleanName(state.CutFailed)}"
            + (state.CutFailure is { } failure ? $" ({failure})" : string.Empty);

    private static string? Compare(string name, string expected, string actual) =>
        string.Equals(expected, actual, StringComparison.Ordinal) ? null : $"{name}: expected {expected}, got {actual}";

    private static IEnumerable<string> Strings(JsonElement array) =>
        array.EnumerateArray().Select(item => item.GetString() ?? string.Empty);

    private static string ListOf(IEnumerable<string> items) => $"[{string.Join(", ", items)}]";

    private static string ClassName(PlanMarkClass value) => value.ToString();

    private static string BooleanName(bool value) => value ? "true" : "false";

    private static System.Globalization.CultureInfo Invariant => System.Globalization.CultureInfo.InvariantCulture;

    private static void WriteStrings(Utf8JsonWriter json, string name, IEnumerable<string> values)
    {
        json.WriteStartArray(name);
        foreach (var value in values)
        {
            json.WriteStringValue(value);
        }

        json.WriteEndArray();
    }
}
