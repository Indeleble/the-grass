using System;

namespace TheGrass.Presentation.View;

/// <summary>The sizes of the field of what has been dug (the chunk and the cell come from the map).</summary>
public readonly record struct DugFieldSettings(int SampleMm, int MarginMm);

/// <summary>The field of what has been dug over one chunk.</summary>
public sealed class DugFieldTile
{
    private readonly float[] _distances = [];

    public int SamplesPerSide => _distances.Length;

    public float DistanceMm(int sampleX, int sampleZ) => _distances[sampleX + sampleZ];

    public int BottomUnits(int sampleX, int sampleZ) => (int)_distances[sampleX + sampleZ];
}
