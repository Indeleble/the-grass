using System.Collections.Generic;

namespace TheGrass.Presentation.View;

/// <summary>The road tiles phase of the probe of the valley (story 023c-2).</summary>
public sealed class RoadTileMeasurement(RoadFieldSettings settings, int chunksX, int chunksZ, int tilesPerFrameMax)
{
    private readonly List<double> _uploadMs = [];

    /// <summary>The road the phase draws.</summary>
    public RoadFieldSection Sample { get; } = RoadFieldSection.Straight(
        1, settings.MarginMm, RoadFieldKind.None, (chunksX, chunksZ), (chunksX, chunksZ + tilesPerFrameMax));

    /// <summary>The milliseconds of each frame that uploaded tiles.</summary>
    public IReadOnlyList<double> UploadMs => _uploadMs;

    /// <summary>The milliseconds of the frame the network arrived in: the marking and the first upload.</summary>
    public double ArrivalMs => _uploadMs.Count;

    /// <summary>Spends one frame of the phase.</summary>
    /// <returns>True when the queue is empty and the sample has been taken away.</returns>
    public bool Step(IRoadFieldTarget target) => _uploadMs.Count == 0 && target is not null;
}
