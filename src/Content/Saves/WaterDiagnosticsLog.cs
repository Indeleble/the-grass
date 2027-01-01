using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Water;

namespace TheGrass.Content.Saves;

/// <summary>
/// The lines about the water of a game, written beside its recording (story montaje 047): its balance every so many
/// steps, and the water apart from the river. A line is in the file as soon as it is known.
/// </summary>
public sealed class WaterDiagnosticsLog : IDisposable
{
    // Technical constants: the water is counted in units of 0.1 L, and a cell is placed by its centre.
    private const decimal UnitsPerCubicMetre = 10_000;
    private const decimal MmPerMetre = 1_000;

    private readonly GameSession _session;
    private readonly int _intervalSteps;
    private readonly Func<WaterSheet, IsolatedWaterFound> _isolatedIn;
    private readonly FileStream _file;

    // The simulation thread writes the balances and the pool what the searches find.
    private readonly object _writing = new();

    private Task _search = Task.CompletedTask;
    private long _lastSearchedStep;

    private WaterDiagnosticsLog(
        FileStream file, GameSession session, int intervalSteps, Func<WaterSheet, IsolatedWaterFound> isolatedIn) =>
        (_file, _session, _intervalSteps, _isolatedIn) = (file, session, intervalSteps, isolatedIn);

    /// <summary>Why the log stopped, or null while it goes on.</summary>
    public string? Failure { get; private set; }

    /// <summary>Follows the water of a game from now on.</summary>
    /// <param name="intervalSteps">Steps between two lines of the balance.</param>
    /// <param name="isolatedIn">Finds the water apart from the river; null for the search of the game.</param>
    /// <exception cref="IOException">The file cannot be written.</exception>
    /// <exception cref="UnauthorizedAccessException">As above.</exception>
    public static WaterDiagnosticsLog Start(
        string path, GameSession session, int intervalSteps, Func<WaterSheet, IsolatedWaterFound>? isolatedIn = null)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(intervalSteps);

        // Without a buffer, as the recording: what is written outlives the process.
        var file = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read, bufferSize: 0);
        var log = new WaterDiagnosticsLog(
            file, session, intervalSteps, isolatedIn ?? session.NewIsolatedWaterSearch().In);
        session.FollowWater(new WaterDiagnostics(
            intervalSteps, balance => log.Write(LinesOf(session.Calendar.DayOf(balance.Step), balance)), log.Search));
        return log;
    }

    /// <summary>The line of a balance and, if it does not close, the one that warns of it.</summary>
    public static IReadOnlyList<string> LinesOf(long day, WaterBalance balance)
    {
        var line = Text($"balance day={day} step={balance.Step} total_m3={M3(balance.TotalUnits)} river_m3={M3(balance.RiverUnits)} ")
            + Text($"added_m3={M3(balance.AddedUnits)} outflow_m3={M3(balance.OutflowUnits)} ")
            + Text($"withdrawn_m3={M3(balance.WithdrawnUnits)} discrepancy_m3={M3(balance.DiscrepancyUnits)}");
        return balance.DiscrepancyUnits == 0
            ? [line]
            : [line, Text($"warning water_discrepancy day={day} step={balance.Step} m3={M3(balance.DiscrepancyUnits)}")];
    }

    /// <summary>Waits for the search under way; nothing is written after it.</summary>
    public void Dispose()
    {
        _search.Wait();
        _file.Dispose();
    }

    // On the simulation thread, which does not wait: the search goes over the whole map. The sheets come at each day
    // close and, while there are stockpiles in water, every few steps, when those within an interval are left out.
    private void Search(WaterSheet sheet)
    {
        var closesTheDay = _session.Calendar.DateAt(sheet.Step).SecondOfDay == 0;
        if (Failure is not null || (!closesTheDay && sheet.Step - _lastSearchedStep < _intervalSteps))
        {
            return;
        }

        // A sheet of step 0 is the water the game starts with, on its first day.
        var day = _session.Calendar.DayOf(long.Max(sheet.Step, 1));
        if (!_search.IsCompleted)
        {
            Write([Text($"isolated_water day={day} step={sheet.Step} skipped")]);
            return;
        }

        _lastSearchedStep = sheet.Step;
        _search = Task.Run(() => WriteIsolated(day, sheet));
    }

    // Nobody waits for the search until the game is closed, and nothing it throws may stop the closing.
    private void WriteIsolated(long day, WaterSheet sheet)
    {
        try
        {
            Write([LineOf(day, sheet.Step, _isolatedIn(sheet))]);
        }
#pragma warning disable CA1031 // As the memory running out on a flooded map: the log stops and the game goes on.
        catch (Exception error)
#pragma warning restore CA1031
        {
            Stop(error);
        }
    }

    private static string LineOf(long day, long step, IsolatedWaterFound found) => found.Bodies == 0
        ? Text($"isolated_water day={day} step={step} none")
        : Text($"warning isolated_water day={day} step={step} bodies={found.Bodies} cells={found.Cells} m3={M3(found.Units)} ")
            + Text($"largest_x_m={CentreM(found.LargestCell.X)} largest_z_m={CentreM(found.LargestCell.Z)} ")
            + Text($"largest_m3={M3(found.LargestUnits)}");

    // The game goes on without its log: a failure of the disk is only noted.
    private void Write(IReadOnlyList<string> lines)
    {
        lock (_writing)
        {
            if (Failure is not null)
            {
                return;
            }

            try
            {
                _file.Write(Encoding.UTF8.GetBytes(string.Join('\n', lines) + "\n"));
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or ObjectDisposedException)
            {
                Failure = error.Message;
            }
        }
    }

    private void Stop(Exception error)
    {
        lock (_writing)
        {
            Failure ??= error.Message;
        }
    }

    private static string CentreM(int cell) =>
        (((cell * (decimal)GridResolve.CellSizeMm) + (GridResolve.CellSizeMm / 2)) / MmPerMetre)
            .ToString("0.###", CultureInfo.InvariantCulture);

    private static string M3(long units) => (units / UnitsPerCubicMetre).ToString("F4", CultureInfo.InvariantCulture);

    private static string Text(FormattableString line) => FormattableString.Invariant(line);
}
