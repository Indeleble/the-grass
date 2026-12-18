using System;
using System.Collections.Generic;
using TheGrass.Simulation.Publication;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>
/// The whole column of the cells of a chunk, laid out for publication (ADR-0010 D4): the chunks have a fixed size and
/// the pile of fills does not, so each part of the column is a layer and the fills are one layer per depth.
/// </summary>
internal sealed class ColumnChunkSet
{
    private const int Cells = ChunkDeltaSet.ValuesPerChunk;

    private readonly byte[] _topSubstrate = new byte[Cells];
    private readonly int[] _topThickness = new int[Cells];
    private readonly byte[] _bottomSubstrate = new byte[Cells];
    private readonly int[] _bottomTop = new int[Cells];
    private readonly ushort[] _fillCount = new ushort[Cells];
    private readonly List<ColumnFill[]> _fillsByDepth = [];
    private readonly int _depthMax;
    private int _depths;

    /// <param name="depthMax">The most fill layers published; a deeper pile is cut and its real count still published.</param>
    public ColumnChunkSet(int depthMax)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(depthMax);
        _depthMax = depthMax;
    }

    public void Read(ITerrainReader terrain, TerrainChunk chunk)
    {
        var side = terrain.Shape.ChunkSideCells;
        var firstCell = ChunkCells.FirstOf(terrain.Shape, chunk);
        _depths = 0;
        for (var row = 0; row < side; row++)
        {
            for (var column = 0; column < side; column++)
            {
                var cell = new CellIndex(firstCell + (row * terrain.Shape.WidthCells) + column);
                ReadCell((row * side) + column, terrain.Column(cell));
            }
        }

        ClearUnusedDepths();
    }

    public void Write(PublicationWriter writer, int chunk, long version)
    {
        writer.AddRegionChunk<byte>(TerrainViewLayers.ColumnTopSubstrate, chunk, version, _topSubstrate);
        writer.AddRegionChunk<int>(TerrainViewLayers.ColumnTopThickness, chunk, version, _topThickness);
        writer.AddRegionChunk<byte>(TerrainViewLayers.ColumnBottomSubstrate, chunk, version, _bottomSubstrate);
        writer.AddRegionChunk<int>(TerrainViewLayers.ColumnBottomTop, chunk, version, _bottomTop);
        writer.AddRegionChunk<ushort>(TerrainViewLayers.ColumnFillCount, chunk, version, _fillCount);
        for (var depth = 0; depth < _depths; depth++)
        {
            writer.AddRegionChunk<ColumnFill>(TerrainViewLayers.ColumnFillAt(depth), chunk, version, _fillsByDepth[depth]);
        }
    }

    private void ReadCell(int slot, StrataColumnView column)
    {
        _topSubstrate[slot] = column.TopLayerSubstrate;
        _topThickness[slot] = column.TopLayerThickness;
        _bottomSubstrate[slot] = column.BottomSubstrate;
        _bottomTop[slot] = column.BottomTop.Units;
        _fillCount[slot] = checked((ushort)column.FillCount);
        for (var depth = 0; depth < Math.Min(column.FillCount, _depthMax); depth++)
        {
            var fill = column.FillFromTop(depth);
            DepthLayer(depth)[slot] = new ColumnFill(fill.Substrate, fill.HasSoil, fill.Thickness);
        }
    }

    // Layers are made as deeper piles are met and kept for the next chunk.
    private ColumnFill[] DepthLayer(int depth)
    {
        while (_fillsByDepth.Count <= depth)
        {
            _fillsByDepth.Add(new ColumnFill[Cells]);
        }

        _depths = Math.Max(_depths, depth + 1);
        return _fillsByDepth[depth];
    }

    private void ClearUnusedDepths()
    {
        // Cells with fewer fills than a layer's depth would keep the values of the previous read.
        for (var depth = 0; depth < _depths; depth++)
        {
            var layer = _fillsByDepth[depth];
            for (var slot = 0; slot < Cells; slot++)
            {
                if (_fillCount[slot] <= depth)
                {
                    layer[slot] = default;
                }
            }
        }
    }
}
