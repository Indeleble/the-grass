using System;
using System.Collections.Immutable;
using TheGrass.Simulation.Publication;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>Sends the relief and the substrate in sight of the chunks that a step changed (ADR-0010 D3, D4).</summary>
public sealed class TerrainPublisher : IStatePublisher
{
    private readonly ITerrainReader _terrain;
    private readonly int[] _relief = new int[ChunkDeltaSet.ValuesPerChunk];
    private readonly byte[] _substrate = new byte[ChunkDeltaSet.ValuesPerChunk];
    private readonly ColumnChunkSet _column = new();
    private readonly GroundRulesChunkSet _groundRules;

    // The version of the column last sent for each chunk of the region, or NotSent: a column is sent again only when it
    // has changed or its chunk has left the region and come back.
    private readonly long[] _columnSent;
    private const long NotSent = -1;

    /// <param name="columnFillsDepthMax">The most fills deep that the column of a chunk publishes.</param>
    public TerrainPublisher(ITerrainReader terrain, int columnFillsDepthMax)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        ArgumentOutOfRangeException.ThrowIfNegative(columnFillsDepthMax);
        var side = terrain.Shape.ChunkSideCells;
        if (side * side != ChunkDeltaSet.ValuesPerChunk)
        {
            throw new ArgumentException(
                $"A publication chunk has {ChunkDeltaSet.ValuesPerChunk} cells and the grid's has {side * side}.",
                nameof(terrain));
        }

        _terrain = terrain;
        _groundRules = new GroundRulesChunkSet(terrain);
        _columnSent = new long[terrain.Shape.ChunkCount];
        Array.Fill(_columnSent, NotSent);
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
            if (!context.WholeLayers)
            {
                PublishToolRegion(chunk, context.ToolRegionChunks, writer);
            }
        }
    }

    private void PublishToolRegion(TerrainChunk chunk, ImmutableArray<int> region, PublicationWriter writer)
    {
        if (region.IsDefaultOrEmpty || !region.Contains(chunk.Value))
        {
            _columnSent[chunk.Value] = NotSent;
            _groundRules.Forget(chunk);
            return;
        }

        PublishColumn(chunk, writer);
        _groundRules.WriteWhatChanged(chunk, writer);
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

    private void PublishColumn(TerrainChunk chunk, PublicationWriter writer)
    {
        var version = _terrain.ChunkVersion(chunk, TerrainLayerGroup.Column);
        if (version == _columnSent[chunk.Value])
        {
            return;
        }

        _column.Read(_terrain, chunk);
        _column.Write(writer, chunk.Value, version);
        _columnSent[chunk.Value] = version;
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
