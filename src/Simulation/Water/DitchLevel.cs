using System;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Water;

/// <summary>
/// The free surface of a cell, as an absolute elevation in water units of depth (ADR-0020 D1). The water of a cell
/// with a ditch fills the ditch first and then the whole cell. All in whole numbers, as the GPU does it too.
/// </summary>
internal static class DitchLevel
{
    // A unit conversion, not a design value.
    private const int MmPerCm = 10;

    private const long CellSideCm = GridResolve.CellSizeMm / MmPerCm;

    /// <summary>The surface in plan of a cell.</summary>
    internal const long CellAreaCm2 = CellSideCm * CellSideCm;

    /// <summary>Without a ditch.</summary>
    public static long Surface(long bed, int water) => bed + water;

    /// <param name="bed">The elevation of the cell.</param>
    /// <param name="water">Its water, in units of depth over the whole cell.</param>
    /// <param name="ditch">Its ditch.</param>
    public static long Surface(long bed, int water, in DitchCell ditch)
    {
        var capacity = Capacity(bed, ditch);

        return water > capacity
            ? bed + (water - capacity)
            : Math.Min(bed, ditch.Floor + (water * CellAreaCm2 / ditch.AreaCm2));
    }

    /// <summary>The water that fits in the ditch of a cell, in units of depth over the whole cell.</summary>
    public static long Capacity(long bed, in DitchCell ditch) =>
        // Rounded up: the unit that only partly fits in the ditch leaves the surface level with the cell.
        ((ditch.AreaCm2 * (bed - ditch.Floor)) + CellAreaCm2 - 1) / CellAreaCm2;
}
