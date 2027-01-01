using System;
using System.Runtime.InteropServices;

namespace TheGrass.Presentation.View;

/// <summary>One sample of the field of the ditches: four integers of 16 bits, as they go to the graphics card.</summary>
[StructLayout(LayoutKind.Sequential, Pack = 2)]
public readonly record struct DitchAxisSample(ushort Offset, ushort Way, ushort Shape, ushort Bed);

/// <summary>The field of the ditches over one chunk.</summary>
public sealed class DitchAxisTile
{
    public int SamplesPerSide => throw new NotImplementedException();

    /// <summary>The level the beds of the samples are counted from, in the units of the relief.</summary>
    public int BaseBedUnits => throw new NotImplementedException();

    /// <summary>Row by row.</summary>
    public ReadOnlySpan<DitchAxisSample> Samples => throw new NotImplementedException();
}
