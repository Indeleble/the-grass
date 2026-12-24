using System;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>
/// The moisture that goes sideways between neighbouring cells (hydrology F7, ADR-0013 D7), in integers. Every cell
/// gathers what crosses its four faces from the state at the start of the substep and writes only itself; the two
/// cells of a face work out the same amount, so nothing depends on the order or on the threads.
/// </summary>
public sealed class LateralMoisture
{
    private const int Q16 = 16;
    private const long Unit = 1L << Q16;

    // Four neighbours: with a quarter per face, no cell gives more than it has nor takes more than fits (D7).
    private const int FacesPerCell = 4;

    private readonly SoilLayers _layers;
    private readonly SoilWater _soil;
    private readonly int _dryMoistureQ16;

    // The state at the start of the substep. Scratch of one run, not state.
    private readonly uint[] _water;
    private readonly int[] _sheet;
    private readonly int[] _moistureQ16;

    /// <param name="layers">Retention and lateral capacity of every cell.</param>
    /// <param name="soil">The soil water the substep changes.</param>
    /// <param name="dryMoistureQ16">"humedad_seco_max_pct" as a fraction in Q16: soil gives only what it holds over it.</param>
    public LateralMoisture(SoilLayers layers, SoilWater soil, int dryMoistureQ16)
    {
        ArgumentNullException.ThrowIfNull(layers);
        ArgumentNullException.ThrowIfNull(soil);

        _layers = layers;
        _soil = soil;
        _dryMoistureQ16 = dryMoistureQ16;
        _water = new uint[soil.Water.Length];
        _sheet = new int[soil.Water.Length];
        _moistureQ16 = new int[soil.Water.Length];
    }

    /// <summary>One substep of every face of the map that is not closed.</summary>
    public void Run(int naturalDaysQ16, WaterState sheet, ClosedFaces closed, IPartitionRunner runner)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(naturalDaysQ16);
        ArgumentNullException.ThrowIfNull(sheet);
        ArgumentNullException.ThrowIfNull(closed);
        ArgumentNullException.ThrowIfNull(runner);

        var shape = sheet.Shape;

        // One partition per row: the count comes from the map, never from the threads. A cell reads its neighbours in
        // other rows, so the whole start is taken before any cell gathers.
        runner.Run(shape.HeightCells, row => TakeStart(row, sheet));
        runner.Run(shape.HeightCells, row =>
        {
            for (var column = 0; column < shape.WidthCells; column++)
            {
                GatherCell((row * shape.WidthCells) + column, naturalDaysQ16, sheet, closed);
            }
        });
    }

    // The moisture is worked out here, once per cell: the faces of a cell and its neighbours read it eight times.
    private void TakeStart(int row, WaterState sheet)
    {
        var width = sheet.Shape.WidthCells;
        for (var index = row * width; index < (row + 1) * width; index++)
        {
            _water[index] = _soil.Water[index];
            _sheet[index] = sheet.WaterAt(new CellIndex(index));
            _moistureQ16[index] = MoistureQ16(index);
        }
    }

    private void GatherCell(int cell, int naturalDaysQ16, WaterState sheet, ClosedFaces closed)
    {
        var shape = sheet.Shape;
        var width = shape.WidthCells;
        var (column, row) = (cell % width, cell / width);
        var at = new CellIndex(cell);
        var change = default(Change);
        if (column > 0 && !closed.IsClosed(shape.EastFace(new CellIndex(cell - 1))))
        {
            change += Across(cell, cell - 1, naturalDaysQ16);
        }

        if (column < width - 1 && !closed.IsClosed(shape.EastFace(at)))
        {
            change += Across(cell, cell + 1, naturalDaysQ16);
        }

        if (row > 0 && !closed.IsClosed(shape.SouthFace(new CellIndex(cell - width))))
        {
            change += Across(cell, cell - width, naturalDaysQ16);
        }

        if (row < shape.HeightCells - 1 && !closed.IsClosed(shape.SouthFace(at)))
        {
            change += Across(cell, cell + width, naturalDaysQ16);
        }

        _soil.Water[cell] = (uint)(_water[cell] + change.Soil);
        sheet.SetWater(at, _sheet[cell] - change.UnitsOffTheSheet);
    }

    private Change Across(int cell, int neighbour, int naturalDaysQ16)
    {
        long difference = _moistureQ16[cell] - _moistureQ16[neighbour];
        if (difference < 0)
        {
            return new Change(Passing(neighbour, cell, -difference, naturalDaysQ16), 0);
        }

        if (difference == 0)
        {
            return default;
        }

        var given = Passing(cell, neighbour, difference, naturalDaysQ16);

        return _sheet[cell] > 0 ? new Change(0, (int)(given >> Q16)) : new Change(-given, 0);
    }

    // q of F7 from the wetter cell to the drier one, in units f.
    private long Passing(int giver, int receiver, long differenceQ16, int naturalDaysQ16)
    {
        var layers = _layers.At(new CellIndex(receiver));
        var room = Math.Max(0, (long)layers.MaxWater - _water[receiver]);
        var rate = checked((layers.LateralPerDay * differenceQ16 >> Q16) * naturalDaysQ16) >> Q16;
        var passing = Math.Min(Math.Min(CedibleOf(giver) / FacesPerCell, room / FacesPerCell), rate);

        // A sheet only gives whole units of 0.1 L.
        return _sheet[giver] > 0 ? passing & ~(Unit - 1) : passing;
    }

    private long CedibleOf(int cell)
    {
        if (_sheet[cell] > 0)
        {
            return _sheet[cell] * Unit;
        }

        var dry = (long)_layers.At(new CellIndex(cell)).MaxWater * _dryMoistureQ16 >> Q16;

        return Math.Max(0, _water[cell] - dry);
    }

    // A cell with a sheet counts as saturated, and so does one that holds more than its retention.
    private int MoistureQ16(int cell) => _sheet[cell] > 0
        ? (int)Unit
        : (int)Math.Min(Unit, ((long)_water[cell] << Q16) / _layers.At(new CellIndex(cell)).MaxWater);

    private readonly record struct Change(long Soil, int UnitsOffTheSheet)
    {
        public static Change operator +(Change left, Change right) =>
            new(left.Soil + right.Soil, left.UnitsOffTheSheet + right.UnitsOffTheSheet);
    }
}
