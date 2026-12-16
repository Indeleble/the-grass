using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>What the grid is built from: terrain, network, entities and water bands, cell by cell.</summary>
public interface IRouteCellSource : IRouteSurface
{
    /// <summary>Water that slows and can still be crossed; impassable water is told by the surface.</summary>
    bool IsWading(int x, int z);

    bool IsMuddy(int x, int z);

    bool IsBuiltRoad(int x, int z);

    /// <summary>The factor of the road, path or substrate, without mud.</summary>
    Ratio SurfaceFactor(int x, int z);

    Ratio VegetationFactor(int x, int z);
}

/// <param name="MaxWalkableRise">`max_walkable_slope_deg` as a rise over a run.</param>
/// <param name="WadingFactor">`wading_factor`.</param>
/// <param name="MudFactor">The factor mud puts on a surface.</param>
/// <param name="SectorSideCells">Side of the sector, the chunk of the terrain grid (ADR-0014 D5).</param>
public readonly record struct RouteGridRule(
    Ratio MaxWalkableRise, Ratio WadingFactor, Ratio MudFactor, int SectorSideCells);

[Flags]
public enum RouteCellBits : byte
{
    None = 0,
    EastWall = 1 << 0,
    SouthWall = 1 << 1,
    BuiltRoad = 1 << 2,
    Occupied = 1 << 3,
    Muddy = 1 << 4,
}

public enum RouteWaterBand : byte
{
    Dry,
    Wading,
    Impassable,
}

/// <summary>The seven bytes of a cell (ADR-0014 D3).</summary>
/// <param name="OpenSteps">One bit for each step from the cell towards a higher index that can be taken.</param>
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public readonly record struct RouteCell(
    ushort DrySlownessQ10, ushort MuddySlownessQ10, RouteCellBits Bits, RouteWaterBand Band, byte OpenSteps)
{
    public bool IsWalkable => (Bits & RouteCellBits.Occupied) == 0 && Band != RouteWaterBand.Impassable;
}

/// <summary>
/// The walked ground as routes read it (ADR-0014 D3). Derived: it is neither hashed nor saved, and updating the
/// cells that changed gives what building it again gives.
/// </summary>
public sealed class RouteGrid
{
    // In ascending order of the cell reached, so that the lists come out ordered. The other four steps of a cell
    // belong to the cell they reach.
    private static readonly StepDirection[] Forward =
        [StepDirection.East, StepDirection.SouthWest, StepDirection.South, StepDirection.SouthEast];

    private static readonly Ratio Neutral = new(1, 1);

    private readonly RouteGridRule _rule;
    private readonly IRouteCellSource _source;
    private readonly StepPassability _steps;
    private readonly RouteCell[] _cells;

    // Reused from step to step, so that an update does not allocate.
    private readonly List<int> _around = [];
    private readonly List<int> _dirty = [];

    /// <param name="underDeck">Null where there are no decks.</param>
    public RouteGrid(int width, int depth, RouteGridRule rule, IRouteCellSource source, UnderDeckRule? underDeck = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(depth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rule.SectorSideCells, nameof(rule));
        (Width, Depth, _rule, _source) = (width, depth, rule, source);
        _steps = new(source, rule.MaxWalkableRise, underDeck);
        _cells = new RouteCell[checked(width * depth)];
        for (var index = 0; index < _cells.Length; index++)
        {
            _cells[index] = Read(index) with { OpenSteps = ReadOpenSteps(index) };
        }
    }

    public int Width { get; }

    public int Depth { get; }

    public int SectorCount => SectorsAcross * SectorsAlong(Depth);

    public int SectorSide => _rule.SectorSideCells;

    public int SectorsAcross => SectorsAlong(Width);

    /// <summary>The sector, row by row, of the cell.</summary>
    public int SectorOf(int index) =>
        (index / Width / _rule.SectorSideCells * SectorsAcross) + (index % Width / _rule.SectorSideCells);

    public ReadOnlySpan<RouteCell> Cells => _cells;

    public bool CanStep(NodeId from, NodeId to)
    {
        var (low, high) = from.Value < to.Value ? (from.Value, to.Value) : (to.Value, from.Value);
        var direction = ForwardIndex(low, high);

        return direction >= 0 && (_cells[low].OpenSteps & (1 << direction)) != 0;
    }

    /// <summary>The slope of a step between neighbours, positive uphill.</summary>
    public int SlopePermille(NodeId from, NodeId to) =>
        _steps.SlopePermille(from.Value % Width, from.Value / Width, DirectionOf(from, to));

    public StepDirection DirectionOf(NodeId from, NodeId to)
    {
        var dx = (to.Value % Width) - (from.Value % Width);
        var dz = (to.Value / Width) - (from.Value / Width);
        foreach (var direction in StepGeometry.Directions)
        {
            if (StepGeometry.Offset(direction) == (dx, dz))
            {
                return direction;
            }
        }

        throw new ArgumentException($"Nodes {from.Value} and {to.Value} are not neighbours.", nameof(to));
    }

    /// <summary>
    /// Reads again the cells whose inputs changed. A change of height alone leaves no byte different, so those
    /// cells are listed as changed even when their bytes are the same.
    /// </summary>
    internal void Update(ReadOnlySpan<CellIndex> dirty, RouteGridChanges changes)
    {
        changes.Clear();
        CollectAround(dirty);
        SortDirty(dirty);
        var next = 0;
        foreach (var index in _around)
        {
            while (next < _dirty.Count && _dirty[next] < index)
            {
                next++;
            }

            var isDirty = next < _dirty.Count && _dirty[next] == index;
            var old = _cells[index];
            var updated = (isDirty ? Read(index) : old) with { OpenSteps = ReadOpenSteps(index) };
            _cells[index] = updated;
            ListSteps(index, old.OpenSteps, updated.OpenSteps, changes);
            if (isDirty || updated != old)
            {
                changes.AddNode(new(index), SectorOf(index));
            }
        }
    }

