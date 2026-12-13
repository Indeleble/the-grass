using System;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>Publishes the water the camera must stay above, chunk by chunk (ADR-0017 D12).</summary>
public sealed class WaterCeilingPublisher : IStatePublisher
{
    private readonly Func<WaterChunkSummary?> _summary;

    /// <param name="summary">The summary in force, null while there is none; whoever mounts it gives it.</param>
    public WaterCeilingPublisher(Func<WaterChunkSummary?> summary)
    {
        ArgumentNullException.ThrowIfNull(summary);
        _summary = summary;
    }

    public string PublisherId => "water.ceiling";

    // Rows and not a layer chunk: they are state, so a chunk that dries is simply not in the next publication.
    public void Publish(in PublishContext context, PublicationWriter writer)
    {
        if (_summary() is not { } summary)
        {
            return;
        }

        for (var chunk = 0; chunk < summary.ChunkCount; chunk++)
        {
            var water = summary.At(new TerrainChunk(chunk));
            if (water.WetCells > 0)
            {
                writer.Add(new ChunkWaterCeilingRow(chunk, water.MaxSurface.Units));
            }
        }
    }
}
