using System;
using System.Collections.Generic;
using System.IO;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

// The section of the water in a save (ADR-0012 D2; ADR-0001 D16): the bytes of the hash, read back. A section that
// cannot be read leaves the water half loaded; the load that reads it is abandoned.
internal sealed partial class WaterStateHashing : ISavableState
{
    // No migration exists: only the current version is readable. 2: the sheet asked for and waited for goes after
    // the bytes of the hash, and no longer inside them (historia 029f). 3: the balances of withdrawn water and who
    // waits for each withdrawal in flight, after the summaries (historia 024a).
    // 4: the returns not yet closed, and the systems of the requests by text id (historia 024). No saves of older
    // versions are kept.
    private const int CurrentVersion = 4;

    public int StateVersion => CurrentVersion;

    // Exporting the water already blocks until the solver hands it over, so the copy is the bytes themselves: those
    // of the hash and, after them, the sheet asked for and not yet published (D70, historia 029f).
    public ISaveSnapshot CaptureForSave(ISnapshotArena arena)
    {
        var writer = new CanonicalWriter();
        WriteState(writer);
        var hashedLength = writer.WrittenBytes.Length;
        publication.WritePendingSheet(writer, water);

        return new SavedWater(arena.Copy<byte>(writer.WrittenBytes), hashedLength);
    }

    public void ExportState(ICanonicalWriter writer)
    {
        WriteState(writer);
        publication.WritePendingSheet(writer, water);
    }

