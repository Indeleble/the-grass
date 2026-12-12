using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using TheGrass.Content;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Time;

namespace TheGrass.SimCli;

/// <summary>
/// Runs the simulation without a window on the inline runner, with the same step code as the game (ADR-0002 D7).
/// The world is the clock, the command queue and the loaded content until there are systems.
/// </summary>
internal static class Program
{
    private const int InvalidData = 1;
    private const int BadUsage = 2;

    // The day bands of world time, which bound the sleep and work slots, are not in data/ yet: until they are,
    // every minute is taken as a limit, so this run does not check that rule.
    // [PREGUNTA: aplicada la recomendada, no copiar en el código los límites propuestos de las franjas]
    private static readonly int[] BandLimitsNotInData = [.. Enumerable.Range(0, 24 * 60).Select(minute => minute * 60)];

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
        var content = LoadContent(options.DataFolder);
        var report = new RunReport(Console.Out, options.PerSystem);
        report.Header(options.Seed, content.Hash);

        var table = (IContentTable<WorldTimeParameters>)content.Tables[WorldTimeBinding.Name];
        var time = table.Get(table.IdOf(WorldTimeBinding.Name));
        var types = new CommandTypeRegistry(time.WorldStepSeconds);
        types.Close();
        var queue = new CommandQueue(types, new EmitterTable([], []));
        var world = new SimulationWorld(new SimulationStep(time, queue, []), new CommandCodecs(types), []);

        var clock = Stopwatch.StartNew();
        RunDays(world, time, options, report);
        clock.Stop();

        report.Rejections(queue.Rejections);
        report.Timing(clock.Elapsed, world.StepCount);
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

    // Every binding of the base game: a file of data/ without one makes the load fail.
    private static ContentSet LoadContent(string folder)
    {
        IReadOnlyList<TableBinding> tables =
        [
            SubstrateBinding.Table,
            SpeciesBinding.Table,
            RoadTypeBinding.Table,
            RoadSurfaceBinding.Table,
            .. ResourceCatalogBinding.Tables,
            ResourceCatalogBinding.ReturnForms,
        ];
        IReadOnlyList<ParameterBinding> parameters =
        [
            WorldTimeBinding.Parameters,
            LifecycleBinding.Parameters(),
            LifecycleBinding.Names,
            NeedsDefinitionValidator.Needs,
            NeedsDefinitionValidator.Schedule(BandLimitsNotInData),
            TextBinding.Parameters,
            RoadJunctionBinding.Parameters,
            WaterCoreBinding.Parameters,
            MapGenerationBinding.Parameters,
            RoadLimitsBinding.Parameters,
            RoadMovementBinding.Parameters,
        ];
        IReadOnlyList<ICrossValidator> validators = [new ResourceCrossValidator(), new RoadTypeValidator(), new RoadSurfaceValidator()];
        return new ContentLoader(folder, tables, validators, parameters: parameters).Load();
    }
}