    /// <summary>
    /// Reads again the cost of every cell, which the close of a day changes across the map. Passability does not
    /// change with it.
    /// </summary>
    /// <returns>Whether any byte changed.</returns>
    internal bool RefreshCosts()
    {
        var hasChanged = false;
        for (var index = 0; index < _cells.Length; index++)
        {
            var updated = Read(index) with { OpenSteps = _cells[index].OpenSteps };
            hasChanged |= updated != _cells[index];
            _cells[index] = updated;
        }

        return hasChanged;
    }

    private int SectorsAlong(int cells) => (cells + _rule.SectorSideCells - 1) / _rule.SectorSideCells;

    private void SortDirty(ReadOnlySpan<CellIndex> dirty)
    {
        _dirty.Clear();
        foreach (var cell in dirty)
        {
            _dirty.Add(cell.Value);
        }

        _dirty.Sort();
    }

    private void CollectAround(ReadOnlySpan<CellIndex> dirty)
    {
        _around.Clear();
        foreach (var cell in dirty)
        {
            var (x, z) = (cell.Value % Width, cell.Value / Width);
            for (var nz = Math.Max(0, z - 1); nz <= Math.Min(Depth - 1, z + 1); nz++)
            {
                for (var nx = Math.Max(0, x - 1); nx <= Math.Min(Width - 1, x + 1); nx++)
                {
                    _around.Add((nz * Width) + nx);
                }
            }
        }

        _around.Sort();
        var kept = 0;
        for (var i = 0; i < _around.Count; i++)
        {
            if (kept == 0 || _around[kept - 1] != _around[i])
            {
                _around[kept++] = _around[i];
            }
        }

        _around.RemoveRange(kept, _around.Count - kept);
    }

    private void ListSteps(int index, byte before, byte after, RouteGridChanges changes)
    {
        for (var bit = 0; bit < Forward.Length; bit++)
        {
            if (((before ^ after) & (1 << bit)) != 0)
            {
                var (dx, dz) = StepGeometry.Offset(Forward[bit]);
                var step = new RouteStep(new(index), new(index + (dz * Width) + dx));
                changes.AddStep(step, isOpen: (after & (1 << bit)) != 0);
            }
        }
    }

    private int ForwardIndex(int low, int high)
    {
        var dx = (high % Width) - (low % Width);
        var dz = (high / Width) - (low / Width);
        for (var bit = 0; bit < Forward.Length; bit++)
        {
            if (StepGeometry.Offset(Forward[bit]) == (dx, dz))
            {
                return bit;
            }
        }

        return -1;
    }

    private byte ReadOpenSteps(int index)
    {
        var (x, z) = (index % Width, index / Width);
        var open = 0;
        for (var bit = 0; bit < Forward.Length; bit++)
        {
            var (dx, dz) = StepGeometry.Offset(Forward[bit]);
            var isInside = x + dx >= 0 && x + dx < Width && z + dz < Depth;
            if (isInside && _steps.CanStep(x, z, Forward[bit]))
            {
                open |= 1 << bit;
            }
        }

        return (byte)open;
    }

    // Everything but the steps, which depend on the neighbours.
    private RouteCell Read(int index)
    {
        var (x, z) = (index % Width, index / Width);
        var band = _source.IsWaterImpassable(x, z) ? RouteWaterBand.Impassable
            : _source.IsWading(x, z) ? RouteWaterBand.Wading
            : RouteWaterBand.Dry;

        return new(
            Slowness(x, z, band, isMuddy: false), Slowness(x, z, band, isMuddy: true), ReadBits(x, z), band, 0);
    }

    private RouteCellBits ReadBits(int x, int z)
    {
        var bits = RouteCellBits.None;
        bits |= _source.HasEastWall(x, z) ? RouteCellBits.EastWall : RouteCellBits.None;
        bits |= _source.HasSouthWall(x, z) ? RouteCellBits.SouthWall : RouteCellBits.None;
        bits |= _source.IsBuiltRoad(x, z) ? RouteCellBits.BuiltRoad : RouteCellBits.None;
        bits |= (_source.Occupancy(x, z) & CellOccupancy.NoWalking) != 0 || _steps.IsWallUnderDeck(x, z)
            ? RouteCellBits.Occupied
            : RouteCellBits.None;
        bits |= _source.IsMuddy(x, z) ? RouteCellBits.Muddy : RouteCellBits.None;

        return bits;
    }

    // A site with no speed at all is never a destination, so its slowness only has to fit.
    private ushort Slowness(int x, int z, RouteWaterBand band, bool isMuddy)
    {
        var surface = SurfaceSlowness.SurfaceFactor(
            _source.SurfaceFactor(x, z), _rule.MudFactor, isMuddy, isFootbridge: false);
        var water = band switch
        {
            RouteWaterBand.Dry => Neutral,
            RouteWaterBand.Wading => _rule.WadingFactor,
            _ => default,
        };
        var slowness = SurfaceSlowness.SlownessQ10(surface, water, _source.VegetationFactor(x, z));

        return (ushort)Math.Min(slowness ?? ushort.MaxValue, ushort.MaxValue);
    }
}
