using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Time;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Session;

// What terraforming asks of the rest of the game and the root can already answer (story montaje-020a).

/// <summary>The free cell nearest to a point, by a plain walk of the grid.</summary>
// [PREGUNTA: aplicada la recomendada — the spatial index of ADR-0015 takes its place when it exists]
public sealed class GridNearestFreeCell(GridShape shape) : INearestFreeCell
{
    public bool TryFind(long xMm, long zMm, Func<CellIndex, bool> isFree, out CellIndex cell)
    {
        ArgumentNullException.ThrowIfNull(isFree);
        cell = default;
        var nearest = long.MaxValue;
        for (var index = 0; index < shape.CellCount; index++)
        {
            // Strictly nearer, so that a tie stays with the lower cell; and before asking, which is the dear part.
            var candidate = new CellIndex(index);
            var distance = SquaredDistanceMm(candidate, xMm, zMm);
            if (distance < nearest && isFree(candidate))
            {
                nearest = distance;
                cell = candidate;
            }
        }

        return nearest != long.MaxValue;
    }

    private long SquaredDistanceMm(CellIndex index, long xMm, long zMm)
    {
        var cell = shape.CellAt(index);
        var x = ((long)cell.X * GridResolve.CellSizeMm) + (GridResolve.CellSizeMm / 2) - xMm;
        var z = ((long)cell.Z * GridResolve.CellSizeMm) + (GridResolve.CellSizeMm / 2) - zMm;
        return (x * x) + (z * z);
    }
}

/// <summary>The depth of the last sheet the water has published; dry until there is one.</summary>
// [PREGUNTA: aplicada la recomendada — the published sheet is the only per-cell water there is between saves, and
// it is asked for when a day closes: whoever mounts terraforming.underwater (020b) says how often it needs one]
public sealed class PublishedStockpileWater(WaterPublication water) : IStockpileWater
{
    // A unit of measure: a unit of water is an elevation unit (0.1 mm) over one square metre of the cell.
    private const int ElevationUnitsPerMillimetre = Elevation.UnitsPerMetre / 1000;
    private const int UnitsPerMillimetre =
        (int)WaterKernelCoefficients.UnitsPerElevationUnit * ElevationUnitsPerMillimetre;

    // Whole millimetres downwards: rounding up would call water what is not yet seen as water.
    public int DepthMm(CellIndex cell) =>
        water.Sheet is { } sheet ? sheet.Water.Span[cell.Value] / UnitsPerMillimetre : 0;
}

/// <summary>The roads terraforming asks about, whoever they turn out to be: they are mounted after it.</summary>
public sealed class DeferredRoadFootprints(IRoadFootprintReader target) : IRoadFootprintReader
{
    public IRoadFootprintReader Target { get; set; } = target;

    public IReadOnlyList<RoadSegmentFootprint> At(CellIndex cell) => Target.At(cell);

    public bool IsRoad(CellIndex cell) => Target.IsRoad(cell);
}

