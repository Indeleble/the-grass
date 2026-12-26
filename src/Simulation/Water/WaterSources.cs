using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>What the extractions and the transfers of a step got, in the order of their lists.</summary>
internal sealed record ServedWater(int[] Withdrawals, int[] Transfers);

/// <summary>One entry that takes from a cell: a withdrawal or a transfer, at its position in its own list.</summary>
public readonly record struct WaterRequest(int Position, bool IsTransfer, int Units);

/// <summary>The entries that take from one cell, in canonical order.</summary>
public sealed record CellWaterRequests(CellIndex Cell, IReadOnlyList<WaterRequest> Requests);

/// <summary>Where an arrival comes from.</summary>
public enum WaterArrivalKind
{
    Transfer,
    Deposit,
    RiverInflow,
}

/// <summary>Water that reaches a cell: a transfer, a deposit or a river inflow, at its position in its list.</summary>
public readonly record struct WaterArrival(WaterArrivalKind Kind, int Position);

/// <summary>What reaches one cell: the transfers, then the deposits, then the river.</summary>
public sealed record CellWaterArrivals(CellIndex Cell, IReadOnlyList<WaterArrival> Arrivals);

/// <summary>
/// The sources of a step, applied before its first substep (ADR-0020 D7): what is taken from each cell comes out
/// of the water it had when the step started, short water is shared in the same fraction, and only then do the
/// transfers and the deposits arrive.
/// </summary>
public static class WaterSources
{
    /// <summary>
    /// The withdrawals and the transfers of a step grouped by the cell they take from, in canonical order: by
    /// cell, system and requester, the withdrawal first on the same key. Short water is shared within each group.
    /// </summary>
    public static IReadOnlyList<CellWaterRequests> RequestsByCell(WaterStepInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var requests = Requests(input);
        var groups = new List<CellWaterRequests>();
        var first = 0;
        while (first < requests.Count)
        {
            var end = first;
            var ofCell = new List<WaterRequest>();
            while (end < requests.Count && requests[end].Cell == requests[first].Cell)
            {
                ofCell.Add(requests[end++].Entry);
            }

            groups.Add(new CellWaterRequests(new CellIndex(requests[first].Cell), ofCell));
            first = end;
        }

        return groups;
    }

    /// <summary>
    /// What reaches each cell in a step, by ascending cell and within a cell: the discharges of the transfers, then
    /// the deposits, then the river. The twin adds them list by list instead; the water of each cell is the same.
    /// </summary>
    public static IReadOnlyList<CellWaterArrivals> ArrivalsByCell(WaterStepInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var arrivals = new SortedDictionary<int, List<WaterArrival>>();
        void Arrive(CellIndex cell, WaterArrivalKind kind, int position)
        {
            if (!arrivals.TryGetValue(cell.Value, out var ofCell))
            {
                arrivals[cell.Value] = ofCell = [];
            }

            ofCell.Add(new WaterArrival(kind, position));
        }

        for (var i = 0; i < input.Transfers.Count; i++)
        {
            Arrive(input.Transfers[i].Destination, WaterArrivalKind.Transfer, i);
        }

        for (var i = 0; i < input.Deposits.Count; i++)
        {
            Arrive(input.Deposits[i].Cell, WaterArrivalKind.Deposit, i);
        }

        for (var i = 0; i < input.RiverInflows.Count; i++)
        {
            Arrive(input.RiverInflows[i].Cell, WaterArrivalKind.RiverInflow, i);
        }

        return arrivals.Select(pair => new CellWaterArrivals(new CellIndex(pair.Key), pair.Value)).ToList();
    }

    // One entry that takes from a cell, with the cell it takes from.
    private readonly record struct Request(int Cell, WaterRequest Entry);

