using System.Collections.Generic;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>
/// The state of the water in the hash (ADR-0002 D11; ADR-0001 D13, point 6): the exported sheet with the flow and the
/// remainder of every face, the R pending summaries, the remainders of the river, the requests not yet closed and
/// the sheet asked for. Soil, aquifer and the days without sheet are added by their own historias.
/// </summary>
internal sealed partial class WaterStateHashing(
    WaterSimulation water, WaterInputSources sources, WaterRequests requests, WaterPublication publication)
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
            writer.Write(summary.Step);
            writer.WriteCount(summary.ChunkCount);
            for (var chunk = 0; chunk < summary.ChunkCount; chunk++)
            {
                var water = summary.At(new TerrainChunk(chunk));
                writer.Write(water.MaxDepthTenthsOfMillimetre);
                writer.Write(water.VolumeUnits);
                writer.Write(water.WetCells);
                writer.Write(water.MaxSurface.Units);
            }

            WriteAll(writer, summary.ServedWithdrawals);
            WriteAll(writer, summary.ServedTransfers);
            writer.Write(summary.RiverInflowUnits);
            writer.Write(summary.OutflowUnits);
        }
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
