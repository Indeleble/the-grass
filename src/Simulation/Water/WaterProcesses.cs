using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>What subphase 2a reads to close the input of a step, besides the requests of the other systems.</summary>
/// <param name="terrain">The effective bed of the edited cells.</param>
/// <param name="terrainChanges">The cells phase 1 changed, published at its close.</param>
/// <param name="rain">The storm of the climate.</param>
/// <param name="river">The water the river brings in each step.</param>
/// <param name="boundary">Where that water enters and where the river leaves the map.</param>
/// <param name="mountedBed">The effective bed of every cell the solver was built on, kept until the first input.</param>
// A class, not a record: a positional record would keep the mounted bed for the whole game (m2 of the review of 048).
public sealed class WaterInputSources(
    ITerrainReader terrain,
    TerrainChangeSet terrainChanges,
    IRainSource rain,
    RiverInflow river,
    RiverBoundary boundary,
    IReadOnlyList<Elevation> mountedBed)
{
    public ITerrainReader Terrain { get; } = terrain;

    public TerrainChangeSet TerrainChanges { get; } = terrainChanges;

    public IRainSource Rain { get; } = rain;

    public RiverInflow River { get; } = river;

    public RiverBoundary Boundary { get; } = boundary;

    /// <summary>What a load left for the first input to send again: cells and channels.</summary>
    internal LoadedEdits Loaded { get; } = new(mountedBed);
}

/// <summary>
/// The cells whose effective bed a load found away from the one the solver was built on: the solver is mounted on the
/// valley of the seed before the save is read, so the works of the save reach it as the edits of the first input
/// after the load (historia 048; ADR-0029 criterion 4). The mounted bed is let go at that first input: it is 4 bytes
/// a cell (16 MB at 4 km) and a load only enters a session that has not stepped.
/// It also notes that the first input owes the whole table of channels (obras hidráulicas 002).
/// </summary>
internal sealed class LoadedEdits(IReadOnlyList<Elevation> mountedBed)
{
    private IReadOnlyList<Elevation>? _mountedBed = mountedBed;
    private CellIndex[] _pending = [];

    // The solver is built without channels and loads only the water, so the first input sends the whole table.
    private bool _everyChannelPending = true;

    /// <summary>Whether the mounted bed has one elevation per cell of <paramref name="shape"/>.</summary>
    public bool IsOf(GridShape shape) => _mountedBed?.Count == shape.CellCount;

    // Ascending by cell, so that the input is the same whatever the map.
    public void NoteLoad(ITerrainReader terrain)
    {
        var mounted = _mountedBed
            ?? throw new InvalidOperationException("A load enters a water that has not stepped yet.");
        var cells = new List<CellIndex>();
        for (var cell = 0; cell < mounted.Count; cell++)
        {
            var index = new CellIndex(cell);
            if (terrain.Effective(index) != mounted[cell])
            {
                cells.Add(index);
            }
        }

        _pending = [.. cells];
        _everyChannelPending = true;
    }

    /// <summary>Whether the next input sends every channel of the grid, once (obras hidráulicas 002).</summary>
    public bool TakeEveryChannel()
    {
        var pending = _everyChannelPending;
        _everyChannelPending = false;
        return pending;
    }

    /// <summary>The cells noted by the last load, once; the mounted bed is no longer needed after it.</summary>
    public CellIndex[] Take()
    {
        _mountedBed = null;
        var pending = _pending;
        _pending = [];
        return pending;
    }
}

/// <summary>
/// The channel edits of an input: the faces phase 1 changed, each with its final state (ADR-0008 D7; ADR-0020 D1),
/// and the open faces of the ditches that the changes of the step open, change or shut (obras hidráulicas 046). It
/// keeps what the solver has, so that a face put and removed within one step sends nothing. Derived, not saved: after
/// a load the whole table goes again.
/// </summary>
/// <param name="minFaceLengthCm">The shortest length a face has for the water.</param>
internal sealed class WaterChannelEdits(int minFaceLengthCm)
{
    // Only looked up by face, never walked: its order does not matter.
    private readonly Dictionary<int, ChannelFace> _sent = [];

