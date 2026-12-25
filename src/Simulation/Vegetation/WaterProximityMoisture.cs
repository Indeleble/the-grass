using System;
using System.Runtime.InteropServices;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Vegetation;

/// <summary>
/// The moisture of the soil by the distance to the nearest visible water, from centre to centre of the cells, until
/// there is infiltration (vegetation F1, «Provisional para el MVP»). Worked out whole from the states of the cells
/// each time: it is neither hashed nor saved.
/// </summary>
public sealed class WaterProximityMoisture : ICellMoisture
{
    // A cell of the layer is a byte with its squared distance in cells, 15² = 225 at most, or this mark.
    private const byte OutOfReach = byte.MaxValue;
    private const int MaxReachCells = 15;

    private const double CellSizeM = GridResolve.CellSizeMm / 1000.0;

    // Technical: enough bands for the threads to share evenly, and few enough rows read by two of them.
    private const int BandRows = 128;

    // More than any distance within reach, and still far from overflowing when squares are added.
    private const int NoWater = 1 << 20;

    private readonly GridShape _shape;
    private readonly int _reachCells;
    private readonly int _farthestSquare;
    private readonly byte[] _squaredDistances;
    private readonly double[] _percentBySquaredDistance;

    // The square of the distance along the row that each closeness stands for.
    private readonly int[] _squareByCloseness;

    // Scratch of one evaluation: for each band, the closeness of the rows around the one being worked out.
    private readonly byte[] _closeness;

    /// <exception cref="ArgumentOutOfRangeException">A reach that does not fit the layer; the schema bounds it.</exception>
    public WaterProximityMoisture(GridShape shape, ProvisionalMoistureParameters moisture)
    {
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentNullException.ThrowIfNull(moisture);
        ArgumentOutOfRangeException.ThrowIfNegative(moisture.ReachM, nameof(moisture));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(moisture.ReachM, MaxReachCells * CellSizeM, nameof(moisture));

        _shape = shape;
        var reach = moisture.ReachM / CellSizeM;
        _reachCells = (int)reach;
        // Not the square of the whole cells: with 1.5 cells of reach, the diagonal one is within it.
        _farthestSquare = (int)(reach * reach);
        _squaredDistances = new byte[shape.CellCount];
        Array.Fill(_squaredDistances, OutOfReach);
        _percentBySquaredDistance = PercentBySquaredDistance(moisture);
        _squareByCloseness = SquareByCloseness(_reachCells);
        _closeness = new byte[Bands * WindowRows * shape.WidthCells];
    }

    private int Bands => (_shape.HeightCells + BandRows - 1) / BandRows;

    private int WindowRows => (2 * _reachCells) + 1;

    /// <summary>That of dry ground everywhere before the first evaluation.</summary>
    public double PercentAt(CellIndex cell) => _percentBySquaredDistance[_squaredDistances[cell.Value]];

    /// <summary>Takes the water where it is now: what was there before no longer counts.</summary>
    public void Evaluate(CellWaterStates water, IPartitionRunner runner)
    {
        ArgumentNullException.ThrowIfNull(water);
        ArgumentNullException.ThrowIfNull(runner);

        // The bands come from the map, never from the threads, and each one writes only its own rows.
        runner.Run(Bands, band => EvaluateBand(band, water));
    }

    private static double[] PercentBySquaredDistance(ProvisionalMoistureParameters moisture)
    {
        var percent = new double[OutOfReach + 1];
        for (var square = 0; square < OutOfReach; square++)
        {
            percent[square] = PercentAtDistance(DetMath.Sqrt(square) * CellSizeM, moisture);
        }

        percent[OutOfReach] = moisture.DryGroundPct;

        return percent;
    }

    private static double PercentAtDistance(double distanceM, ProvisionalMoistureParameters moisture)
    {
        if (distanceM <= moisture.FullDistanceM)
        {
            return moisture.NearWaterPct;
        }

        if (distanceM >= moisture.ReachM)
        {
            return moisture.DryGroundPct;
        }

        var part = (distanceM - moisture.FullDistanceM) / (moisture.ReachM - moisture.FullDistanceM);

        return moisture.NearWaterPct - ((moisture.NearWaterPct - moisture.DryGroundPct) * part);
    }

