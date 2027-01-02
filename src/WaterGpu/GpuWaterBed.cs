using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.WaterGpu;

/// <summary>
/// The copy of the bed the GPU solver keeps, in water units of depth, and the edited cells that have not reached
/// the GPU yet.
/// </summary>
internal sealed class GpuWaterBed
{
    private readonly int[] _units;
    private readonly List<int> _toUpload = [];

    /// <exception cref="ArgumentOutOfRangeException">A bed beyond the 32 bits of the GPU.</exception>
    public GpuWaterBed(IReadOnlyList<Elevation> bed) => _units = bed.Select(UnitsOf).ToArray();

    /// <summary>The bed of every cell, edits included: what the buffer of the GPU starts from.</summary>
    public int[] Units => _units;

    /// <exception cref="ArgumentOutOfRangeException">A bed beyond the 32 bits of the GPU.</exception>
    public static int UnitsOf(Elevation bed)
    {
        var units = bed.Units * WaterKernelCoefficients.UnitsPerElevationUnit;
        ArgumentOutOfRangeException.ThrowIfGreaterThan(units, int.MaxValue, nameof(bed));
        ArgumentOutOfRangeException.ThrowIfLessThan(units, int.MinValue, nameof(bed));

        return (int)units;
    }

    /// <exception cref="ArgumentOutOfRangeException">A bed beyond the 32 bits of the GPU.</exception>
    public static (int Cell, int Units)[] UnitsOf(IReadOnlyList<BedElevationEdit> edits) =>
        [.. edits.Select(edit => (edit.Cell.Value, UnitsOf(edit.Bed)))];

    // The water of an edited cell stays in it: its surface moves with the bed and leaves through the faces.
    // The whole copy changes before any upload, so that a load can upload what a failure left behind.
    public void Change((int Cell, int Units)[] edits)
    {
        foreach (var (cell, units) in edits)
        {
            _units[cell] = units;
            _toUpload.Add(cell);
        }
    }

    /// <summary>Changes the bed under the water of a load.</summary>
    /// <exception cref="ArgumentException">The water does not fit the changed bed: the bed is the one it was.
    /// </exception>
    public void ChangeUnder(int[] water, (int Cell, int Units)[] edits)
    {
        var before = edits.Select(edit => (edit.Cell, _units[edit.Cell])).ToArray();
        Change(edits);
        try
        {
            ThrowIfASurfaceOverflows(water);
        }
        catch (ArgumentException)
        {
            Change(before);
            throw;
        }
    }

    /// <summary>The pending cells; they stay pending if any upload fails.</summary>
    public void Upload(GpuWaterBuffers buffers)
    {
        foreach (var cell in _toUpload)
        {
            buffers.UpdateBed(cell, _units[cell]);
        }

        _toUpload.Clear();
    }

    // The GPU adds bed and water in int32 (I5 of the equivalence review); water is never negative, so only the
    // top can overflow.
    private void ThrowIfASurfaceOverflows(int[] water)
    {
        for (var cell = 0; cell < water.Length; cell++)
        {
            if ((long)_units[cell] + water[cell] > int.MaxValue)
            {
                throw new ArgumentException(
                    $"Cell {cell}: bed {_units[cell]} plus water {water[cell]} does not fit the 32 bits of the GPU.",
                    nameof(water));
            }
        }
    }
}
