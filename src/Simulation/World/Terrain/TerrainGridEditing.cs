using System;

namespace TheGrass.Simulation.World.Terrain;

// The changes to the layers. Only the editor calls them, once it has checked the whole edit; an architecture
// test holds it to that. Separates and CellsOf, which only read, are open to others.
public sealed partial class TerrainGrid
{
    // Cells come in ascending order, and the pile is rearranged once per edit rather than once per cell.
    internal void Lay(ReadOnlySpan<FillStratumRow> laid)
    {
        foreach (var row in laid)
        {
            _surface[row.Cell.Value] = checked(_surface[row.Cell.Value] + row.Thickness);
            NoteColumnChange(row.Cell);
        }

        _fillStrata.Stack(laid);
    }

    internal void Dig(ReadOnlySpan<CellThickness> changes, MaterialTally tally)
    {
        foreach (var (cell, units) in changes)
        {
            DigCell(cell, units, tally);
            NoteColumnChange(cell);
        }

        _fillStrata.DropEmptied();
    }

    internal void SetRises(ReadOnlySpan<CellThickness> rises)
    {
        foreach (var cell in _obstacleRises.Apply(rises))
        {
            ChangeRecorder.ReliefChanged(cell);
        }
    }

    internal void SetNoWalking(ReadOnlySpan<CellIndex> cells, bool isClosed)
    {
        foreach (var cell in cells)
        {
            var occupancy = Occupancy(cell);
            var updated = isClosed ? occupancy | CellOccupancy.NoWalking : occupancy & ~CellOccupancy.NoWalking;
            if (updated != occupancy)
            {
                _occupancy[cell.Value] = (byte)updated;
                ChangeRecorder.OccupancyChanged(cell);
            }
        }
    }

    internal bool Separates(FaceIndex face) => _channels.Separates(face);

    internal (CellIndex Owner, CellIndex Neighbour) CellsOf(FaceIndex face) => _channels.CellsOf(face);

    internal void SetChannels(ReadOnlySpan<FaceChannelRow> channels)
    {
        foreach (var channel in channels)
        {
            if (_channels.Set(channel))
            {
                NoteChannelChange(channel.Face);
            }
        }
    }

    internal void RemoveChannels(ReadOnlySpan<FaceIndex> faces)
    {
        foreach (var face in faces)
        {
            if (_channels.Remove(face))
            {
                NoteChannelChange(face);
            }
        }
    }

    // Digging and filling are what moves the surface away from the generated one.
    private void NoteColumnChange(CellIndex cell)
    {
        _edited.Mark(Shape.ChunkOf(cell));
        ChangeRecorder.ColumnChanged(cell);
    }

    private void NoteChannelChange(FaceIndex face)
    {
        var (owner, neighbour) = _channels.CellsOf(face);

        ChangeRecorder.FaceChanged(face, owner);
        RefreshChannelCell(owner);
        RefreshChannelCell(neighbour);
    }

    // The bit is derived from the channels left around the cell, whatever order they came and went in.
    private void RefreshChannelCell(CellIndex cell)
    {
        if (SetChannelBit(cell))
        {
            ChangeRecorder.OccupancyChanged(cell);
        }
    }

    /// <returns>False if the cell already had the bit as it should.</returns>
    private bool SetChannelBit(CellIndex cell)
    {
        var occupancy = Occupancy(cell);
        var refreshed = _channels.TakesUp(cell, _surface)
            ? occupancy | CellOccupancy.ChannelCell
            : occupancy & ~CellOccupancy.ChannelCell;
        _occupancy[cell.Value] = (byte)refreshed;

        return refreshed != occupancy;
    }

    // The pile goes first, from the top; then what is left of the top layer; then the bottom layer.
    private void DigCell(CellIndex cell, int units, MaterialTally tally)
    {
        var topLayerBefore = Column(cell).TopLayerThickness;
        var fromPile = _fillStrata.TakeFromTop(cell, units, tally);
        _surface[cell.Value] = checked(_surface[cell.Value] - units);
        var fromTopLayer = topLayerBefore - Column(cell).TopLayerThickness;

        tally.Add(_topLayerSubstrate[cell.Value], hasSoil: true, fromTopLayer);
        tally.Add(_bottomSubstrate[cell.Value], hasSoil: false, units - fromPile - fromTopLayer);
    }
}
