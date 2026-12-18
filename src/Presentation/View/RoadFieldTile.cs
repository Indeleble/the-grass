using System;
using System.Collections.Generic;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>What the second channel of a road tile says about the nearest road.</summary>
public enum RoadFieldKind : byte
{
    None,
    Built,
    InWorks,
}

/// <summary>The sizes of the road field, which come from data/game/terrain_view/ (the chunk comes from the map).</summary>
public readonly record struct RoadFieldSettings(int ChunkSideMm, int CellMm, int MarginMm);

/// <summary>A drawn road section, reduced to what the field needs.</summary>
public sealed record RoadFieldSection(long Id, int WidthMm, RoadFieldKind Kind, IReadOnlyList<Mm2> Axis)
{
    public static RoadFieldKind KindOf(PublishedRoadSectionState state, bool hasStarted) => RoadFieldKind.None;

    public static IReadOnlyList<RoadFieldSection> DrawnIn(PublishedRoadNetwork network) => [];
}

/// <summary>The signed distance to the edge of the roads over one chunk, and which kind of road is the nearest.</summary>
public sealed class RoadFieldTile
{
    private readonly float[] _distances;
    private readonly RoadFieldKind[] _kinds;

    private RoadFieldTile(int samplesPerSide)
    {
        SamplesPerSide = samplesPerSide;
        _distances = new float[samplesPerSide * samplesPerSide];
        _kinds = new RoadFieldKind[samplesPerSide * samplesPerSide];
    }

    public int SamplesPerSide { get; }

    public float DistanceMm(int sampleX, int sampleZ) => _distances[(sampleZ * SamplesPerSide) + sampleX];

    public RoadFieldKind KindAt(int sampleX, int sampleZ) => _kinds[(sampleZ * SamplesPerSide) + sampleX];

    public static RoadFieldTile? Generate(
        RoadFieldSettings settings, int chunkX, int chunkZ, IEnumerable<RoadFieldSection> sections) =>
        new(settings.CellMm);
}
