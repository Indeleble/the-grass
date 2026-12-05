using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using TheGrass.Simulation.Time;

namespace TheGrass.Content;

/// <summary>How the parameters of world time are loaded from data/. Both members must be given to the loader.</summary>
public static class WorldTimeBinding
{
    /// <summary>The name of the parameters in the content set, and of their only entry.</summary>
    public const string Name = "tiempo";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "partida/tiempo/tiempo.jsonc";

    private const string WorldStep = "paso_mundo_s";
    private const string MaxStepsPerSecond = "pasos_por_s_max";
    private const string DaysPerSeason = "dias_por_estacion";
    private const string StartTime = "hora_inicio_h";

    // The shape of «hh:mm» and the units of time: universal constants.
    private const int TimeOfDayLength = 5;
    private const int ColonAt = 2;
    private const int SecondsPerMinute = 60;
    private const int MinutesPerHour = 60;
    private const int MinutesPerDay = 24 * MinutesPerHour;

    // ADR-0002 D1: a step must split half an hour, and therefore also a whole day.
    private const int SecondsPerHalfHour = 1_800;

    public static ParameterBinding Parameters =>
        ParameterBinding.Of(Name, DataPath, new SchemaMigrations(1), (root, _) => Typed(root.Value));

    /// <summary>The rules between the values that a schema cannot write.</summary>
    public static ICrossValidator Validator { get; } = new StepRules();

    /// <summary>Reads a time of day written as «hh:mm», from 00:00 to 24:00, as exact seconds of world.</summary>
    public static bool TryParseTimeOfDay(string text, out int secondOfDay)
    {
        ArgumentNullException.ThrowIfNull(text);
        secondOfDay = 0;
        if (text.Length != TimeOfDayLength || text[ColonAt] != ':'
            || !TryReadTwoDigits(text.AsSpan(0, ColonAt), out var hours)
            || !TryReadTwoDigits(text.AsSpan(ColonAt + 1), out var minutes))
        {
            return false;
        }

        var minuteOfDay = (hours * MinutesPerHour) + minutes;
        if (minutes >= MinutesPerHour || minuteOfDay > MinutesPerDay)
        {
            return false;
        }

        secondOfDay = minuteOfDay * SecondsPerMinute;
        return true;
    }

    // int.TryParse would let a trailing null character through.
    private static bool TryReadTwoDigits(ReadOnlySpan<char> text, out int value)
    {
        var areDigits = char.IsAsciiDigit(text[0]) && char.IsAsciiDigit(text[1]);
        value = areDigits ? ((text[0] - '0') * 10) + (text[1] - '0') : 0;
        return areDigits;
    }

    private static WorldTimeParameters Typed(JsonObject values) => new(
        IntegerOf(values, WorldStep),
        IntegerOf(values, MaxStepsPerSecond),
        IntegerOf(values, DaysPerSeason),
        TryParseTimeOfDay(TextOf(values, StartTime), out var start)
            ? start
            : throw new InvalidOperationException("The start time was not validated: the loader lacks the validator."));

    // The schema has bounded it; an integer may still be written as «60.0», which only decimal reads.
    private static int IntegerOf(JsonNode values, string name) => (int)values[name]!.GetValue<decimal>();

    private static string TextOf(JsonNode values, string name) => values[name]!.GetValue<string>();

    private sealed class StepRules : ICrossValidator
    {
        public string Id => "tiempo.paso";

        public IReadOnlyList<string> Reads => [Name];

        public IReadOnlyList<string> RunsAfter => [];

        public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables)
        {
            var data = tables[Name];
            var values = data.Document.Root!;
            var step = IntegerOf(values, WorldStep);
            var stepSplitsHalfAnHour = SecondsPerHalfHour % step == 0;
            if (!stepSplitsHalfAnHour)
            {
                yield return ErrorAt(data, WorldStep, "debe dividir 1800 s, y con ello también 86400 s");
            }

            if (!TryParseTimeOfDay(TextOf(values, StartTime), out var start))
            {
                yield return ErrorAt(data, StartTime, "debe ser una hora «hh:mm»");
            }
            else if (stepSplitsHalfAnHour && start % step != 0)
            {
                yield return ErrorAt(data, StartTime, $"debe ser múltiplo de «{WorldStep}»");
            }
        }

        private static ContentError ErrorAt(ContentFile data, string name, string reason) =>
            new FileReport(data.File, data.Document).At(JsonPointerText.Child(string.Empty, name), reason);
    }
}
