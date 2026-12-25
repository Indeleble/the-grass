using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>
/// What the soil core reads of one cell (ADR-0013 D9), in units f of 0.1 L / 65,536 (D3). The capacities are
/// per natural day.
/// </summary>
public readonly record struct SoilCellLayers(
    uint MaxWater, uint FieldWater, uint InfiltrationPerDay, uint PercolationPerDay, uint LateralPerDay)
{
    /// <summary>The moisture at field capacity, as a fraction of the retention in Q16.</summary>
    public int FieldMoistureQ16 => (int)(((long)FieldWater << 16) / MaxWater);
}

/// <summary>
/// The layers of every cell, derived from its column of strata (hydrology rule 7, F2 and F3). The organic
/// matter of the soil plays no part. They are not state: they are derived again after a load.
/// </summary>
public sealed class SoilLayers
{
    // Units f in a millimetre of water over a cell: a unit of 0.1 L is 100,000 mm3, split in 65,536 (D3).
    private const long FinePerMillimetre =
        (long)GridResolve.CellSizeMm * GridResolve.CellSizeMm / 100_000 * 65_536;

    // The binary places of the sum of e/k, far finer than a unit f of any capacity.
    private const int ResistanceShift = 32;

    private readonly ITerrainReader _terrain;
    private readonly IReadOnlyList<Substrate> _substrates;
    private readonly int _activeUnits;
    private readonly SoilCellLayers[] _cells;
    private readonly long[] _derivedVersions;

    /// <param name="terrain">The grid the columns are read from.</param>
    /// <param name="substrates">The catalogue in the order of the substrate bytes of the terrain.</param>
    /// <param name="activeLayerThicknessM">"espesor_capa_m" of terraforming.</param>
    public SoilLayers(ITerrainReader terrain, IReadOnlyList<Substrate> substrates, double activeLayerThicknessM)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        ArgumentNullException.ThrowIfNull(substrates);

        _terrain = terrain;
        _substrates = substrates;
        _activeUnits = (int)Math.Round(activeLayerThicknessM * Elevation.UnitsPerMetre);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(_activeUnits, nameof(activeLayerThicknessM));
        _cells = new SoilCellLayers[terrain.Shape.CellCount];
        _derivedVersions = new long[terrain.Shape.ChunkCount];

        for (var chunk = 0; chunk < _derivedVersions.Length; chunk++)
        {
            Derive(new TerrainChunk(chunk));
        }
    }

    private SoilLayers(SoilLayers source)
    {
        _terrain = source._terrain;
        _substrates = source._substrates;
        _activeUnits = source._activeUnits;
        _cells = [.. source._cells];
        _derivedVersions = [.. source._derivedVersions];
    }

    /// <summary>The layers a solver works on: they only change by the chunks it takes (ADR-0013 D9).</summary>
    internal SoilLayers Copy() => new(this);

    /// <summary>Takes a chunk as it stands in the layers this is a copy of.</summary>
    internal void Take(TerrainChunk chunk, SoilLayers source)
    {
        var shape = _terrain.Shape;
        var first = shape.FirstCellOf(chunk.Value);
        for (var row = 0; row < shape.ChunkSideCells; row++)
        {
            var start = first + (row * shape.WidthCells);
            Array.Copy(source._cells, start, _cells, start, shape.ChunkSideCells);
        }

        _derivedVersions[chunk.Value] = source._derivedVersions[chunk.Value];
    }

    internal GridShape Shape => _terrain.Shape;

    public SoilCellLayers At(CellIndex cell) => _cells[cell.Value];

    /// <summary>Derives again the chunks whose columns have changed since they were last derived.</summary>
    /// <returns>Those chunks, ascending.</returns>
    public IReadOnlyList<TerrainChunk> Refresh()
    {
        List<TerrainChunk>? derived = null;
        for (var index = 0; index < _derivedVersions.Length; index++)
        {
            var chunk = new TerrainChunk(index);
            if (_terrain.ChunkVersion(chunk, TerrainLayerGroup.Column) != _derivedVersions[index])
            {
                Derive(chunk);
                (derived ??= []).Add(chunk);
            }
        }

        return derived is null ? [] : derived;
    }

    private void Derive(TerrainChunk chunk)
    {
        var shape = _terrain.Shape;
        var side = shape.ChunkSideCells;
        var first = shape.FirstCellOf(chunk.Value);
        for (var row = 0; row < side; row++)
        {
            for (var column = 0; column < side; column++)
            {
                var cell = new CellIndex(first + (row * shape.WidthCells) + column);
                _cells[cell.Value] = LayersOf(_terrain.Column(cell));
            }
        }

        _derivedVersions[chunk.Value] = _terrain.ChunkVersion(chunk, TerrainLayerGroup.Column);
    }

    // Down the column: the fills, what is left of the top layer and the bottom, which has no floor.
    private SoilCellLayers LayersOf(in StrataColumnView column)
    {
        var sum = new ActiveLayer(_activeUnits);
        for (var depth = 0; depth < column.FillCount; depth++)
        {
            var fill = column.FillFromTop(depth);
            sum.Take(_substrates[fill.Substrate], fill.Thickness);
        }

        sum.Take(_substrates[column.TopLayerSubstrate], column.TopLayerThickness);
        sum.Take(_substrates[column.BottomSubstrate], int.MaxValue);

        return sum.Layers();
    }

    // The sums of the strata of one active layer, taken from the top down.
    private struct ActiveLayer(int thickness)
    {
        private readonly int _thickness = thickness;
        private int _left = thickness;
        private long _maxWater;
        private long _fieldWater;
        private Int128 _resistance;
        private Int128 _lateral;
        private Substrate? _below;

        public void Take(Substrate substrate, int units)
        {
            var taken = Math.Min(units, _left);
            _left -= taken;

            // The first stratum that goes on under the active layer is the one percolation leaves through.
            if (_left == 0 && units > taken)
            {
                _below ??= substrate;
            }

            if (taken == 0)
            {
                return;
            }

            var retention = substrate.RetentionMmPerM;
            var field = substrate.FieldCapacityPct;
            var infiltration = substrate.InfiltrationMmPerDay;
            var water = (Int128)retention.Numerator * taken * FinePerMillimetre;
            var perMetre = (Int128)retention.Denominator * Elevation.UnitsPerMetre;

            _maxWater += (long)(water / perMetre);
            _fieldWater += (long)(water * field.Numerator / (perMetre * field.Denominator * 100));
            _resistance += ((Int128)taken * infiltration.Denominator << ResistanceShift) / infiltration.Numerator;
            _lateral += PerDay(substrate.LateralMmPerDay) * taken;
        }

        // Infiltration goes across the strata, so it is their harmonic mean; lateral water goes along them.
        public readonly SoilCellLayers Layers() => new(
            checked((uint)_maxWater),
            checked((uint)_fieldWater),
            checked((uint)(((Int128)_thickness * FinePerMillimetre << ResistanceShift) / _resistance)),
            checked((uint)PerDay(_below!.PercolationMmPerDay)),
            checked((uint)(_lateral / _thickness)));

        private static long PerDay(Ratio millimetres) =>
            (long)((Int128)millimetres.Numerator * FinePerMillimetre / millimetres.Denominator);
    }
}