    public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context)
    {
        ArgumentNullException.ThrowIfNull(reader);
        this.ThrowIfUnreadable(savedStateVersion, CurrentVersion);

        var shape = sources.Terrain.Shape;
        var state = new WaterState(shape);
        var first = reader.ReadInt64();
        if (first == WaterSectionFormat.ChannelsMarker)
        {
            ReadChannels(reader, state);
            first = reader.ReadInt64();
        }

        NewDitchDepth[] added = [];
        if (first == WaterSectionFormat.NewDitchDepthsMarker)
        {
            added = ReadNewDitchDepths(reader);
            first = reader.ReadInt64();
        }

        var nextStep = WaterSectionFormat.AtLeast(first, 0, "next step");
        ReadSheet(reader, state);
        var summaries = ReadSummaries(reader, shape);
        ThrowIfNotStillNew(added, nextStep, summaries.Length);
        var (balances, waiting) = ReadLedger(reader, summaries, water.Ledger.SystemIds);
        var river = reader.ReadInt64();
        WaterSectionFormat.Accepted(() => sources.River.Restore(river), "river remainder", river);
        var inlets = reader.ReadInt64();
        WaterSectionFormat.Accepted(() => sources.Boundary.Restore(inlets), "inlet remainder", inlets);
        requests.ReadState(reader, shape);
        publication.ReadState(reader, shape);
        cellStates.ReadState(reader);
        publication.ReadPendingSheet(reader, shape);
        water.Load(new WaterSnapshot(nextStep, state, summaries)
        {
            RetiredBalances = balances,
            PendingWithdrawalSystems = waiting,
            NewDitchDepths = added,
        });
    }

    private static (long[] Balances, int[][] Waiting) ReadLedger(
        ICanonicalReader reader, WaterChunkSummary[] summaries, IReadOnlyList<string> systemIds)
    {
        var balances = new long[systemIds.Count];
        var named = new int[reader.ReadCount()];
        string? previous = null;
        for (var position = 0; position < named.Length; position++)
        {
            var id = reader.ReadString();
            if (previous is not null && string.CompareOrdinal(previous, id) >= 0)
            {
                throw new InvalidDataException($"System 'water' cannot load the system '{id}' out of order.");
            }

            named[position] = SystemOf(id, systemIds);
            balances[named[position]] = WaterSectionFormat.AtLeast(reader.ReadInt64(), 0, "withdrawn water");
            previous = id;
        }

        var waiting = new int[summaries.Length][];
        for (var i = 0; i < waiting.Length; i++)
        {
            waiting[i] = ReadWaiting(reader, summaries[i], named);
        }

        return (balances, waiting);
    }

    internal static int SystemOf(string id, IReadOnlyList<string> systemIds)
    {
        for (var system = 0; system < systemIds.Count; system++)
        {
            if (string.Equals(systemIds[system], id, StringComparison.Ordinal))
            {
                return system;
            }
        }

        throw new InvalidDataException(
            $"System 'water' cannot load water withdrawn by '{id}', a system this game does not know.");
    }

    private static int[] ReadWaiting(ICanonicalReader reader, WaterChunkSummary summary, int[] named)
    {
        WaterSectionFormat.ExpectCount(reader, summary.ServedWithdrawals.Count, "withdrawals in flight");
        var systems = new int[summary.ServedWithdrawals.Count];
        for (var i = 0; i < systems.Length; i++)
        {
            var position = reader.ReadInt32();
            systems[i] = (uint)position < (uint)named.Length
                ? named[position]
                : throw WaterSectionFormat.Corrupt("system position", position);
        }

        return systems;
    }

    // The solver is loaded in the import, on the bed it was built with; the terrain of the save, already rebuilt, tells
    // which cells it has to take again (historia 048).
    public void RebuildDerived(ILoadContext context) => sources.Loaded.NoteLoad(sources.Terrain);

    private static void ReadChannels(ICanonicalReader reader, WaterState state)
    {
        // A block without channels is never written.
        var count = (int)WaterSectionFormat.AtLeast(reader.ReadCount(), 1, "channels");
        var previous = -1;
        for (var position = 0; position < count; position++)
        {
            var index = reader.ReadInt32();
            if (index <= previous || index >= state.Shape.FaceCount)
            {
                throw WaterSectionFormat.Corrupt("channel face", index);
            }

            previous = index;
            var face = new FaceIndex(index);
            state.AddChannel(face);

            var flow = reader.ReadDouble();
            WaterSectionFormat.Accepted(() => state.SetChannelFlow(face, flow), "channel flow", flow);
            ThrowIfRounded(state.ChannelFlowAt(face), flow, "channel flow");

            var remainder = reader.ReadInt32();
            WaterSectionFormat.Accepted(
                () => state.SetChannelRemainder(face, remainder), "channel remainder", remainder);
        }
    }

    // A list without entries is never written.
    private static NewDitchDepth[] ReadNewDitchDepths(ICanonicalReader reader)
    {
        var added = new NewDitchDepth[WaterSectionFormat.AtLeast(reader.ReadCount(), 1, "new ditch steps")];
        var previous = -1L;
        for (var i = 0; i < added.Length; i++)
        {
            var step = WaterSectionFormat.AtLeast(reader.ReadInt64(), previous + 1, "new ditch step");
            var depth = WaterSectionFormat.Units(reader, "new ditch depth");

            // The deepest ditch of the map is no less deep than the new faces, and a step that adds none is not written.
            var hollow = (int)WaterSectionFormat.AtLeast(reader.ReadInt32(), Math.Max(depth, 1), "new ditch hollow");
            added[i] = new NewDitchDepth(step, depth, hollow);
            previous = step;
        }

        return added;
    }

    // The faces a step left before the save whose summary is still pending; no other are ever written.
    private static void ThrowIfNotStillNew(NewDitchDepth[] added, long nextStep, int readDelaySteps)
    {
        foreach (var entry in added)
        {
            if (entry.Step >= nextStep || nextStep - entry.Step >= readDelaySteps)
            {
                throw WaterSectionFormat.Corrupt("new ditch step", entry.Step);
            }
        }
    }

    // Only a value written from single precision comes back as itself; by its bits, as -0 and 0 differ in the hash.
    private static void ThrowIfRounded(double kept, double saved, string field)
    {
        if (BitConverter.DoubleToInt64Bits(kept) != BitConverter.DoubleToInt64Bits(saved))
        {
            throw WaterSectionFormat.Corrupt(field, saved);
        }
    }

    private static void ReadSheet(ICanonicalReader reader, WaterState state)
    {
        var shape = state.Shape;
        WaterSectionFormat.ExpectCount(reader, shape.CellCount, "cells");
        for (var cell = 0; cell < shape.CellCount; cell++)
        {
            state.SetWater(new CellIndex(cell), WaterSectionFormat.Units(reader, "water"));
        }

        WaterSectionFormat.ExpectCount(reader, shape.FaceCount, "faces");
        for (var index = 0; index < shape.FaceCount; index++)
        {
            var face = new FaceIndex(index);
            var flow = reader.ReadDouble();
            WaterSectionFormat.Accepted(() => state.SetFlow(face, flow), "flow", flow);

            ThrowIfRounded(state.FlowAt(face), flow, "flow");

            var remainder = reader.ReadInt32();
            WaterSectionFormat.Accepted(() => state.LoadRemainder(face, remainder), "remainder", remainder);
        }
    }

    private static WaterChunkSummary[] ReadSummaries(ICanonicalReader reader, GridShape shape)
    {
        var summaries = new WaterChunkSummary[WaterSectionFormat.AtLeast(reader.ReadCount(), 1, "pending summaries")];
        for (var i = 0; i < summaries.Length; i++)
        {
            summaries[i] = WaterSectionFormat.ReadSummary(reader, shape);
        }

        return summaries;
    }

    // The hash is the start of what is saved: the sheet waited for is saved, not hashed.
    private sealed class SavedWater(ReadOnlyMemory<byte> exported, int hashedLength) : ISaveSnapshot
    {
        public void WriteState(ICanonicalWriter writer) => writer.Write(exported.Span[..hashedLength]);

        public void ExportState(ICanonicalWriter writer) => writer.Write(exported.Span);
    }
}