    public ChannelEdit[] Of(
        ITerrainReader terrain, ReadOnlySpan<FaceIndex> changed, ReadOnlySpan<CellIndex> changedCells,
        bool everyChannel)
    {
        if (everyChannel)
        {
            return Every(terrain);
        }

        var edits = new List<ChannelEdit>(changed.Length);
        foreach (var face in changed)
        {
            if (terrain.TryGetChannel(face, out var row))
            {
                Send(edits, face, ChannelQuantisation.Of(row, minFaceLengthCm));
            }
        }

        // Without a canal in the water or among the changes there is no open face to look for, and most steps change
        // nothing.
        if (!changed.IsEmpty || (_sent.Count > 0 && !changedCells.IsEmpty))
        {
            UpdateOpenFaces(terrain, FacesNear(terrain.Shape, changed, changedCells), edits);
        }

        return ByFace(edits);
    }

    // The rows of a chunk come by face, but not those of the whole map: they are sorted at the end.
    private ChannelEdit[] Every(ITerrainReader terrain)
    {
        _sent.Clear();
        var edits = new List<ChannelEdit>();
        var faces = new List<FaceIndex>();
        for (var chunk = 0; chunk < terrain.Shape.ChunkCount; chunk++)
        {
            foreach (var row in terrain.Channels(new TerrainChunk(chunk)))
            {
                faces.Add(row.Face);
                Send(edits, row.Face, ChannelQuantisation.Of(row, minFaceLengthCm));
            }
        }

        UpdateOpenFaces(terrain, FacesNear(terrain.Shape, CollectionsMarshal.AsSpan(faces), []), edits);

        return ByFace(edits);
    }

    private void UpdateOpenFaces(ITerrainReader terrain, SortedSet<int> faces, List<ChannelEdit> edits)
    {
        foreach (var value in faces)
        {
            var face = new FaceIndex(value);
            if (terrain.TryGetChannel(face, out _))
            {
                continue;
            }

            if (DitchOpenEnds.Of(terrain, face, minFaceLengthCm) is not { } open)
            {
                if (_sent.Remove(value))
                {
                    edits.Add(ChannelEdit.Removal(face));
                }
            }
            else if (!_sent.TryGetValue(value, out var sent) || sent != open)
            {
                Send(edits, face, open);
            }
        }
    }

    private void Send(List<ChannelEdit> edits, FaceIndex face, ChannelFace channel)
    {
        _sent[face.Value] = channel;
        edits.Add(new ChannelEdit(face, channel));
    }

    // The faces of the changed cells, of the cells of the changed faces and of their neighbours: an end or a corner
    // looks at the cells beside it, and at the canals of the cells beside it.
    private static SortedSet<int> FacesNear(
        GridShape shape, ReadOnlySpan<FaceIndex> changed, ReadOnlySpan<CellIndex> changedCells)
    {
        var seeds = CellsOf(shape, changed, changedCells);
        var cells = new HashSet<int>(seeds);
        Span<int> around = stackalloc int[DitchCells.FacesAroundACell];
        foreach (var seed in seeds)
        {
            foreach (var face in around[..DitchCells.FacesAround(shape, seed, around)])
            {
                cells.Add(face / 2);
                if (DitchCells.TryGetNeighbour(shape, face, out var neighbour))
                {
                    cells.Add(neighbour);
                }
            }
        }

        // Only to fill a sorted set: the order of the walk does not reach the edits.
        var faces = new SortedSet<int>();
        foreach (var cell in cells)
        {
            foreach (var face in around[..DitchCells.FacesAround(shape, cell, around)])
            {
                faces.Add(face);
            }
        }

        return faces;
    }

    // The changed cells and the two of each changed face; some may come twice.
    private static List<int> CellsOf(
        GridShape shape, ReadOnlySpan<FaceIndex> changed, ReadOnlySpan<CellIndex> changedCells)
    {
        var cells = new List<int>(changedCells.Length + (2 * changed.Length));
        foreach (var cell in changedCells)
        {
            cells.Add(cell.Value);
        }

        foreach (var face in changed)
        {
            cells.Add(face.Value / 2);
            if (DitchCells.TryGetNeighbour(shape, face.Value, out var neighbour))
            {
                cells.Add(neighbour);
            }
        }

        return cells;
    }

