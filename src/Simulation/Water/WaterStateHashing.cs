using System.Collections.Generic;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>
/// The state of the water in the hash (ADR-0002 D11; ADR-0001 D13, point 6): the exported sheet with the flow and the
/// remainder of every face, the R pending summaries, the remainders of the river, the requests not yet closed, the
/// sheet asked for, what is published and the states of the last day evaluated with the days without visible water.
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
        writer.Write(snapshot.NextStep);
        WriteSheet(writer, snapshot.State);
        WriteSummaries(writer, snapshot.PendingSummaries);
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

    private static void WriteSummaries(ICanonicalWriter writer, IReadOnlyList<WaterChunkSummary> summaries)
    {
        writer.WriteCount(summaries.Count);
        foreach (var summary in summaries)
        {
            WaterSectionFormat.WriteSummary(writer, summary);
        }
    }
}
