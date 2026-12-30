using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>
/// The state of the water in the hash (ADR-0002 D11; ADR-0001 D13, point 6): the exported sheet with the flow and the
/// remainder of every face, the R pending summaries with who waits for each of their withdrawals, the water each
/// system has withdrawn and not returned, the remainders of the river, the requests not yet closed (returns
/// included), the sheet asked for, what is published, the states of the last day evaluated with the days without
/// visible water, and the depths of the new faces of ditch that the substeps still count (obras hidráulicas 051).
/// Soil and aquifer are added by their own historias.
/// </summary>
// Five parameters: one per owner of a part of the state, written in this order.
internal sealed partial class WaterStateHashing(
    WaterSimulation water,
    WaterInputSources sources,
    WaterRequests requests,
    WaterPublication publication,
    CellWaterStates cellStates)
    : IHashableState
{
    public string SystemId => "water";

    public void WriteState(ICanonicalWriter writer)
    {
        // Blocking, and only between steps: the hash reads the state, never the working copy of the solver.
        var snapshot = water.Export();
        WriteChannels(writer, snapshot.State);
        WriteNewDitchDepths(writer, snapshot.NewDitchDepths);
        writer.Write(snapshot.NextStep);
        WriteSheet(writer, snapshot.State);
        WriteSummaries(writer, snapshot.PendingSummaries);
        WriteLedger(writer, snapshot, water.Ledger.SystemIds);
        writer.Write(sources.River.Remainder);
        writer.Write(sources.Boundary.Remainder);
        requests.WriteState(writer);
        publication.WriteState(writer);
        cellStates.WriteState(writer);
    }

    private static void WriteSheet(ICanonicalWriter writer, WaterState state)
    {
        writer.WriteCount(state.Shape.CellCount);
        for (var cell = 0; cell < state.Shape.CellCount; cell++)
        {
            writer.Write(state.WaterAt(new CellIndex(cell)));
        }

        writer.WriteCount(state.Shape.FaceCount);
        for (var index = 0; index < state.Shape.FaceCount; index++)
        {
            var face = new FaceIndex(index);

            // By its bits: -0 and 0 differ.
            writer.Write(state.FlowAt(face));
            writer.Write(state.RemainderAt(face));
        }
    }

    // Nothing without channels, so that the section is then what it was without them. With them, a marker no next
    // step can be goes first and announces the block.
    private static void WriteChannels(ICanonicalWriter writer, WaterState state)
    {
        if (state.ChannelCount == 0)
        {
            return;
        }

        writer.Write(WaterSectionFormat.ChannelsMarker);
        writer.WriteCount(state.ChannelCount);
        for (var position = 0; position < state.ChannelCount; position++)
        {
            var face = state.ChannelFaceAt(position);
            writer.Write(face.Value);
            writer.Write(state.ChannelFlowAt(face));
            writer.Write(state.ChannelRemainderAt(face));
        }
    }

    // As the channels: nothing without any, and a marker of its own before the next step.
    private static void WriteNewDitchDepths(ICanonicalWriter writer, IReadOnlyList<NewDitchDepth> added)
    {
        if (added.Count == 0)
        {
            return;
        }

        writer.Write(WaterSectionFormat.NewDitchDepthsMarker);
        writer.WriteCount(added.Count);
        foreach (var entry in added)
        {
            writer.Write(entry.Step);
            writer.Write(entry.DepthUnits);
            writer.Write(entry.HollowUnits);
        }
    }

    // The systems by text id in ordinal order, and then by their position in that list: neither the hash nor a save
    // depends on the order the systems were registered in (ADR-0012 D1). Only those with something to say.
    private static void WriteLedger(ICanonicalWriter writer, WaterSnapshot snapshot, IReadOnlyList<string> systemIds)
    {
        var named = Enumerable.Range(0, systemIds.Count)
            .Where(system => snapshot.RetiredBalances[system] > 0
                || snapshot.PendingWithdrawalSystems.Any(waiting => waiting.Contains(system)))
            .OrderBy(system => systemIds[system], StringComparer.Ordinal)
            .ToArray();
        writer.WriteCount(named.Length);
        foreach (var system in named)
        {
            writer.Write(systemIds[system]);
            writer.Write(snapshot.RetiredBalances[system]);
        }

        // One list per pending summary, so their number is already written.
        foreach (var waiting in snapshot.PendingWithdrawalSystems)
        {
            writer.WriteCount(waiting.Count);
            foreach (var system in waiting)
            {
                writer.Write(Array.IndexOf(named, system));
            }
        }
    }

    private static void WriteSummaries(ICanonicalWriter writer, IReadOnlyList<WaterChunkSummary> summaries)
    {
        writer.WriteCount(summaries.Count);
        foreach (var summary in summaries)
        {
            WaterSectionFormat.WriteSummary(writer, summary);
        }
    }
}