    private static ChannelEdit[] ByFace(List<ChannelEdit> edits)
    {
        edits.Sort((left, right) => left.Face.Value.CompareTo(right.Face.Value));

        return [.. edits];
    }
}

/// <summary>Water a system asks to put back in a cell, out of what it withdrew and has not returned.</summary>
public readonly record struct WaterReturn(CellIndex Cell, int System, long Requester, int Units);

/// <summary>A transfer the close of a step left out, with the text id of why (historia 049).</summary>
public readonly record struct WaterTransferRejection(WaterTransfer Transfer, string DiagnosticId)
{
    /// <summary>Another transfer of the same source, system and requester went to another destination.</summary>
    public const string SourceRepeated = "water.transfer_source_repeated";

    /// <summary>Its units, added to those of the same key, do not fit in an int (historia 050).</summary>
    public const string UnitsOverflow = "water.transfer_units_overflow";
}

/// <summary>
/// The withdrawals, transfers, deposits and returns the other systems ask for; subphase 2a closes them into the input
/// of its step, in canonical order whatever the order of arrival (ADR-0002 D3; ADR-0020 D7). Two requests with the
/// same key add up; of two transfers with the same source, system and requester but other destinations, the step keeps
/// the first by destination and notes the other in <see cref="RejectedTransfers"/> (historia 049).
/// Kept and closed with the canonical number of each system (<see cref="WaterLedger"/>).
/// </summary>
public sealed class WaterRequests
{
    private readonly WaterLedger _ledger;
    private readonly List<WaterWithdrawal> _withdrawals = [];
    private readonly List<WaterTransfer> _transfers = [];
    private readonly List<WaterDeposit> _deposits = [];
    private readonly List<WaterReturn> _returns = [];

    internal WaterRequests(WaterLedger ledger) => _ledger = ledger;

    /// <summary>
    /// The transfers the last close left out, in canonical order. A diagnostic, like the count of rejected commands:
    /// it is neither saved nor hashed.
    /// </summary>
    public IReadOnlyList<WaterTransferRejection> RejectedTransfers { get; private set; } = [];

    /// <summary>
    /// The withdrawals, deposits and returns the last close left out because their units, added to those of the same
    /// key, did not fit in an int (historia 050). A diagnostic, neither saved nor hashed.
    /// </summary>
    public int OverflowedRequests { get; private set; }