/// <summary>What the parts of the water section share to write and read themselves.</summary>
internal static class WaterSectionFormat
{
    // Part of the format: the section starts with the next step, which is never negative.
    public const long ChannelsMarker = -1;

    // Part of the format: announces the new faces of ditch, after the channels (obras hidráulicas 051).
    public const long NewDitchDepthsMarker = -3;

    // Part of the format: a summary with water in a ditch starts with this, which no step can be. Without it the
    // summary is written as before obras hidráulicas 010.
    private const long ChannelDepthsMarker = -2;

    public static void WriteSummary(ICanonicalWriter writer, WaterChunkSummary summary)
    {
        var withChannelDepths = HasChannelDepths(summary);
        if (withChannelDepths)
        {
            writer.Write(ChannelDepthsMarker);
        }

        writer.Write(summary.Step);
        writer.WriteCount(summary.ChunkCount);
        for (var chunk = 0; chunk < summary.ChunkCount; chunk++)
        {
            var water = summary.At(new TerrainChunk(chunk));
            writer.Write(water.MaxDepthTenthsOfMillimetre);
            writer.Write(water.VolumeUnits);
            writer.Write(water.WetCells);
            writer.Write(water.MaxSurface.Units);
            if (withChannelDepths)
            {
                writer.Write(water.MaxChannelDepthTenthsOfMillimetre);
            }
        }

        WriteAll(writer, summary.ServedWithdrawals);
        WriteAll(writer, summary.ServedTransfers);
        writer.Write(summary.RiverInflowUnits);
        writer.Write(summary.OutflowUnits);
    }

