using System;
using TheGrass.Simulation.Publication;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>Sends the relief and the substrate in sight of the chunks that a step changed (ADR-0010 D3, D4).</summary>
public sealed class TerrainPublisher : IStatePublisher
{
    private readonly ITerrainReader _terrain;
    private readonly int[] _relief = new int[ChunkDeltaSet.ValuesPerChunk];
    private readonly byte[] _substrate = new byte[ChunkDeltaSet.ValuesPerChunk];

    public TerrainPublisher(ITerrainReader terrain)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        var side = terrain.Shape.ChunkSideCells;
        if (side * side != ChunkDeltaSet.ValuesPerChunk)
        {
            throw new ArgumentException(
                $"A publication chunk has {ChunkDeltaSet.ValuesPerChunk} cells and the grid's has {side * side}.",
                nameof(terrain));
        }

        _terrain = terrain;
    }

    public string PublisherId => "world.terrain";

    public void Publish(in PublishContext context, PublicationWriter writer)
    {
        var step = context.StepContext.Step;
        for (var index = 0; index < _terrain.Shape.ChunkCount; index++)
        {
            var chunk = new TerrainChunk(index);
            PublishRelief(chunk, step, context.WholeLayers, writer);
            PublishSubstrate(chunk, step, context.WholeLayers, writer);
        }
    }

    // A chunk is new in this step when its last edit is this step; whole layers send every chunk.
    private static bool IsToSend(long version, long step, bool wholeLayers) =>
        wholeLayers || (version != 0 && version == step);

    private void PublishRelief(TerrainChunk chunk, long step, bool wholeLayers, PublicationWriter writer)
    {
        var version = _terrain.ChunkVersion(chunk, TerrainLayerGroup.Relief);
        if (!IsToSend(version, step, wholeLayers))
        {
            return;
        }

        _terrain.CopyChunk(chunk, TerrainLayers.Surface, _relief);
        writer.AddChunk<int>(TerrainViewLayers.Relief, chunk.Value, version, _relief);
    }

    private void PublishSubstrate(TerrainChunk chunk, long step, bool wholeLayers, PublicationWriter writer)
    {
        var version = _terrain.ChunkVersion(chunk, TerrainLayerGroup.Column);
        if (!IsToSend(version, step, wholeLayers))
        {
            return;
        }

        var side = _terrain.Shape.ChunkSideCells;
        var firstCell = ChunkCells.FirstOf(_terrain.Shape, chunk);
        for (var row = 0; row < side; row++)
        {
            for (var column = 0; column < side; column++)
            {
                var cell = new CellIndex(firstCell + (row * _terrain.Shape.WidthCells) + column);
                _substrate[(row * side) + column] = SubstrateInSight(cell);
            }
        }

        writer.AddChunk<byte>(TerrainViewLayers.Substrate, chunk.Value, version, _substrate);
    }

    private byte SubstrateInSight(CellIndex cell)
    {
        var column = _terrain.Column(cell);
        if (column.FillCount > 0)
        {
            return column.FillFromTop(0).Substrate;
        }

        return column.TopLayerThickness > 0 ? column.TopLayerSubstrate : column.BottomSubstrate;
    }
}