    public void Withdraw(WaterWithdrawal withdrawal)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(withdrawal.Units, nameof(withdrawal));
        _withdrawals.Add(withdrawal with { System = _ledger.CanonicalNumberOf(withdrawal.System) });
    }

    public void Transfer(WaterTransfer transfer)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(transfer.Units, nameof(transfer));
        _transfers.Add(transfer with { System = _ledger.CanonicalNumberOf(transfer.System) });
    }

    public void Deposit(WaterDeposit deposit)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(deposit.Units, nameof(deposit));
        _deposits.Add(deposit);
    }

    public void Return(WaterReturn give)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(give.Units, nameof(give));
        _returns.Add(give with { System = _ledger.CanonicalNumberOf(give.System) });
    }

    /// <summary>
    /// The requests since the last close, in canonical order; they are not asked for again. The returns are cut here
    /// against the balances as they are before the step settles anything, and what is granted joins the deposits.
    /// </summary>
    internal (WaterWithdrawal[] Withdrawals, WaterTransfer[] Transfers, WaterDeposit[] Deposits) Close()
    {
        // Emptied whatever happens, so that a close that fails is not repeated on every step after it.
        try
        {
            var overflowed = 0;
            var tooLarge = new List<WaterTransferRejection>();
            var withdrawals = Withdrawals(_ => overflowed++);
            var transfers = OneDestinationPerKey(
                Transfers(move => tooLarge.Add(new WaterTransferRejection(move, WaterTransferRejection.UnitsOverflow))),
                tooLarge);
            var deposits = Deposits(_deposits, _ => overflowed++);
            var granted = Granted(deposits, () => overflowed++);

            // Granted only grants what fits beside the deposits of its cell, so this merge leaves nothing out.
            var arriving = Deposits([.. deposits, .. granted], _ => overflowed++);
            OverflowedRequests = overflowed;

            return (withdrawals, transfers, arriving);
        }
        finally
        {
            _withdrawals.Clear();
            _transfers.Clear();
            _deposits.Clear();
            _returns.Clear();
        }
    }

    // The input keeps one transfer per source, system and requester. The first by destination goes, so that which is
    // left out does not depend on who asked first; the rest are only noted, and touch neither the ledger nor the water.
    private WaterTransfer[] OneDestinationPerKey(WaterTransfer[] transfers, List<WaterTransferRejection> rejected)
    {
        var kept = new List<WaterTransfer>(transfers.Length);
        foreach (var move in transfers)
        {
            if (kept.Count > 0 && SameKey(kept[^1], move))
            {
                rejected.Add(new WaterTransferRejection(move, WaterTransferRejection.SourceRepeated));
                continue;
            }

            kept.Add(move);
        }

        RejectedTransfers = [.. rejected
            .OrderBy(rejection => TransferKey(rejection.Transfer))
            .ThenBy(rejection => rejection.Transfer.Units)];
        return [.. kept];
    }

    private static bool SameKey(WaterTransfer first, WaterTransfer second) =>
        first.Source == second.Source && first.System == second.System && first.Requester == second.Requester;

    // In canonical order, so that who is cut when a balance is not enough does not depend on who asked first. A return
    // that would not fit beside what already reaches its cell is left out before the ledger grants it.
    private List<WaterDeposit> Granted(WaterDeposit[] deposits, Action overflow)
    {
        var granted = new List<WaterDeposit>();
        var position = 0;
        var cell = -1;
        var arriving = 0L;
        foreach (var give in Returns(_ => overflow()))
        {
            if (give.Cell.Value != cell)
            {
                cell = give.Cell.Value;
                arriving = DepositedAt(deposits, cell, ref position);
            }

            if (arriving + give.Units > int.MaxValue)
            {
                overflow();
                continue;
            }

            var units = (int)_ledger.GrantCanonical(give.System, give.Units);
            arriving += units;
            if (units > 0)
            {
                granted.Add(new WaterDeposit(give.Cell, units));
            }
        }

        return granted;
    }

    // The deposits are merged, one per cell and by cell, and the returns come by cell: the position only moves on.
    private static int DepositedAt(WaterDeposit[] deposits, int cell, ref int position)
    {
        while (position < deposits.Length && deposits[position].Cell.Value < cell)
        {
            position++;
        }

        return position < deposits.Length && deposits[position].Cell.Value == cell ? deposits[position].Units : 0;
    }

    // In closed form, so that the order of arrival does not change the hash, and with the systems by text id.
    internal void WriteState(ICanonicalWriter writer)
    {
        // What a close would leave out for not fitting is not part of the state.
        var withdrawals = Withdrawals(_ => { });
        var transfers = Transfers(_ => { });
        var returns = Returns(_ => { });
        var named = withdrawals.Select(take => take.System)
            .Concat(transfers.Select(move => move.System))
            .Concat(returns.Select(give => give.System))
            .Distinct()
            .Order()
            .ToArray();
        writer.WriteCount(named.Length);
        foreach (var system in named)
        {
            writer.Write(_ledger.SystemIds[system]);
        }

        writer.WriteCount(withdrawals.Length);
        foreach (var take in withdrawals)
        {
            writer.Write(take.Cell.Value);
            writer.Write(Array.IndexOf(named, take.System));
            writer.Write(take.Requester);
            writer.Write(take.Units);
        }

        writer.WriteCount(transfers.Length);
        foreach (var move in transfers)
        {
            writer.Write(move.Source.Value);
            writer.Write(move.Destination.Value);
            writer.Write(Array.IndexOf(named, move.System));
            writer.Write(move.Requester);
            writer.Write(move.Units);
        }

        WriteDeposits(writer);
        writer.WriteCount(returns.Length);
        foreach (var give in returns)
        {
            writer.Write(give.Cell.Value);
            writer.Write(Array.IndexOf(named, give.System));
            writer.Write(give.Requester);
            writer.Write(give.Units);
        }
    }

    private void WriteDeposits(ICanonicalWriter writer)
    {
        var deposits = Deposits(_deposits, _ => { });
        writer.WriteCount(deposits.Length);
        foreach (var deposit in deposits)
        {
            writer.Write(deposit.Cell.Value);
            writer.Write(deposit.Units);
        }
    }

    // Replaces the requests with those WriteState wrote; already merged, they close as they were.
    internal void ReadState(ICanonicalReader reader, GridShape shape)
    {
        var named = ReadSystems(reader);
        var withdrawals = new WaterWithdrawal[reader.ReadCount()];
        for (var i = 0; i < withdrawals.Length; i++)
        {
            withdrawals[i] = new WaterWithdrawal(
                WaterSectionFormat.Cell(reader, shape), System(reader, named), reader.ReadInt64(), Units(reader));
        }

        var transfers = new WaterTransfer[reader.ReadCount()];
        for (var i = 0; i < transfers.Length; i++)
        {
            transfers[i] = new WaterTransfer(
                WaterSectionFormat.Cell(reader, shape), WaterSectionFormat.Cell(reader, shape),
                System(reader, named), reader.ReadInt64(), Units(reader));
        }

        var deposits = new WaterDeposit[reader.ReadCount()];
        for (var i = 0; i < deposits.Length; i++)
        {
            deposits[i] = new WaterDeposit(WaterSectionFormat.Cell(reader, shape), Units(reader));
        }

        var returns = new WaterReturn[reader.ReadCount()];
        for (var i = 0; i < returns.Length; i++)
        {
            returns[i] = new WaterReturn(
                WaterSectionFormat.Cell(reader, shape), System(reader, named), reader.ReadInt64(), Units(reader));
        }

        Replace(_withdrawals, withdrawals);
        Replace(_transfers, transfers);
        Replace(_deposits, deposits);
        Replace(_returns, returns);
    }

    // The canonical number of each text id the section names, at its position there.
    private int[] ReadSystems(ICanonicalReader reader)
    {
        var named = new int[reader.ReadCount()];
        string? previous = null;
        for (var position = 0; position < named.Length; position++)
        {
            var id = reader.ReadString();
            if (previous is not null && string.CompareOrdinal(previous, id) >= 0)
            {
                throw new InvalidDataException($"System 'water' cannot load the system '{id}' out of order.");
            }

            named[position] = WaterStateHashing.SystemOf(id, _ledger.SystemIds);
            previous = id;
        }

        return named;
    }

    private static int System(ICanonicalReader reader, int[] named)
    {
        var position = reader.ReadInt32();

        return (uint)position < (uint)named.Length
            ? named[position]
            : throw WaterSectionFormat.Corrupt("system position", position);
    }

    private static int Units(ICanonicalReader reader) => WaterSectionFormat.Units(reader, "requested water");

    private static void Replace<T>(List<T> requests, T[] saved)
    {
        requests.Clear();
        requests.AddRange(saved);
    }

    // Withdrawals are not summed by cell: each requester keeps its share (ADR-0020 D7).
    private WaterWithdrawal[] Withdrawals(Action<WaterWithdrawal> overflow) => Merged(
        _withdrawals,
        take => (take.Cell.Value, take.System, take.Requester),
        take => take.Units,
        (take, units) => take with { Units = units },
        overflow);

    private WaterTransfer[] Transfers(Action<WaterTransfer> overflow) => Merged(
        _transfers, TransferKey, move => move.Units, (move, units) => move with { Units = units }, overflow);

    private static (int Source, int System, long Requester, int Destination) TransferKey(WaterTransfer move) =>
        (move.Source.Value, move.System, move.Requester, move.Destination.Value);

    private WaterReturn[] Returns(Action<WaterReturn> overflow) => Merged(
        _returns,
        give => (give.Cell.Value, give.System, give.Requester),
        give => give.Units,
        (give, units) => give with { Units = units },
        overflow);

    private static WaterDeposit[] Deposits(List<WaterDeposit> deposits, Action<WaterDeposit> overflow) => Merged(
        deposits,
        deposit => deposit.Cell.Value,
        deposit => deposit.Units,
        (deposit, units) => deposit with { Units = units },
        overflow);

    // Requests of the same key add up, smallest first, so that the one that does not fit, left out and passed to
    // overflow, is the largest whatever the order of arrival (historia 050).
    private static T[] Merged<T, TKey>(
        List<T> requests, Func<T, TKey> keyOf, Func<T, int> unitsOf, Func<T, int, T> withUnits, Action<T> overflow)
    {
        var merged = new List<T>(requests.Count);
        foreach (var request in requests.OrderBy(keyOf).ThenBy(unitsOf))
        {
            if (merged.Count == 0 || !EqualityComparer<TKey>.Default.Equals(keyOf(merged[^1]), keyOf(request)))
            {
                merged.Add(request);
                continue;
            }

            var sum = (long)unitsOf(merged[^1]) + unitsOf(request);
            if (sum > int.MaxValue)
            {
                overflow(request);
                continue;
            }

            merged[^1] = withUnits(merged[^1], (int)sum);
        }

        return [.. merged];
    }
}

