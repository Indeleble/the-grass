using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Preview;

/// <summary>What a plan is evaluated against when it is read from a capture (ADR-0016 D8).</summary>
public sealed class CaptureReaders : IWorldReaders
{
    public CaptureReaders(WorldCapture capture)
    {
    }

    public IRoadNetworkReader Roads => throw new System.NotSupportedException();

    public ITerrainReader Terrain => throw new System.NotSupportedException();
}