    public static WaterChunkSummary ReadSummary(ICanonicalReader reader, GridShape shape)
    {
        var first = reader.ReadInt64();
        var withChannelDepths = first == ChannelDepthsMarker;
        var step = AtLeast(withChannelDepths ? reader.ReadInt64() : first, 0, "summary step");
        ExpectCount(reader, shape.ChunkCount, "chunks");
        var chunks = new ChunkWater[shape.ChunkCount];
        for (var chunk = 0; chunk < chunks.Length; chunk++)
        {
            chunks[chunk] = new ChunkWater(
                Units(reader, "depth"),
                AtLeast(reader.ReadInt64(), 0, "volume"),
                (int)AtLeast(reader.ReadInt32(), 0, "wet cells"),
                new Elevation(reader.ReadInt32()),
                withChannelDepths ? Units(reader, "channel depth") : 0);
        }

        var summary = new WaterChunkSummary(step, chunks)
        {
            ServedWithdrawals = ReadUnits(reader, "served withdrawal"),
            ServedTransfers = ReadUnits(reader, "served transfer"),
            RiverInflowUnits = AtLeast(reader.ReadInt64(), 0, "river inflow"),
            OutflowUnits = AtLeast(reader.ReadInt64(), 0, "outflow"),
        };

        // A marker without any depth is never written: it would not be read back as the same bytes.
        return !withChannelDepths || HasChannelDepths(summary)
            ? summary
            : throw Corrupt("channel depth", 0);
    }

    private static bool HasChannelDepths(WaterChunkSummary summary)
    {
        for (var chunk = 0; chunk < summary.ChunkCount; chunk++)
        {
            if (summary.At(new TerrainChunk(chunk)).MaxChannelDepthTenthsOfMillimetre > 0)
            {
                return true;
            }
        }

        return false;
    }

    public static void WriteSheet(ICanonicalWriter writer, WaterSheet sheet)
    {
        writer.Write(sheet.Step);
        writer.WriteCount(sheet.Water.Length);
        foreach (var units in sheet.Water.Span)
        {
            writer.Write(units);
        }
    }

    public static WaterSheet ReadSheet(ICanonicalReader reader, GridShape shape)
    {
        var step = AtLeast(reader.ReadInt64(), 0, "sheet step");
        ExpectCount(reader, shape.CellCount, "sheet cells");
        var water = new int[shape.CellCount];
        for (var cell = 0; cell < water.Length; cell++)
        {
            water[cell] = Units(reader, "sheet water");
        }

        return new WaterSheet(step, water);
    }

    public static CellIndex Cell(ICanonicalReader reader, GridShape shape)
    {
        var cell = reader.ReadInt32();

        return (uint)cell < (uint)shape.CellCount ? new CellIndex(cell) : throw Corrupt("cell", cell);
    }

    public static int Units(ICanonicalReader reader, string field) => (int)AtLeast(reader.ReadInt32(), 0, field);

    public static void ExpectCount(ICanonicalReader reader, int expected, string what)
    {
        var count = reader.ReadCount();
        if (count != expected)
        {
            throw new InvalidDataException(
                $"System 'water' cannot load {count} {what} on a map of {expected}.");
        }
    }

    public static long AtLeast(long value, long minimum, string field) =>
        value >= minimum ? value : throw Corrupt(field, value);

    // The owner of a value checks its range; a saved value it refuses is corrupt.
    public static void Accepted(Action set, string field, double value)
    {
        try
        {
            set();
        }
        catch (ArgumentOutOfRangeException error)
        {
            throw new InvalidDataException($"System 'water' cannot load a {field} of {value}.", error);
        }
    }

    public static InvalidDataException Corrupt(string field, double value) =>
        new($"System 'water' cannot load a {field} of {value}.");

    private static int[] ReadUnits(ICanonicalReader reader, string field)
    {
        var values = new int[reader.ReadCount()];
        for (var i = 0; i < values.Length; i++)
        {
            values[i] = Units(reader, field);
        }

        return values;
    }

    private static void WriteAll(ICanonicalWriter writer, IReadOnlyList<int> values)
    {
        writer.WriteCount(values.Count);
        foreach (var value in values)
        {
            writer.Write(value);
        }
    }
}