/// <summary>
/// <c>terraforming.sheet_requests</c>: asks for a sheet while a stockpile lies in a chunk the published summary gives
/// with water, so that <c>terraforming.underwater</c> does not wait for the day to close.
/// </summary>
/// <remarks>
/// The water serves one sheet at a time and the day close needs its own in its step, so nothing is asked for while
/// one of these is on its way, nor closer than R to a close on either side. The step last asked for is state.
/// </remarks>
internal sealed class StockpileSheetRequests(
    Stockpiles stockpiles, GridShape shape, WaterPublication water, Calendar calendar, int delaySteps)
    : IStepProcess, ISavableState
{
    private const int CurrentVersion = 1;

    // The step of the 2c that serves the last request; 0 is never one, as a request is served a step later.
    private long _lastAsked;

    public ProcessDescriptor Descriptor { get; } =
        new("terraforming.sheet_requests", StepPhase.PerStep, Cadence.EveryStep, ["water.publish"], []);

    public string SystemId => "world.terraforming.sheet_requests";

    public int StateVersion => CurrentVersion;

    public void Run(in StepContext context)
    {
        // This step's 2c is over: the next one serves it.
        var served = context.Step + 1;
        var isOneOnItsWay = _lastAsked > 0 && served < _lastAsked + delaySteps;
        if (isOneOnItsWay || !IsClearOfDayCloses(served) || !IsAnyStockpileInWater())
        {
            return;
        }

        water.RequestSheet();
        _lastAsked = served;
    }

    public void WriteState(ICanonicalWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.Write(_lastAsked);
    }

    public ISaveSnapshot CaptureForSave(ISnapshotArena arena) => new Snapshot(_lastAsked);

    public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context)
    {
        ArgumentNullException.ThrowIfNull(reader);
        this.ThrowIfUnreadable(savedStateVersion, CurrentVersion);
        var saved = reader.ReadInt64();
        _lastAsked = saved >= 0
            ? saved
            : throw new InvalidDataException($"The saved sheet request cannot be loaded: it is of step {saved}.");
    }

    public void RebuildDerived(ILoadContext context)
    {
    }

    // A sheet asked for on the step of a close is the same one the close asks for.
    private bool IsClearOfDayCloses(long served)
    {
        // Steps count from 1, and step n ends at the date of n completed steps.
        for (var step = Math.Max(1, served - delaySteps + 1); step < served + delaySteps; step++)
        {
            if (step != served && calendar.DateAt(step).SecondOfDay == 0)
            {
                return false;
            }
        }

        return true;
    }

    private bool IsAnyStockpileInWater()
    {
        if (water.Summary is not { } summary)
        {
            return false;
        }

        foreach (var id in stockpiles.Ids)
        {
            stockpiles.TryGet(id, out var stockpile);
            foreach (var cell in stockpile.Cells)
            {
                if (summary.At(shape.ChunkOf(cell)).WetCells > 0)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private sealed class Snapshot(long lastAsked) : ISaveSnapshot
    {
        public void WriteState(ICanonicalWriter writer) => writer.Write(lastAsked);
    }
}

/// <summary>Waits for logistics: there are no storages but the stockpiles.</summary>
internal sealed class AbsentStoragePort : IStoragePort
{
    private AbsentStoragePort()
    {
    }

    public static AbsentStoragePort Instance { get; } = new();

    public IReadOnlyList<ClearingStore> StoragesOn(IReadOnlyCollection<CellIndex> footprint) => [];

    public bool IsWet(SiteId storage) => false;

    public void Empty(SiteId storage, IReadOnlyCollection<CellIndex> footprint)
    {
    }
}

/// <summary>Carries what is set aside at a stockpile that is emptied, and sets it aside again where it arrives.
/// </summary>
// What is set aside moves as it is held, as a transfer of resources moves it: reservations and commitments keep
// their group.
internal sealed class StoredReservationCarrier(ResourceState resources) : IReservationCarrier
{
    public void Follow(SiteId source, SiteId destination, LotVariant variant, long quantity)
    {
        var sites = resources.Sites;
        var part = sites.HoldAt(source, variant).ShareFor(quantity);
        sites.Unset(source, part);
        new StorageSites(resources).Move(source, destination, variant, quantity);
        sites.Reset(destination, part);
    }
}

/// <summary>No automatic stockpile on a road nor on a stockpile under water.</summary>
public sealed class AutomaticStockpileGround(IRoadFootprintReader roads, Stockpiles stockpiles)
    : IAutomaticStockpileGround
{
    public bool IsRoadOrWetPile(CellIndex cell) => roads.IsRoad(cell) || IsWetStockpile(cell);

    private bool IsWetStockpile(CellIndex cell) =>
        stockpiles.Ids.Any(id =>
            stockpiles.TryGet(id, out var stockpile) && stockpile.IsWet && stockpile.Cells.Contains(cell));
}
