using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using TheGrass.Content;
using TheGrass.Content.Saves;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Session;

namespace TheGrass.SimCli;

/// <summary>
/// Creates a game as the game does (ADR-0029 D1) and runs it without a window on the inline runner (ADR-0002 D7).
/// </summary>
internal static class Program
{
    private const int InvalidData = 1;
    private const int BadUsage = 2;

    private static int Main(string[] arguments)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        if (arguments is [SimCliOptions.HelpOption])
        {
            Console.WriteLine(SimCliOptions.Usage);
            return 0;
        }

        try
        {
            Run(SimCliOptions.Parse(arguments));
            return 0;
        }
        catch (UsageException error)
        {
            Console.Error.WriteLine($"error: {error.Message}");
            Console.Error.WriteLine(SimCliOptions.Usage);
            return BadUsage;
        }
        catch (ContentLoadException error)
        {
            foreach (var fault in error.Errors)
            {
                Console.Error.WriteLine($"error: {fault}");
            }

            return InvalidData;
        }
        catch (RecordingException error)
        {
            Console.Error.WriteLine($"error: {error.Message}");
            return InvalidData;
        }
    }

    private static void Run(SimCliOptions options)
    {
        var recording = options.Recording is { } path ? ReadRecording(path) : null;
        var seed = recording?.Header.Seed ?? options.Seed!;
        var content = BaseGameContent.Load(options.DataFolder);
        WarnOf(recording, content.Hash);
        var creating = Stopwatch.StartNew();
        var session = Create(content, seed, options);
        var replay = recording is null ? null : ReplayOf(session, recording, options.Recording!);
        creating.Stop();

        var report = new RunReport(Console.Out, options.PerSystem);
        report.Header(seed, content.Hash, session.Mods, session.AbsentSystems);
        report.River(options.River);

        var running = Stopwatch.StartNew();
        RunDays(session, replay, options, report);
        running.Stop();

        if (replay is not null)
        {
            report.Replay(replay, replay.DifferencesIn(session.OrderLog));
        }

        report.Rejections(session.Rejections);
        report.ModFailures(session.ModFailures);
        report.Violations(session.ConservationViolations);
        report.Timing(creating.Elapsed, running.Elapsed, session.World.StepCount);
    }

    private static GameRecording ReadRecording(string path)
    {
        try
        {
            return GameRecording.Read(path);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            throw new RecordingException(path, error);
        }
    }

    // An order of a mod that is not loaded here cannot be read.
    private static OrderLogReplay ReplayOf(GameSession session, GameRecording recording, string path)
    {
        try
        {
            return session.ReplayOf(recording.Orders);
        }
        catch (InvalidDataException error)
        {
            throw new RecordingException(path, error);
        }
    }

    // What does not keep it from being repeated, but may give another game.
    private static void WarnOf(GameRecording? recording, string dataHash)
    {
        if (recording is null)
        {
            return;
        }

        Console.Error.WriteLine($"recording: build={recording.Header.Build}");
        if (recording.Header.DataHash != dataHash)
        {
            Console.Error.WriteLine($"warning: the recording is of data {recording.Header.DataHash} and this is {dataHash}");
        }

        if (recording.IsCutShort)
        {
            Console.Error.WriteLine("warning: the last order of the recording is cut short and is left out");
        }
    }

    private static GameSession Create(ContentSet content, string seed, SimCliOptions options)
    {
        var request = BaseGameContent.NewGame(content, seed) with { River = options.River };
        var created = SessionCreation.Create(request);
        return created.Session
            ?? throw new InvalidOperationException($"No game was created: reason {created.Rejection}.");
    }

    private static void RunDays(GameSession session, OrderLogReplay? replay, SimCliOptions options, RunReport report)
    {
        var world = session.World;
        var runner = new InlineSimulationRunner(world);
        var closedDays = 0;
        while (closedDays < options.Days)
        {
            replay?.FeedStep(world.StepCount + 1, session.PlayerInbox);
            runner.Authorize(world.StepCount + 1);
            runner.TryTakeResult(out var result);
            var hash = result.Hash ?? (options.HashEachStep ? world.ComputeHash() : null);
            if (hash is not null)
            {
                report.Hash(closedDays + 1, session.Calendar.DateAt(result.Step), result.Step, hash);
            }

            if (result.ClosedDay)
            {
                closedDays++;
            }
        }
    }
}

/// <summary>A recording that cannot be repeated; the message names the file.</summary>
internal sealed class RecordingException(string path, Exception cause)
    : Exception($"recording '{path}': {cause.Message}", cause);
