using System;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Preview;

/// <summary>
/// What a plan is evaluated against when it is read from a capture (ADR-0016 D8). It has no water: the capture
/// carries none and no rule of a roads plan reads it (roads rule 9), as in <see cref="RoadStateReaders"/>.
/// </summary>
public sealed class CaptureReaders : IWorldReaders
{
    public CaptureReaders(WorldCapture capture)
    {
        ArgumentNullException.ThrowIfNull(capture);
        Roads = new CaptureRoadReader(capture);
        Terrain = new CaptureTerrainReader(capture);
    }

    public IRoadNetworkReader Roads { get; }

    public ITerrainReader Terrain { get; }
}