/// <summary>
/// The three water processes that open phase 2 (ADR-0002 D3): <c>water.inputs</c>, <c>water.step</c> and
/// <c>water.publish</c>; the deferred daily step <c>water.cell_states</c> (ADR-0002 D5; hydrology F0, step 7); and the
/// state of the water that enters the hash.
/// </summary>
public sealed class WaterProcesses
{
    public WaterProcesses(
        WaterSimulation water, WaterInputSources sources, CellWaterStates cellStates, ICellMoisture moisture)
    {
        ArgumentNullException.ThrowIfNull(water);
        ArgumentNullException.ThrowIfNull(sources);
        ArgumentNullException.ThrowIfNull(cellStates);
        ArgumentNullException.ThrowIfNull(moisture);
        if (!sources.Loaded.IsOf(sources.Terrain.Shape))
        {
            throw new ArgumentException("The mounted bed is not of the grid of the terrain.", nameof(sources));
        }

        CellStates = cellStates;
        Requests = new WaterRequests(water.Ledger);

        var inputs = new InputsProcess(sources, Requests, water.MinChannelFaceLengthCm);
        All = Array.AsReadOnly<IStepProcess>(
        [
            inputs,
            new StepProcess(water, inputs),
            new PublishProcess(water, inputs, this),
            new CellStatesProcess(water, Publication, cellStates, moisture),
        ]);
        State = new WaterStateHashing(water, sources, Requests, Publication, cellStates);
    }