    // Closeness is 0 with no water within reach along the row, and one more for each cell nearer, up to the water.
    private static int[] SquareByCloseness(int reachCells)
    {
        var squares = new int[reachCells + 2];
        squares[0] = NoWater;
        for (var closeness = 1; closeness < squares.Length; closeness++)
        {
            var cells = reachCells + 1 - closeness;
            squares[closeness] = cells * cells;
        }

        return squares;
    }

    // Slides a window of rows down the band, so that each row is read from the water once.
    private void EvaluateBand(int band, CellWaterStates water)
    {
        var width = _shape.WidthCells;
        var window = _closeness.AsSpan(band * WindowRows * width, WindowRows * width);
        Span<int> starts = stackalloc int[WindowRows];
        var first = band * BandRows;
        for (var row = first - _reachCells; row < first + _reachCells; row++)
        {
            MeasureRow(row, water, window.Slice(StartInWindow(row), width));
        }

        for (var row = first; row < Math.Min(first + BandRows, _shape.HeightCells); row++)
        {
            MeasureRow(row + _reachCells, water, window.Slice(StartInWindow(row + _reachCells), width));
            for (var offset = -_reachCells; offset <= _reachCells; offset++)
            {
                starts[offset + _reachCells] = StartInWindow(row + offset);
            }

            WriteRow(window, starts, _squaredDistances.AsSpan(row * width, width));
        }
    }

    // The rows before the map are negative down to minus the reach.
    private int StartInWindow(int row) => (row + _reachCells) % WindowRows * _shape.WidthCells;

    // Hot loop: one pass, which spreads the water to the right as it goes and to the left where water begins.
    private void MeasureRow(int row, CellWaterStates water, Span<byte> closeness)
    {
        closeness.Clear();
        if (row < 0 || row >= _shape.HeightCells)
        {
            return;
        }

        var atTheWater = (byte)(_reachCells + 1);
        var start = row * _shape.WidthCells;
        byte fromTheLeft = 0;
        for (var x = 0; x < closeness.Length; x++)
        {
            if (water.At(new CellIndex(start + x)) >= CellWaterState.Wet)
            {
                if (fromTheLeft != atTheWater)
                {
                    SpreadLeft(closeness[..x], atTheWater);
                }

                fromTheLeft = atTheWater;
                closeness[x] = atTheWater;
            }
            else if (fromTheLeft > 0)
            {
                closeness[x] = --fromTheLeft;
            }
        }
    }

    private static void SpreadLeft(Span<byte> before, byte atTheWater)
    {
        var closeness = atTheWater - 1;
        for (var x = before.Length - 1; x >= 0 && before[x] < closeness; x--)
        {
            before[x] = (byte)closeness--;
        }
    }

    // Hot loop: most of a map is out of reach, so eight cells are looked at together before measuring any.
    private void WriteRow(ReadOnlySpan<byte> window, ReadOnlySpan<int> starts, Span<byte> squaredDistances)
    {
        const int Together = sizeof(ulong);
        for (var x = 0; x < squaredDistances.Length; x += Together)
        {
            var cells = Math.Min(Together, squaredDistances.Length - x);
            if (cells == Together && !AnyWithinReach(window, starts, x))
            {
                squaredDistances.Slice(x, Together).Fill(OutOfReach);
                continue;
            }

            for (var cell = x; cell < x + cells; cell++)
            {
                squaredDistances[cell] = Nearest(window, starts, cell);
            }
        }
    }

    private static bool AnyWithinReach(ReadOnlySpan<byte> window, ReadOnlySpan<int> starts, int x)
    {
        ulong any = 0;
        foreach (var start in starts)
        {
            any |= MemoryMarshal.Read<ulong>(window[(start + x)..]);
        }

        return any != 0;
    }

    // From its own row outwards, until the rows alone are farther than the water already found.
    private byte Nearest(ReadOnlySpan<byte> window, ReadOnlySpan<int> starts, int x)
    {
        var nearest = _squareByCloseness[window[starts[_reachCells] + x]];
        for (var rows = 1; rows <= _reachCells && rows * rows < nearest; rows++)
        {
            var closeness = Math.Max(
                window[starts[_reachCells - rows] + x], window[starts[_reachCells + rows] + x]);
            nearest = Math.Min(nearest, (rows * rows) + _squareByCloseness[closeness]);
        }

        return nearest <= _farthestSquare ? (byte)nearest : OutOfReach;
    }
}
