using System;
using System.Collections.Generic;
using System.Globalization;
using TheGrass.Presentation.Input;

namespace TheGrass.SimCli;

/// <summary>A command line that SimCli cannot run; the message names the argument.</summary>
internal sealed class UsageException(string message) : Exception(message);

/// <param name="Seed">The seed text as the game would hand it to the simulation; null to take that of the recording.</param>
/// <param name="Recording">The file of a game to play again (story montaje 045); null for a game without orders.</param>
/// <param name="Days">How many days to close.</param>
/// <param name="River">False for a game whose river brings no water (D104).</param>
internal sealed record SimCliOptions(
    string? Seed, string? Recording, int Days, string DataFolder, bool HashEachStep, bool PerSystem, bool River)
{
    private const string SeedOption = "--seed";
    private const string RecordingOption = "--recording";
    private const string DaysOption = "--days";
    private const string DataOption = "--data";
    private const string HashEachStepOption = "--hash-each-step";
    private const string PerSystemOption = "--per-system";
    private const string NoRiverOption = "--no-river";

    // Relative to the working directory: the documented command runs from the root of the repository.
    private const string DefaultDataFolder = "data";

    public const string HelpOption = "--help";

    public const string Usage = $"""
        usage: SimCli {SeedOption} <text> {DaysOption} <count> [options]
               SimCli {RecordingOption} <file> {DaysOption} <count> [options]
          {SeedOption} <text>      seed of the world
          {RecordingOption} <file> play a recorded game again, with its seed and orders
          {DaysOption} <count>     days to close, 1 or more
          {DataOption} <folder>    content folder (default: {DefaultDataFolder})
          {HashEachStepOption}  print the hash of every step, not only of 12:00 and 24:00
          {PerSystemOption}      print the hash of each system after each total
          {NoRiverOption}        the river brings no water
        """;

    /// <exception cref="UsageException">The arguments are not those of <see cref="Usage"/>.</exception>
    public static SimCliOptions Parse(IReadOnlyList<string> arguments)
    {
        var given = Split(arguments);
        if (given.ContainsKey(RecordingOption) && given.ContainsKey(SeedOption))
        {
            throw new UsageException($"argument '{SeedOption}' cannot go with '{RecordingOption}', which has its own seed");
        }

        return new SimCliOptions(
            given.ContainsKey(RecordingOption) ? null : SeedOf(Required(given, SeedOption)),
            given.GetValueOrDefault(RecordingOption),
            DaysOf(Required(given, DaysOption)),
            given.GetValueOrDefault(DataOption) ?? DefaultDataFolder,
            given.ContainsKey(HashEachStepOption),
            given.ContainsKey(PerSystemOption),
            !given.ContainsKey(NoRiverOption));
    }

    // Each option with its value, or with null if it takes none.
    private static Dictionary<string, string?> Split(IReadOnlyList<string> arguments)
    {
        var given = new Dictionary<string, string?>(StringComparer.Ordinal);
        for (var index = 0; index < arguments.Count; index++)
        {
            var name = arguments[index];
            var value = name switch
            {
                SeedOption or RecordingOption or DaysOption or DataOption => ValueAfter(arguments, index++),
                HashEachStepOption or PerSystemOption or NoRiverOption => null,
                _ => throw new UsageException($"unknown argument '{name}'"),
            };
            if (!given.TryAdd(name, value))
            {
                throw new UsageException($"argument '{name}' is repeated");
            }
        }

        return given;
    }

    private static string ValueAfter(IReadOnlyList<string> arguments, int index) =>
        index + 1 < arguments.Count && !arguments[index + 1].StartsWith("--", StringComparison.Ordinal)
            ? arguments[index + 1]
            : throw new UsageException($"argument '{arguments[index]}' needs a value");

    private static string Required(Dictionary<string, string?> given, string name) =>
        given.GetValueOrDefault(name) ?? throw new UsageException($"argument '{name}' is missing");

    private static string SeedOf(string typed)
    {
        try
        {
            return SeedText.Normalise(typed);
        }
        catch (ArgumentException)
        {
            throw new UsageException($"argument '{SeedOption}' is blank or is not valid text");
        }
    }

    private static int DaysOf(string value) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var days) && days > 0
            ? days
            : throw new UsageException($"argument '{DaysOption}' must be a whole number of 1 or more, not '{value}'");
}