    /// <summary>What the developer follows the water with (story montaje 047); null in a game nobody follows.</summary>
    internal WaterDiagnostics? Diagnostics { get; set; }

    public WaterRequests Requests { get; }

    public WaterPublication Publication { get; } = new();

    /// <summary>The states of the last day evaluated (historia 025).</summary>
    public CellWaterStates CellStates { get; }

    /// <summary>The four processes, for the mounting to register.</summary>
    public IReadOnlyList<IStepProcess> All { get; }

    /// <summary>The state of the water in the hash and in the save (ADR-0002 D11; ADR-0012 D2).</summary>
    public ISavableState State { get; }

    // 2a: the edits of phase 1, the requests since the last 2a, the rain and the river of the step.
    private sealed class InputsProcess(WaterInputSources sources, WaterRequests requests, int minFaceLengthCm)
        : IStepProcess
    {
        public ProcessDescriptor Descriptor { get; } =
            new("water.inputs", StepPhase.PerStep, Cadence.EveryStep, [], []);

        private readonly WaterChannelEdits _channels = new(minFaceLengthCm);

        public WaterStepInput Input { get; private set; } = new();

        public int CellCount => sources.Terrain.Shape.CellCount;

        public void Run(in StepContext context)
        {
            var (withdrawals, transfers, deposits) = requests.Close();
            Input = new WaterStepInput
            {
                ElevationEdits = EditsOf(context.Step),
                ChannelEdits = ChannelEditsOf(context.Step),
                Withdrawals = withdrawals,
                Transfers = transfers,
                Deposits = deposits,
                Rain = StormRain.At(sources.Rain, context.Step),
                RiverInflows = sources.Boundary.Split(sources.River.TakeStep(context.StartDate)),
                Outlets = sources.Boundary.Outlets,
            };
        }

        // A set published by an earlier step was already used by it. What a load left goes with the first one.
        private IReadOnlyList<BedElevationEdit> EditsOf(long step)
        {
            var resent = sources.Loaded.Take();
            var changed = sources.TerrainChanges.Step == step
                ? sources.TerrainChanges.ChangedCells
                : ReadOnlySpan<CellIndex>.Empty;

            if (resent.Length == 0)
            {
                return changed.IsEmpty ? [] : WaterElevationEdits.From(sources.Terrain, changed);
            }

            return WaterElevationEdits.From(sources.Terrain, [.. resent, .. changed]);
        }

        private ChannelEdit[] ChannelEditsOf(long step) => _channels.Of(
            sources.Terrain,
            sources.TerrainChanges.Step == step ? sources.TerrainChanges.ChangedFaces : ReadOnlySpan<FaceIndex>.Empty,
            sources.TerrainChanges.Step == step ? sources.TerrainChanges.ChangedCells : ReadOnlySpan<CellIndex>.Empty,
            sources.Loaded.TakeEveryChannel());
    }