    /// <summary>Every cell an entry or an outlet names, before anything changes: both solvers check with it.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">An entry on a cell beyond the map.</exception>
    public static void ThrowIfBeyondTheMap(GridShape shape, WaterStepInput input)
    {
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentNullException.ThrowIfNull(input);
        foreach (var cell in Cells(input).Concat(input.Outlets))
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(cell.Value, shape.CellCount, nameof(input));
        }
    }

    /// <summary>
    /// Refuses a step whose arrivals could overflow a cell, before any water moves. It counts what a transfer asks
    /// for, not what it will get, nor what the cell itself gives away: only sheets of some 53 km are refused early.
    /// </summary>
    /// <exception cref="ArgumentException">A cell whose water and arrivals would not fit.</exception>
    internal static void ThrowIfAnyCellWouldOverflow(WaterState state, WaterStepInput input)
    {
        var rain = input.Rain.Sum(fall => (long)fall.UnitsPerCell);
        var cells = ArrivalsByCell(input).Select(toCell => (toCell.Cell, Arriving: rain + Requested(toCell, input)));
        var rained = rain > 0
            ? Enumerable.Range(0, state.Shape.CellCount).Select(cell => (Cell: new CellIndex(cell), Arriving: rain))
            : [];

        foreach (var (cell, arriving) in cells.Concat(rained))
        {
            if (state.WaterAt(cell) + arriving > int.MaxValue)
            {
                throw new ArgumentException($"What reaches cell {cell.Value} would overflow its water.", nameof(input));
            }
        }
    }

    private static long Requested(CellWaterArrivals toCell, WaterStepInput input) =>
        toCell.Arrivals.Sum(arrival => (long)RequestedUnitsOf(arrival, input));

    // What an arrival brings if its source serves it whole.
    private static int RequestedUnitsOf(WaterArrival arrival, WaterStepInput input) =>
        arrival.Kind switch
        {
            WaterArrivalKind.Transfer => input.Transfers[arrival.Position].Units,
            WaterArrivalKind.Deposit => input.Deposits[arrival.Position].Units,
            _ => input.RiverInflows[arrival.Position].Units,
        };

    /// <summary>
    /// Empties the outlet cells: what reaches them leaves the map, so that nothing backs up behind them.
    /// </summary>
    /// <returns>The units that left.</returns>
    internal static long Drain(WaterState state, IReadOnlyList<CellIndex> outlets)
    {
        var left = 0L;
        foreach (var cell in outlets)
        {
            left += state.WaterAt(cell);
            state.SetWater(cell, 0);
        }

        return left;
    }

    /// <summary>The chunks of every entry and every outlet, which are computed even if they were dry.</summary>
    internal static List<int> Chunks(GridShape shape, WaterStepInput input)
    {
        if (input.Rain.Any(fall => fall.UnitsPerCell > 0))
        {
            return Enumerable.Range(0, shape.ChunkCount).ToList();
        }

        var chunks = ChunksOf(shape, Cells(input));
        chunks.AddRange(OutletChunks(shape, input));

        return chunks;
    }

    /// <summary>
    /// The chunks of the outlets, computed at every activation pass: a drain on a chunk left out would empty only
    /// one of the two states, and count the same water twice.
    /// </summary>
    internal static List<int> OutletChunks(GridShape shape, WaterStepInput input) =>
        ChunksOf(shape, input.Outlets);

    private static List<int> ChunksOf(GridShape shape, IEnumerable<CellIndex> cells) =>
        cells.Select(cell => shape.ChunkOf(cell).Value).ToList();

    internal static ServedWater Apply(WaterState state, WaterStepInput input)
    {
        var served = new ServedWater(new int[input.Withdrawals.Count], new int[input.Transfers.Count]);
        foreach (var ofCell in RequestsByCell(input))
        {
            Take(state, ofCell, served);
        }

        // Every extraction is out before anything arrives. The arrivals go in the order of their lists, not grouped by
        // cell: the sum of a cell is the same in any order, and the check before the step already grouped them once
        // and made sure that it fits (m2 of the review r354).
        for (var i = 0; i < input.Transfers.Count; i++)
        {
            Add(state, input.Transfers[i].Destination, served.Transfers[i]);
        }

        Arrive(state, input.Deposits);
        Arrive(state, input.RiverInflows);
        Fall(state, input.Rain);

        return served;
    }

    private static void Arrive(WaterState state, IReadOnlyList<WaterDeposit> deposits)
    {
        for (var i = 0; i < deposits.Count; i++)
        {
            Add(state, deposits[i].Cell, deposits[i].Units);
        }
    }

    // The climate is regional and uniform: its one region covers every cell.
    private static void Fall(WaterState state, IReadOnlyList<RegionalRain> rain)
    {
        foreach (var fall in rain)
        {
            for (var cell = 0; cell < state.Shape.CellCount; cell++)
            {
                Add(state, new CellIndex(cell), fall.UnitsPerCell);
            }
        }
    }

    /// <summary>Every cell an entry names, outlets aside: both solvers activate their chunks from it. The edited
    /// cells count too, as their chunk has to be computed (agua-nucleo §8).</summary>
    public static IEnumerable<CellIndex> Cells(WaterStepInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        return CellsOfEntries(input);
    }

    private static IEnumerable<CellIndex> CellsOfEntries(WaterStepInput input)
    {
        foreach (var edit in input.ElevationEdits)
        {
            yield return edit.Cell;
        }

        foreach (var withdrawal in input.Withdrawals)
        {
            yield return withdrawal.Cell;
        }

        foreach (var transfer in input.Transfers)
        {
            yield return transfer.Source;
            yield return transfer.Destination;
        }

        foreach (var deposit in input.Deposits.Concat(input.RiverInflows))
        {
            yield return deposit.Cell;
        }
    }

    // Both lists are already in canonical order: merging them keeps it. On the same key, the withdrawal first.
    private static List<Request> Requests(WaterStepInput input)
    {
        var requests = new List<Request>(input.Withdrawals.Count + input.Transfers.Count);
        var transfer = 0;
        for (var i = 0; i < input.Withdrawals.Count; i++)
        {
            var take = input.Withdrawals[i];
            var key = (take.Cell.Value, take.System, take.Requester);
            while (transfer < input.Transfers.Count && KeyOf(input.Transfers[transfer]).CompareTo(key) < 0)
            {
                requests.Add(Of(input.Transfers[transfer], transfer++));
            }

            requests.Add(new Request(take.Cell.Value, new WaterRequest(i, false, take.Units)));
        }

        while (transfer < input.Transfers.Count)
        {
            requests.Add(Of(input.Transfers[transfer], transfer++));
        }

        return requests;
    }

    private static (int Cell, int System, long Requester) KeyOf(WaterTransfer move) =>
        (move.Source.Value, move.System, move.Requester);

    private static Request Of(WaterTransfer move, int position) =>
        new(move.Source.Value, new WaterRequest(position, true, move.Units));

    private static void Take(WaterState state, CellWaterRequests ofCell, ServedWater served)
    {
        var requested = ofCell.Requests.Sum(request => (long)request.Units);
        var water = state.WaterAt(ofCell.Cell);
        var total = (int)Math.Min(requested, water);
        Share(ofCell.Requests, total, requested, served);
        state.SetWater(ofCell.Cell, water - total);
    }

    // Each entry gets its fraction rounded down, and the units left over go one by one in canonical order. A
    // cell that serves everything leaves none over.
    private static void Share(IReadOnlyList<WaterRequest> ofCell, int total, long requested, ServedWater served)
    {
        if (total == 0)
        {
            return;
        }

        var left = total;
        foreach (var request in ofCell)
        {
            left -= Fraction(request.Units, total, requested);
        }

        foreach (var request in ofCell)
        {
            var share = Fraction(request.Units, total, requested);
            if (left > 0 && share < request.Units)
            {
                share++;
                left--;
            }

            var amounts = request.IsTransfer ? served.Transfers : served.Withdrawals;
            amounts[request.Position] = share;
        }
    }

    // Both factors fit in 31 bits, so the product fits in 64.
    private static int Fraction(int units, int total, long requested) => (int)((long)units * total / requested);

    private static void Add(WaterState state, CellIndex cell, int units) =>
        state.SetWater(cell, checked(state.WaterAt(cell) + units));
}
