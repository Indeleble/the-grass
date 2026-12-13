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

/// <summary>What reaches one cell, in the order the twin adds it.</summary>
public sealed record CellWaterArrivals(CellIndex Cell, IReadOnlyList<WaterArrival> Arrivals);

/// <summary>
/// The sources of a step, applied before its first substep (ADR-0020 D7): what is taken from each cell comes out
/// of the water it had when the step started, short water is shared in the same fraction, and only then do the
/// transfers and the deposits arrive.
/// </summary>
public static class WaterSources
{
    public static IReadOnlyList<CellWaterRequests> RequestsByCell(WaterStepInput input) =>
        throw new NotImplementedException();

    public static IReadOnlyList<CellWaterArrivals> ArrivalsByCell(WaterStepInput input) =>
        throw new NotImplementedException();

    // One entry that takes from a cell: a withdrawal or a transfer, at its position in its own list.
    private readonly record struct Request(int Cell, int System, long Requester, int Units, bool IsTransfer, int Position);

    /// <exception cref="ArgumentOutOfRangeException">An entry on a cell beyond the map.</exception>
    internal static void ThrowIfBeyondTheMap(GridShape shape, WaterStepInput input)
    {
        foreach (var cell in Cells(input).Concat(input.Outlets))
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(cell.Value, shape.CellCount, nameof(input));
        }
    }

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
        Take(state, Requests(input), served);

        // Every extraction is out before anything arrives, whatever the order of the cells.
        for (var i = 0; i < input.Transfers.Count; i++)
        {
            Add(state, input.Transfers[i].Destination, served.Transfers[i]);
        }

        foreach (var deposit in input.Deposits.Concat(input.RiverInflows))
        {
            Add(state, deposit.Cell, deposit.Units);
        }

        Fall(state, input.Rain);

        return served;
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

    // The edited cells count too: their chunk has to be computed (agua-nucleo §8).
    private static IEnumerable<CellIndex> Cells(WaterStepInput input)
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

            requests.Add(new Request(take.Cell.Value, take.System, take.Requester, take.Units, false, i));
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
        new(move.Source.Value, move.System, move.Requester, move.Units, true, position);

    private static void Take(WaterState state, List<Request> requests, ServedWater served)
    {
        var first = 0;
        while (first < requests.Count)
        {
            var end = first;
            var requested = 0L;
            while (end < requests.Count && requests[end].Cell == requests[first].Cell)
            {
                requested += requests[end++].Units;
            }

            var cell = new CellIndex(requests[first].Cell);
            var water = state.WaterAt(cell);
            var total = (int)Math.Min(requested, water);
            Share(CollectionsMarshal.AsSpan(requests)[first..end], total, requested, served);
            state.SetWater(cell, water - total);
            first = end;
        }
    }

    // Each entry gets its fraction rounded down, and the units left over go one by one in canonical order. A
    // cell that serves everything leaves none over.
    private static void Share(ReadOnlySpan<Request> ofCell, int total, long requested, ServedWater served)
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
