using System;
using System.Diagnostics;
using System.Text;
using TheGrass.Content;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Time;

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
    }

    private static void Run(SimCliOptions options)
    {
        var content = BaseGameContent.Load(options.DataFolder);
        var creating = Stopwatch.StartNew();
        var session = Create(content, options);
        creating.Stop();

        var report = new RunReport(Console.Out, options.PerSystem);
        report.Header(options.Seed, content.Hash, session.Mods, session.AbsentSystems);
        report.River(options.River);

        var running = Stopwatch.StartNew();
        RunDays(session.World, Only<WorldTimeParameters>(content, WorldTimeBinding.Name), options, report);
        running.Stop();

        report.Rejections(session.Rejections);
        report.ModFailures(session.ModFailures);
        report.Violations(session.ConservationViolations);
        report.Timing(creating.Elapsed, running.Elapsed, session.World.StepCount);
    }

    // The size of the map is the only one data/ offers, so the creation cannot turn it down.
    private static GameSession Create(ContentSet content, SimCliOptions options)
    {
        var mapSizeM = Only<MapGenerationData>(content, MapGenerationBinding.Name).River.MapSizeM;
        var delaySteps = Only<WaterCoreParameters>(content, WaterCoreBinding.Name).ReadDelaySteps;
        var request = new NewGameRequest(content, options.Seed, mapSizeM, delaySteps) { River = options.River };
        var created = SessionCreation.Create(request);
        return created.Session
            ?? throw new InvalidOperationException($"No game was created: reason {created.Rejection}.");
    }

    private static T Only<T>(ContentSet content, string table)
        where T : class, IContentRecord
    {
        var records = (IContentTable<T>)content.Tables[table];
        return records.Get(records.IdOf(table));
    }

    private static void RunDays(SimulationWorld world, WorldTimeParameters time, SimCliOptions options, RunReport report)
    {
        var runner = new InlineSimulationRunner(world);
        var calendar = new Calendar(time.WorldStepSeconds, time.DaysPerSeason, time.StartSecondOfDay);
        var closedDays = 0;
        while (closedDays < options.Days)
        {
            runner.Authorize(world.StepCount + 1);
            runner.TryTakeResult(out var result);
            var hash = result.Hash ?? (options.HashEachStep ? world.ComputeHash() : null);
            if (hash is not null)
            {
                report.Hash(closedDays + 1, calendar.DateAt(result.Step), result.Step, hash);
            }

            if (result.ClosedDay)
            {
                closedDays++;
            }
        }
    }
}