    // 2b: the step k, planned with the summary of k − R. The queue to the main thread is attended inline here, as in
    // SimCli and the tests (ADR-0002 D7); the threaded one is of historia 029.
    private sealed class StepProcess(WaterSimulation water, InputsProcess inputs) : IStepProcess
    {
        public ProcessDescriptor Descriptor { get; } =
            new("water.step", StepPhase.PerStep, Cadence.EveryStep, ["water.inputs"], []);

        public void Run(in StepContext context)
        {
            // Otherwise the published summary k − R would carry the number of another step.
            if (water.NextStep != context.Step)
            {
                throw new InvalidOperationException(
                    $"The water is at step {water.NextStep} and the world at step {context.Step}.");
            }

            water.BeginStep(inputs.Input);
            while (water.Advance(int.MaxValue) > 0)
            {
            }
        }
    }

    // 2c: what the other processes of the phase read. The step that closes the day asks for its photo.
    private sealed class PublishProcess(WaterSimulation water, InputsProcess inputs, WaterProcesses owner) : IStepProcess
    {
        public ProcessDescriptor Descriptor { get; } =
            new("water.publish", StepPhase.PerStep, Cadence.EveryStep, ["water.step"], []);

        public void Run(in StepContext context)
        {
            if (context.ClosesDay)
            {
                owner.Publication.RequestSheet();
            }

            owner.Publication.Publish(context.Step, water);
            owner.Diagnostics?.Note(inputs.Input, inputs.CellCount, context.Step, owner.Publication);
        }
    }

    // Phase 3, R steps after the close: the states of the day closed, on the photo of its last step (W4).
    private sealed class CellStatesProcess(
        WaterSimulation water, WaterPublication publication, CellWaterStates states, ICellMoisture moisture)
        : IStepProcess
    {
        public ProcessDescriptor Descriptor { get; } =
            new("water.cell_states", StepPhase.Daily, Cadence.DeferredDayClose, [], []);

        public void Run(in StepContext context)
        {
            var closing = context.Step - water.ReadDelaySteps;
            if (publication.Sheet is not { } photo || photo.Step != closing)
            {
                throw new InvalidOperationException(
                    $"The photo of step {closing}, which closed the day, is not published at step {context.Step}.");
            }

            states.Evaluate(photo, moisture);
        }
    }
}
