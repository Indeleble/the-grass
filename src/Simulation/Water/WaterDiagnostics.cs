using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>The surface water of a stretch of steps, in units of 0.1 L.</summary>
/// <param name="Step">The last step of the stretch, the one the total is of.</param>
/// <param name="TotalUnits">The water on the map at the end of it.</param>
/// <param name="ChangeUnits">How much more there is than at the end of the stretch before.</param>
/// <param name="RiverUnits">What the river brought.</param>
/// <param name="AddedUnits">What fell as rain or was deposited.</param>
/// <param name="OutflowUnits">What left the map through the outlets.</param>
/// <param name="WithdrawnUnits">What the systems took.</param>
public readonly record struct WaterBalance(
    long Step, long TotalUnits, long ChangeUnits, long RiverUnits, long AddedUnits, long OutflowUnits, long WithdrawnUnits)
{
    /// <summary>Water that came from nowhere, or that was lost if it is negative.</summary>
    public long DiscrepancyUnits =>
        ChangeUnits - RiverUnits - AddedUnits + OutflowUnits + WithdrawnUnits;
}

/// <summary>
/// Follows the surface water of a game for the developer (story montaje 047). It only reads what the water already
/// publishes, so it is no state and changes none: neither the hash nor the save know of it.
/// </summary>
/// <param name="intervalSteps">Steps of a stretch.</param>
/// <param name="balance">Told at the end of each stretch, on the simulation thread.</param>
/// <param name="sheet">Told of each sheet of the whole map the water publishes, as the one of each day close.</param>
public sealed class WaterDiagnostics(int intervalSteps, Action<WaterBalance> balance, Action<WaterSheet> sheet)
{
    // What reached the map in the steps whose summary has not been published yet, oldest first.
    private readonly Queue<(long Step, long Units)> _added = [];

    // The last step followed, null until there is a total to start from, and the stretch it belongs to.
    private long? _followed;
    private WaterBalance _stretch;
    private long _unitsAtStart;

    private long? _firstNoted;
    private WaterSheet? _lastSheet;

    /// <summary>Notes what a step was given, and what it publishes, which is of R steps before.</summary>
    internal void Note(WaterStepInput input, int cellCount, long step, WaterPublication publication)
    {
        _firstNoted ??= step;
        _added.Enqueue((step, AddedBy(input, cellCount)));
        if (publication.Summary is { } summary)
        {
            Follow(summary);
        }

        if (publication.Sheet is { } published && !ReferenceEquals(published, _lastSheet))
        {
            _lastSheet = published;
            sheet(published);
        }
    }

    // It starts from the summary of just before the first step noted: what reached the steps before is not known.
    // A game repeats its first summary for R steps.
    private void Follow(WaterChunkSummary summary)
    {
        if (_followed is null)
        {
            if (summary.Step >= _firstNoted - 1)
            {
                _unitsAtStart = VolumeOf(summary);
                _followed = summary.Step;
            }

            return;
        }

        if (summary.Step <= _followed)
        {
            return;
        }

        _followed = summary.Step;
        _stretch = _stretch with
        {
            RiverUnits = _stretch.RiverUnits + summary.RiverInflowUnits,
            AddedUnits = _stretch.AddedUnits + AddedUntil(summary.Step),
            OutflowUnits = _stretch.OutflowUnits + summary.OutflowUnits,
            WithdrawnUnits = _stretch.WithdrawnUnits + summary.ServedWithdrawals.Sum(units => (long)units),
        };
        if (summary.Step % intervalSteps == 0)
        {
            Tell(summary);
        }
    }

    private void Tell(WaterChunkSummary summary)
    {
        var total = VolumeOf(summary);
        balance(_stretch with { Step = summary.Step, TotalUnits = total, ChangeUnits = total - _unitsAtStart });
        _unitsAtStart = total;
        _stretch = default;
    }

    private long AddedUntil(long step)
    {
        var units = 0L;
        while (_added.TryPeek(out var arrival) && arrival.Step <= step)
        {
            units += _added.Dequeue().Units;
        }

        return units;
    }

    // The climate has one region, the whole map (StormRain).
    private static long AddedBy(WaterStepInput input, int cellCount) =>
        input.Deposits.Sum(deposit => (long)deposit.Units) + input.Rain.Sum(rain => (long)rain.UnitsPerCell * cellCount);

    private static long VolumeOf(WaterChunkSummary summary)
    {
        var units = 0L;
        for (var chunk = 0; chunk < summary.ChunkCount; chunk++)
        {
            units += summary.At(new TerrainChunk(chunk)).VolumeUnits;
        }

        return units;
    }
}
